using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace HoverRacer
{
    /// <summary>A race someone on the home network is hosting.</summary>
    public sealed record FoundGame(string Address, int Port, string Build, string Host, string Track, int Players, bool Racing);

    /// <summary>
    /// Finds hosted races on the home network without typing an address. The PC that is
    /// looking calls out to everyone on its networks once a second, and hosts answer it.
    /// Only the host has to be let through its firewall, because an answer to a call is allowed.
    /// </summary>
    public sealed class GameFinder
    {
        public const int Port = 24801;
        private const ulong ForgetAfter = 3500; // ms without an answer

        private readonly Dictionary<string, (FoundGame Game, ulong Heard)> _found = new Dictionary<string, (FoundGame, ulong)>();
        private PacketPeerUdp _socket;
        private bool _host;
        private ulong _nextCall;
        private Func<FoundGame> _describe;

        /// <summary>Start answering calls for this PC's own race. False if the port is taken.</summary>
        public bool Answer(Func<FoundGame> describe)
        {
            Stop();
            _describe = describe;
            _host = true;
            _socket = new PacketPeerUdp();
            if (_socket.Bind(Port, "0.0.0.0") != Error.Ok)
            {
                Stop();
                return false;
            }

            return true;
        }

        /// <summary>Start looking.</summary>
        public void Look()
        {
            Stop();
            _host = false;
            _found.Clear();
            _nextCall = 0;
            _socket = new PacketPeerUdp();
            _socket.SetBroadcastEnabled(true);
            if (_socket.Bind(0, "0.0.0.0") != Error.Ok)
            {
                Stop();
            }
        }

        public void Stop()
        {
            _socket?.Close();
            _socket = null;
        }

        public IEnumerable<FoundGame> Games
        {
            get
            {
                foreach (var found in _found.Values) yield return found.Game;
            }
        }

        /// <summary>Call every frame.</summary>
        public void Update()
        {
            if (_socket == null)
            {
                return;
            }

            ulong now = Time.GetTicksMsec();
            if (!_host && now >= _nextCall)
            {
                _nextCall = now + 1000;
                byte[] call = NetPacket.Make(NetMessage.Hello, w => w.Write(NetPacket.Mark));
                foreach (string address in Everyone())
                {
                    _socket.SetDestAddress(address, Port);
                    _socket.PutPacket(call);
                }
            }

            for (int n = 0; n < 50 && _socket.GetAvailablePacketCount() > 0; n++)
            {
                byte[] packet = _socket.GetPacket();
                string from = _socket.GetPacketIP();
                int port = _socket.GetPacketPort();
                try
                {
                    using BinaryReader r = NetPacket.Read(packet);
                    var message = (NetMessage)r.ReadByte();
                    if (r.ReadUInt32() != NetPacket.Mark)
                    {
                        continue;
                    }

                    if (_host && message == NetMessage.Hello)
                    {
                        FoundGame me = _describe();
                        _socket.SetDestAddress(from, port);
                        _socket.PutPacket(NetPacket.Make(NetMessage.Lobby, w =>
                        {
                            w.Write(NetPacket.Mark);
                            w.Write(me.Port); w.Write(me.Build); w.Write(me.Host); w.Write(me.Track); w.Write(me.Players); w.Write(me.Racing);
                        }));
                    }
                    else if (!_host && message == NetMessage.Lobby)
                    {
                        int gamePort = r.ReadInt32();
                        string build = r.ReadString();
                        var game = new FoundGame(from, gamePort, build, NetPacket.CleanName(r.ReadString()), NetPacket.CleanName(r.ReadString(), ""), r.ReadInt32(), r.ReadBoolean());
                        // The same PC can answer on two of its addresses: once is enough.
                        _found[$"{game.Host} {game.Port}"] = (game, now);
                    }
                }
                catch (Exception e) when (e is EndOfStreamException || e is IOException || e is FormatException || e is ArgumentException)
                {
                    // Not from this game, or cut short.
                }
            }

            foreach (string gone in new List<string>(_found.Keys))
            {
                if (now - _found[gone].Heard > ForgetAfter) _found.Remove(gone);
            }
        }

        /// <summary>The "everyone here" address of each network this PC is on, and the general one.</summary>
        private static IEnumerable<string> Everyone()
        {
            var all = new HashSet<string> { "255.255.255.255" };
            foreach ((IPAddress address, IPAddress mask, bool _) in Networks())
            {
                byte[] a = address.GetAddressBytes(), m = mask.GetAddressBytes();
                for (int i = 0; i < 4; i++) a[i] |= (byte)~m[i];
                all.Add(new IPAddress(a).ToString());
            }

            return all;
        }

        /// <summary>This PC's addresses for the other player to type, likeliest first.</summary>
        public static List<string> MyAddresses()
        {
            var with = new List<string>();
            var without = new List<string>();
            foreach ((IPAddress address, IPAddress _, bool gateway) in Networks())
            {
                (gateway ? with : without).Add(address.ToString());
            }

            // Networks with a router come first. The rest are mostly virtual ones, so only a fallback.
            return with.Count > 0 ? with : without;
        }

        private static List<(IPAddress Address, IPAddress Mask, bool Gateway)> Networks()
        {
            var found = new List<(IPAddress, IPAddress, bool)>();
            try
            {
                foreach (NetworkInterface card in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (card.OperationalStatus != OperationalStatus.Up || card.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    IPInterfaceProperties p = card.GetIPProperties();
                    bool gateway = false;
                    foreach (GatewayIPAddressInformation g in p.GatewayAddresses) gateway |= g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any);
                    foreach (UnicastIPAddressInformation a in p.UnicastAddresses)
                    {
                        if (a.Address.AddressFamily == AddressFamily.InterNetwork) found.Add((a.Address, a.IPv4Mask, gateway));
                    }
                }
            }
            catch (NetworkInformationException)
            {
                // Can't list them: the general address still works on most home networks.
            }

            return found;
        }
    }
}
