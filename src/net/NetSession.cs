using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HoverRacer
{
    /// <summary>One place on the grid of a network race: whose PC runs it.</summary>
    public sealed record NetSeat(int Owner, bool Computer, string Name, int Paint, string Car);

    /// <summary>
    /// Racing between PCs. One hosts; the others join it by its address. The host keeps the
    /// lobby, picks the race and runs the computer drivers. In a race every PC works out its
    /// own car and tells the rest where it is; laps and finish times are each PC's
    /// own word, on a clock they all share. It knows nothing about menus or scenes: Main
    /// listens to its events.
    /// </summary>
    public partial class NetSession : Node
    {
        public enum Phase { Off, Joining, Lobby, Loading, Racing }

        public const int Port = 24800;
        private const int LastPort = 24809;
        private const int Channels = 2;                 // 0: must arrive, 1: only the newest matters
        private const long JoinTime = 7000;            // ms to wait for a host to answer
        private const long SilentTime = 8000;          // ms without a word before a PC counts as gone
        private const long LoadTime = 60000;           // the same while a race is loading, when a PC can go quiet
        private const double GoLead = 0.6;              // seconds between everyone being ready and the first light, at least

        public Phase Now { get; private set; } = Phase.Off;
        public bool On => Now != Phase.Off;
        public bool IsHost { get; private set; }
        public int MyId { get; private set; }
        public int HostPort { get; private set; } = Port;
        /// <summary>Everyone here, host first.</summary>
        public IReadOnlyList<NetPlayer> Players => _players;
        public RaceOptions Options { get; } = new RaceOptions();
        public string HostName => _players.FirstOrDefault(p => p.Id == 0)?.Name ?? "the host";
        /// <summary>True on a PC that joined while the others were in a race.</summary>
        public bool RaceGoingOn { get; private set; }
        /// <summary>Whether this PC's race shows up in the other PC's list by itself.</summary>
        public bool InTheList { get; private set; }

        /// <summary>Someone came or went, or the race options changed.</summary>
        public event Action LobbyChanged;
        /// <summary>The session is over, with what to tell the player ("" when they left themselves).</summary>
        public event Action<string> Ended;
        /// <summary>Load this race, then call Loaded.</summary>
        public event Action<RaceSetup, float[]> SetUpRace;
        /// <summary>Back to the lobby after a race.</summary>
        public event Action BackToLobby;
        /// <summary>Something worth a line on screen during a race.</summary>
        public event Action<string> Notice;

        private readonly List<NetPlayer> _players = new List<NetPlayer>();
        private readonly GameFinder _answering = new GameFinder();
        private ENetConnection _connection;
        private ENetPacketPeer _host;     // on a joining PC
        private ulong _since, _lastFrame, _hostHeard;
        private string _name = "Player", _address = "", _car = "";
        private int _paint, _nextId = 1;
        private Func<int, string> _trackName = mode => "";

        // The shared clock: this PC's own plus an offset learned from the quickest pings.
        private readonly List<(double Trip, double Offset)> _pings = new List<(double, double)>();
        private double _offset;
        private ulong _nextPing;

        // The race.
        private Race _race;
        private NetSeat[] _seats = Array.Empty<NetSeat>();
        private int _raceNumber, _tick;
        private double _goAt = -1;
        private float[] _tuning = Array.Empty<float>();
        private List<int> _lastOrder = new List<int>(); // owners, winner first, for the next grid

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always; // the network never pauses
        }

        public void NameTracks(Func<int, string> trackName) => _trackName = trackName;

        /// <summary>Seconds on the clock everyone shares (the host's).</summary>
        public double SharedNow => Time.GetTicksUsec() * 1e-6 + _offset;

        /// <summary>Seconds until GO, or a big number while it isn't settled.</summary>
        public double UntilGo => _goAt < 0 ? 999.0 : _goAt - SharedNow;

        /// <summary>Round trip to the host (or the slowest player) in ms, for show.</summary>
        public int Lag
        {
            get
            {
                IEnumerable<ENetPacketPeer> peers = IsHost ? _players.Where(p => p.Peer != null).Select(p => p.Peer) : (_host != null ? new[] { _host } : Array.Empty<ENetPacketPeer>());
                return (int)peers.Select(p => p.GetStatistic(ENetPacketPeer.PeerStatistic.RoundTripTime)).DefaultIfEmpty(0.0).Max();
            }
        }

        /// <summary>True when nothing has come from another PC in the race for a moment.</summary>
        public bool Trouble
        {
            get
            {
                if (Now != Phase.Racing) return false;
                ulong now = Time.GetTicksMsec();
                return IsHost ? _players.Any(p => p.Peer != null && Quiet(now, p.Heard) > 1200) : Quiet(now, _hostHeard) > 1200;
            }
        }

        // ---------------------------------------------------------------- starting and stopping

        /// <summary>Host a race. Returns "" or what went wrong.</summary>
        public string Host(string name, int paint, string car)
        {
            Close();
            Error error = Error.Failed;
            for (int port = Port; port <= LastPort && error != Error.Ok; port++)
            {
                if (port == GameFinder.Port) continue;
                _connection = new ENetConnection();
                error = _connection.CreateHostBound("*", port, RaceSetup.MaxCars + 2, Channels);
                HostPort = port;
            }

            if (error != Error.Ok)
            {
                _connection = null;
                return "Couldn't open a network port on this PC. Is the game already hosting in another window?";
            }

            IsHost = true;
            MyId = 0;
            _nextId = 1;
            _offset = 0.0;
            _name = NetPacket.CleanName(name);
            _players.Add(new NetPlayer { Id = 0, Name = _name, Paint = paint, Car = car });
            Now = Phase.Lobby;
            _lastOrder.Clear();
            InTheList = _answering.Answer(() => new FoundGame("", HostPort, BuildInfo.Number, _name, _trackName(Options.Mode), _players.Count, Now != Phase.Lobby));
            LobbyChanged?.Invoke();
            return "";
        }

        /// <summary>Join the race at an address: an IP, a PC's name, or either with :port. Returns "" or what went wrong.</summary>
        public string Join(string address, string name, int paint, string car, int port = Port)
        {
            Close();
            address = address.Trim();
            int colon = address.LastIndexOf(':');
            if (colon > 0 && address.IndexOf(':') == colon && int.TryParse(address[(colon + 1)..], out int typed) && typed > 0 && typed < 65536)
            {
                port = typed;
                address = address[..colon];
            }

            if (address.Length == 0)
            {
                return "Type the address the other PC shows.";
            }

            _connection = new ENetConnection();
            if (_connection.CreateHost(1, Channels) != Error.Ok)
            {
                _connection = null;
                return "Couldn't open a network port on this PC.";
            }

            _host = _connection.ConnectToHost(address, port, Channels);
            if (_host == null)
            {
                _connection.Destroy();
                _connection = null;
                return $"Couldn't find \"{address}\". It should look like 192.168.1.20.";
            }

            IsHost = false;
            _address = address;
            _name = NetPacket.CleanName(name);
            _paint = paint;
            _car = car;
            _pings.Clear();
            _since = _hostHeard = Time.GetTicksMsec();
            Now = Phase.Joining;
            return "";
        }

        /// <summary>Leave on purpose. The other PCs are told.</summary>
        public void Leave()
        {
            if (!On)
            {
                return;
            }

            byte[] bye = NetPacket.Make(NetMessage.Bye);
            if (IsHost)
            {
                SendAll(bye, true);
                foreach (NetPlayer p in _players) p.Peer?.PeerDisconnectLater();
            }
            else if (_host != null && _host.GetState() == ENetPacketPeer.PeerState.Connected)
            {
                _host.Send(0, bye, (int)ENetPacketPeer.FlagReliable);
                _host.PeerDisconnectLater();
            }

            _connection?.Flush();
            End("");
        }

        private void End(string why)
        {
            Close();
            Ended?.Invoke(why);
        }

        private void Close()
        {
            _answering.Stop();
            _connection?.Destroy();
            _connection = null;
            _host = null;
            _players.Clear();
            _race = null;
            _goAt = -1;
            RaceGoingOn = false;
            Now = Phase.Off;
        }

        public override void _ExitTree()
        {
            Leave();
        }

        // ---------------------------------------------------------------- lobby

        /// <summary>Host: the race options changed.</summary>
        public void OptionsChanged()
        {
            if (IsHost)
            {
                SendLobby();
            }
        }

        /// <summary>Change this player's color to the next free one.</summary>
        public void StepPaint(int direction)
        {
            NetPlayer me = _players.FirstOrDefault(p => p.Id == MyId);
            if (me == null || Now != Phase.Lobby)
            {
                return;
            }

            int wanted = me.Paint;
            for (int tries = 0; tries < CarPaint.Colors.Length; tries++)
            {
                wanted = (wanted + direction + CarPaint.Colors.Length) % CarPaint.Colors.Length;
                if (_players.All(p => p == me || p.Paint != wanted)) break;
            }

            me.Paint = _paint = wanted;
            SendLook(me);
        }

        /// <summary>Drive another car in the next race.</summary>
        public void SetCar(string car)
        {
            NetPlayer me = _players.FirstOrDefault(p => p.Id == MyId);
            if (me != null)
            {
                me.Car = _car = car;
                SendLook(me);
            }
        }

        private void SendLook(NetPlayer me)
        {
            if (IsHost)
            {
                SendLobby();
            }
            else
            {
                _host.Send(0, NetPacket.Make(NetMessage.Look, w => { w.Write((byte)me.Paint); w.Write(me.Car); }), (int)ENetPacketPeer.FlagReliable);
            }

            LobbyChanged?.Invoke();
        }

        private int FreePaint(int wanted)
        {
            for (int k = 0; k < CarPaint.Colors.Length; k++)
            {
                int paint = (wanted + k) % CarPaint.Colors.Length;
                if (_players.All(p => p.Paint != paint)) return paint;
            }

            return wanted;
        }

        private void SendLobby()
        {
            SendAll(NetPacket.Make(NetMessage.Lobby, w =>
            {
                w.Write((byte)Options.Mode); w.Write((byte)Options.Laps); w.Write((byte)Options.AlternateLaps); w.Write((byte)Options.Computers); w.Write((byte)Options.Level); w.Write(Options.CatchUp); w.Write(Options.Obstacles); WriteLight(w); w.Write(Now != Phase.Lobby);
                w.Write((byte)_players.Count);
                foreach (NetPlayer p in _players)
                {
                    w.Write((byte)p.Id); w.Write(p.Name); w.Write((byte)p.Paint); w.Write(p.Car);
                }
            }), true);
        }

        /// <summary>Host: start the race with everyone here. tuning is this PC's craft.cfg, which every PC uses for the race.</summary>
        public void StartRace(float[] tuning)
        {
            if (!IsHost || (Now != Phase.Lobby && Now != Phase.Racing))
            {
                return;
            }

            _tuning = tuning;
            SetUp(MakeGrid());
        }

        /// <summary>
        /// The starting spots. First race: AI racers in front, then the players who joined, then
        /// the host. After that the last race turned round, so whoever won starts at the back.
        /// </summary>
        private NetSeat[] MakeGrid()
        {
            var players = _players.OrderByDescending(p => p.Id).ToList();
            if (_lastOrder.Count > 0)
            {
                players = players.OrderByDescending(p => _lastOrder.Contains(p.Id) ? _lastOrder.IndexOf(p.Id) : 99).ToList();
            }

            // The roster wants entrants; who they belong to is remembered by name, which is unique among people.
            var people = players.Select(p => new Entrant(p.Name, Driver.Remote, p.Paint, p.Car)).ToList();
            var seats = AiRoster.FillGrid(people, Math.Min(RaceSetup.MaxCars, people.Count + Options.Computers))
                .Select(e => e.Driver == Driver.Computer ? new NetSeat(0, true, e.Name, e.Paint, e.Car) : new NetSeat(players.First(p => p.Name == e.Name).Id, false, e.Name, e.Paint, e.Car));
            return seats.ToArray();
        }

        private void SetUp(NetSeat[] seats)
        {
            _raceNumber++;
            foreach (NetPlayer p in _players) p.Ready = false;
            SendAll(NetPacket.Make(NetMessage.SetUp, w =>
            {
                w.Write(_raceNumber); w.Write((byte)Options.Mode); w.Write((byte)Options.Laps); w.Write((byte)Options.AlternateLaps); WriteLight(w); w.Write((byte)seats.Length);
                foreach (NetSeat s in seats)
                {
                    w.Write((byte)s.Owner); w.Write(s.Computer); w.Write(s.Name); w.Write((byte)s.Paint); w.Write(s.Car);
                }

                w.Write((ushort)_tuning.Length);
                foreach (float f in _tuning) w.Write(f);
            }), true);
            _connection.Flush();
            Load(seats, Options.Mode, Options.Laps);
        }

        private void WriteLight(BinaryWriter w)
        {
            w.Write((byte)Options.Light.Time);
            w.Write((byte)Options.Light.Fog);
        }

        private void Load(NetSeat[] seats, int mode, int laps)
        {
            _seats = seats;
            _race = null;
            _goAt = -1;
            _since = Time.GetTicksMsec();
            RaceGoingOn = false;
            Now = Phase.Loading;
            var grid = seats.Select(s => new Entrant(s.Name, s.Owner != MyId ? Driver.Remote : (s.Computer ? Driver.Computer : Driver.Player), s.Paint, s.Car, RemoteComputer: s.Computer && s.Owner != MyId)).ToList();
            SetUpRace?.Invoke(new RaceSetup(mode, laps, grid) { Level = Options.Level, CatchUp = Options.CatchUp, Obstacles = Options.Obstacles, Light = Options.Light, AlternateLaps = RaceSetup.FitAlternate(mode, laps, Options.AlternateLaps) }, _tuning);
        }

        /// <summary>This PC has the race loaded and its cars on the grid.</summary>
        public void Loaded(Race race)
        {
            if (Now != Phase.Loading)
            {
                return;
            }

            _race = race;
            _race.SharedClock = () => SharedNow - _goAt;
            _race.CarFinished += SayFinished;
            if (IsHost)
            {
                _players[0].Ready = true;
                GoIfReady();
            }
            else
            {
                _host.Send(0, NetPacket.Make(NetMessage.Ready, w => w.Write(_raceNumber)), (int)ENetPacketPeer.FlagReliable);
            }
        }

        /// <summary>The players everyone is waiting for while a race loads.</summary>
        public string WaitingFor => string.Join(", ", _players.Where(p => IsHost && !p.Ready).Select(p => p.Name));

        private void GoIfReady()
        {
            if (Now != Phase.Loading || _race == null || !_players.All(p => p.Ready))
            {
                return;
            }

            CraftTuning t = _race.Racers[0].Craft.Tuning; // GET READY fills the wait
            _goAt = SharedNow + Math.Max(GoLead, t.StartReadyTime) + StartCountdown.Steps * t.StartStepTime;
            SendAll(NetPacket.Make(NetMessage.Go, w => { w.Write(_raceNumber); w.Write(_goAt); }), true);
            Racing();
        }

        private void Racing()
        {
            Now = Phase.Racing;
            ulong now = Time.GetTicksMsec();
            _hostHeard = now;
            foreach (NetPlayer p in _players) p.Heard = now;
        }

        /// <summary>Host: end the race and go back to the lobby, everyone.</summary>
        public void ToLobby()
        {
            if (!IsHost || Now == Phase.Lobby || !On)
            {
                return;
            }

            RememberOrder();
            Now = Phase.Lobby;
            _race = null;
            SendAll(NetPacket.Make(NetMessage.ToLobby), true);
            SendLobby();
            BackToLobby?.Invoke();
        }

        /// <summary>Host: the same race again, straight away.</summary>
        public void RaceAgain()
        {
            if (IsHost && Now == Phase.Racing)
            {
                RememberOrder();
                SetUp(MakeGrid());
            }
        }

        private void RememberOrder()
        {
            if (_race != null && _race.Racers.Any(r => r.Finished))
            {
                _lastOrder = _race.Standings.Where(r => !_seats[r.Index].Computer).Select(r => _seats[r.Index].Owner).ToList();
            }
        }

        // ---------------------------------------------------------------- the race

        /// <summary>Call every physics tick of a race, after Race.Tick: tells the others about the cars run here.</summary>
        public void RaceTick()
        {
            if (Now != Phase.Racing || _race == null || ++_tick % 2 != 0)
            {
                return;
            }

            var mine = _race.Racers.Where(r => r.RunHere && !r.Left).ToList();
            if (mine.Count == 0)
            {
                return;
            }

            double time = _race.Started ? _race.Clock : Math.Min(0.0, SharedNow - _goAt);
            byte[] packet = NetPacket.Make(NetMessage.Cars, w =>
            {
                w.Write(_raceNumber); w.Write(time); w.Write((byte)mine.Count);
                foreach (Racer r in mine) r.Craft.State((byte)r.Index, r.Laps, r.Ghost).Write(w);
            });
            SendAll(packet, false);
        }

        private void HearCars(BinaryReader r, int from, byte[] packet)
        {
            if (_race == null || r.ReadInt32() != _raceNumber)
            {
                return; // from the race before, or not loaded here yet
            }

            double time = r.ReadDouble();
            if (!double.IsFinite(time) || Math.Abs(time - _race.Clock) > 30.0)
            {
                return;
            }

            int count = r.ReadByte();
            for (int i = 0; i < count; i++)
            {
                CarState state = CarState.Read(r);
                if (state.Car < _seats.Length && Owns(from, state.Car) && state.Sound)
                {
                    _race.Hear(state, time);
                }
            }

            if (IsHost) Relay(packet, from, false);
        }

        /// <summary>Whether word about a car may come from there: from its own PC, or passed on by the host.</summary>
        private bool Owns(int from, int car) => _seats[car].Owner != MyId && (from == _seats[car].Owner || (!IsHost && from == 0));

        private void SayFinished(Racer racer)
        {
            if (Now == Phase.Racing && racer.RunHere)
            {
                SendAll(FinishedPacket(racer.Index, racer.FinishTime, racer.BestLap), true);
            }
        }

        private byte[] FinishedPacket(int car, double time, double bestLap) => NetPacket.Make(NetMessage.Finished, w =>
        {
            w.Write(_raceNumber); w.Write((byte)car); w.Write(time); w.Write(bestLap);
        });

        // ---------------------------------------------------------------- every frame

        public override void _Process(double delta)
        {
            if (!On)
            {
                return;
            }

            ulong now = Time.GetTicksMsec();
            bool stalled = now - _lastFrame > 1000; // loading a track, say: what was silent was this PC
            _lastFrame = now;
            _answering.Update();
            for (int n = 0; n < 500 && _connection != null; n++)
            {
                Godot.Collections.Array happened = _connection.Service();
                var type = (ENetConnection.EventType)(int)happened[0];
                if (type == ENetConnection.EventType.None || type == ENetConnection.EventType.Error)
                {
                    break;
                }

                var peer = (ENetPacketPeer)happened[1];
                if (type == ENetConnection.EventType.Connect) Connected(peer);
                else if (type == ENetConnection.EventType.Disconnect) Disconnected(peer);
                else if (type == ENetConnection.EventType.Receive)
                {
                    while (_connection != null && peer.GetAvailablePacketCount() > 0) Receive(peer, peer.GetPacket());
                }
            }

            if (!On)
            {
                return;
            }

            if (!IsHost && _host != null && now >= _nextPing && Now != Phase.Joining)
            {
                _nextPing = now + (_pings.Count < 12 ? 60u : 400u);
                _host.Send(1, NetPacket.Make(NetMessage.Ping, w => w.Write(Time.GetTicksUsec() * 1e-6)), (int)ENetPacketPeer.FlagUnsequenced);
            }

            if (!stalled)
            {
                LookForSilence(now);
            }
        }

        /// <summary>How long since something was heard, in ms. While a race loads, counted from when the loading began.</summary>
        private long Quiet(ulong now, ulong heard) => (long)now - (long)(Now == Phase.Loading ? Math.Max(heard, _since) : heard);

        private void LookForSilence(ulong now)
        {
            long allowed = Now == Phase.Loading ? LoadTime : SilentTime;
            if (Now == Phase.Joining)
            {
                if (Quiet(now, _since) > JoinTime)
                {
                    End($"No answer from {_address}. Check that the other PC is on its YOUR RACE screen, and that Windows was told to allow the game there.");
                }

                return;
            }

            if (!IsHost)
            {
                if (Quiet(now, _hostHeard) > allowed)
                {
                    End($"Lost the connection to {HostName}.");
                }

                return;
            }

            foreach (NetPlayer p in _players.Where(p => p.Peer != null && Quiet(now, p.Heard) > allowed).ToList())
            {
                p.Peer.Reset();
                Gone(p, $"Lost the connection to {p.Name}.");
            }
        }

        private void Connected(ENetPacketPeer peer)
        {
            // Never drop packets on a guess that the line is busy, and leave giving up to LookForSilence.
            peer.ThrottleConfigure(5000, 32, 0);
            peer.SetTimeout(64, 60000, 90000);
            if (!IsHost)
            {
                peer.Send(0, NetPacket.Make(NetMessage.Hello, w =>
                {
                    w.Write(NetPacket.Mark); w.Write(BuildInfo.Number); w.Write(_name); w.Write((byte)_paint); w.Write(_car);
                }), (int)ENetPacketPeer.FlagReliable);
            }
        }

        private void Disconnected(ENetPacketPeer peer)
        {
            if (!IsHost)
            {
                End(Now == Phase.Joining ? $"No answer from {_address}." : $"Lost the connection to {HostName}.");
                return;
            }

            NetPlayer p = _players.FirstOrDefault(q => q.Peer == peer);
            if (p != null) Gone(p, $"Lost the connection to {p.Name}.");
        }

        /// <summary>Host: a player is no longer here.</summary>
        private void Gone(NetPlayer player, string notice)
        {
            _players.Remove(player);
            SendAll(NetPacket.Make(NetMessage.Left, w => { w.Write((byte)player.Id); w.Write(notice); }), true);
            TakeOut(player.Id);
            Notice?.Invoke(notice);
            SendLobby();
            LobbyChanged?.Invoke();
            GoIfReady();
        }

        private void TakeOut(int player)
        {
            for (int i = 0; _race != null && i < _seats.Length; i++)
            {
                if (_seats[i].Owner == player && !_seats[i].Computer) _race.TakeOut(_race.Racers[i]);
            }
        }

        // ---------------------------------------------------------------- packets

        private void SendAll(byte[] packet, bool mustArrive)
        {
            if (!IsHost)
            {
                _host?.Send(mustArrive ? 0 : 1, packet, mustArrive ? (int)ENetPacketPeer.FlagReliable : (int)ENetPacketPeer.FlagUnsequenced);
                return;
            }

            Relay(packet, 0, mustArrive);
        }

        /// <summary>Host: to every joined PC but one.</summary>
        private void Relay(byte[] packet, int except, bool mustArrive)
        {
            foreach (NetPlayer p in _players)
            {
                if (p.Peer != null && p.Id != except) p.Peer.Send(mustArrive ? 0 : 1, packet, mustArrive ? (int)ENetPacketPeer.FlagReliable : (int)ENetPacketPeer.FlagUnsequenced);
            }
        }

        private void Receive(ENetPacketPeer peer, byte[] packet)
        {
            if (packet.Length == 0)
            {
                return;
            }

            try
            {
                using BinaryReader r = NetPacket.Read(packet);
                var message = (NetMessage)r.ReadByte();
                if (IsHost) HostHears(peer, message, r, packet);
                else GuestHears(message, r);
            }
            catch (Exception e) when (e is EndOfStreamException || e is IOException || e is FormatException || e is ArgumentException)
            {
                GD.Print($"Ignored a network packet that made no sense ({packet.Length} bytes).");
            }
        }

        private void HostHears(ENetPacketPeer peer, NetMessage message, BinaryReader r, byte[] packet)
        {
            NetPlayer player = _players.FirstOrDefault(p => p.Peer == peer);
            if (player == null)
            {
                if (message == NetMessage.Hello) Meet(peer, r);
                return;
            }

            player.Heard = Time.GetTicksMsec();
            switch (message)
            {
                case NetMessage.Ping:
                    double sent = r.ReadDouble();
                    peer.Send(1, NetPacket.Make(NetMessage.Pong, w => { w.Write(sent); w.Write(SharedNow); }), (int)ENetPacketPeer.FlagUnsequenced);
                    break;
                case NetMessage.Cars:
                    HearCars(r, player.Id, packet);
                    break;
                case NetMessage.Ready:
                    if (r.ReadInt32() == _raceNumber)
                    {
                        player.Ready = true;
                        GoIfReady();
                    }

                    break;
                case NetMessage.Finished:
                    if (HearFinished(r, player.Id)) Relay(packet, player.Id, true);
                    break;
                case NetMessage.Look:
                    int wanted = r.ReadByte();
                    player.Car = CarProfile.Find(r.ReadString())?.Id ?? player.Car;
                    player.Paint = -1;
                    player.Paint = FreePaint(wanted % CarPaint.Colors.Length);
                    SendLobby();
                    LobbyChanged?.Invoke();
                    break;
                case NetMessage.Bye:
                    peer.PeerDisconnectLater();
                    Gone(player, $"{player.Name} left.");
                    break;
            }
        }

        /// <summary>Host: a PC wants to join.</summary>
        private void Meet(ENetPacketPeer peer, BinaryReader r)
        {
            RefusedWhy? refused = null;
            string build = "";
            if (r.ReadUInt32() != NetPacket.Mark) refused = RefusedWhy.NotTheGame;
            else if ((build = r.ReadString()) != BuildInfo.Number) refused = RefusedWhy.Build;
            else if (_players.Count >= RaceSetup.MaxCars) refused = RefusedWhy.Full;
            if (refused.HasValue)
            {
                peer.Send(0, NetPacket.Make(NetMessage.Refused, w => { w.Write((byte)refused.Value); w.Write(BuildInfo.Number); }), (int)ENetPacketPeer.FlagReliable);
                peer.PeerDisconnectLater();
                if (refused == RefusedWhy.Build)
                {
                    Notice?.Invoke($"Another PC tried to join with {BuildWord(build)}. This PC has {BuildWord(BuildInfo.Number)}, and both need the same one.");
                }

                return;
            }

            string name = NetPacket.CleanName(r.ReadString());
            string unique = name;
            for (int n = 2; _players.Any(p => p.Name == unique); n++) unique = $"{name} {n}";
            var player = new NetPlayer { Id = _nextId++, Name = unique, Paint = FreePaint(r.ReadByte() % CarPaint.Colors.Length), Car = CarProfile.Find(r.ReadString())?.Id ?? CarProfile.First.Id, Peer = peer, Heard = Time.GetTicksMsec() };
            _players.Add(player);
            peer.Send(0, NetPacket.Make(NetMessage.Welcome, w => w.Write((byte)player.Id)), (int)ENetPacketPeer.FlagReliable);
            SendLobby();
            Notice?.Invoke($"{unique} joined.");
            LobbyChanged?.Invoke();
        }

        private static string BuildWord(string build) => $"build {NetPacket.CleanName(build, "?").ToLowerInvariant()}";

        private void GuestHears(NetMessage message, BinaryReader r)
        {
            _hostHeard = Time.GetTicksMsec();
            switch (message)
            {
                case NetMessage.Refused:
                    var why = (RefusedWhy)r.ReadByte();
                    string build = r.ReadString();
                    End(why switch
                    {
                        RefusedWhy.Build => $"The other PC has {BuildWord(build)} and this one has {BuildWord(BuildInfo.Number)}. Both need the same one, so copy the newer game to the other PC.",
                        RefusedWhy.Full => "That race is full.",
                        _ => "That PC didn't recognise this game.",
                    });
                    break;
                case NetMessage.Welcome:
                    MyId = r.ReadByte();
                    Now = Phase.Lobby;
                    break;
                case NetMessage.Lobby:
                    HearLobby(r);
                    break;
                case NetMessage.Pong:
                    LearnClock(r.ReadDouble(), r.ReadDouble());
                    break;
                case NetMessage.SetUp:
                    HearSetUp(r);
                    break;
                case NetMessage.Go:
                    if (r.ReadInt32() == _raceNumber && Now == Phase.Loading)
                    {
                        _goAt = r.ReadDouble();
                        Racing();
                    }

                    break;
                case NetMessage.Cars:
                    HearCars(r, 0, null);
                    break;
                case NetMessage.Finished:
                    HearFinished(r, 0);
                    break;
                case NetMessage.Left:
                    int id = r.ReadByte();
                    string notice = r.ReadString();
                    _players.RemoveAll(p => p.Id == id);
                    TakeOut(id);
                    Notice?.Invoke(notice.Length > 80 ? notice[..80] : notice);
                    LobbyChanged?.Invoke();
                    break;
                case NetMessage.ToLobby:
                    _race = null;
                    RaceGoingOn = false;
                    if (Now != Phase.Lobby)
                    {
                        Now = Phase.Lobby;
                        BackToLobby?.Invoke();
                    }

                    break;
                case NetMessage.Bye:
                    End($"{HostName} closed the race.");
                    break;
            }
        }

        private void HearLobby(BinaryReader r)
        {
            Options.Mode = r.ReadByte();
            Options.Laps = r.ReadByte();
            Options.AlternateLaps = r.ReadByte();
            Options.Computers = r.ReadByte();
            Options.Level = (AiLevel)Math.Min((int)r.ReadByte(), (int)AiLevel.Hard);
            Options.CatchUp = r.ReadBoolean();
            Options.Obstacles = r.ReadBoolean();
            Options.Light = LightChoice.From(r.ReadByte(), r.ReadByte());
            bool racing = r.ReadBoolean();
            RaceGoingOn = racing && Now == Phase.Lobby;
            int count = r.ReadByte();
            var players = new List<NetPlayer>();
            for (int i = 0; i < count; i++)
            {
                players.Add(new NetPlayer { Id = r.ReadByte(), Name = NetPacket.CleanName(r.ReadString()), Paint = r.ReadByte() % CarPaint.Colors.Length, Car = CarProfile.Find(r.ReadString())?.Id ?? CarProfile.First.Id });
            }

            _players.Clear();
            _players.AddRange(players);
            LobbyChanged?.Invoke();
        }

        private void HearSetUp(BinaryReader r)
        {
            int number = r.ReadInt32();
            int mode = r.ReadByte(), laps = r.ReadByte(), alternate = r.ReadByte();
            LightChoice light = LightChoice.From(r.ReadByte(), r.ReadByte());
            int count = r.ReadByte();
            var seats = new NetSeat[count];
            for (int i = 0; i < count; i++)
            {
                seats[i] = new NetSeat(r.ReadByte(), r.ReadBoolean(), NetPacket.CleanName(r.ReadString()), r.ReadByte() % CarPaint.Colors.Length, CarProfile.Find(r.ReadString())?.Id ?? CarProfile.First.Id);
            }

            var tuning = new float[r.ReadUInt16()];
            for (int i = 0; i < tuning.Length; i++) tuning[i] = r.ReadSingle();
            if (count == 0 || count > RaceSetup.MaxCars || laps < 1 || !Main.IsRaceTrack(mode) || tuning.Any(f => !float.IsFinite(f)))
            {
                throw new FormatException("not a race");
            }

            _raceNumber = number;
            _tuning = tuning;
            Options.Light = light;
            Options.AlternateLaps = alternate;
            Load(seats, mode, laps);
        }

        private bool HearFinished(BinaryReader r, int from)
        {
            int number = r.ReadInt32(), car = r.ReadByte();
            double time = r.ReadDouble(), best = r.ReadDouble();
            if (_race == null || number != _raceNumber || car >= _seats.Length || !Owns(from, car) || !double.IsFinite(time) || !double.IsFinite(best))
            {
                return false;
            }

            _race.Racers[car].BestLap = best;
            _race.Finish(_race.Racers[car], time);
            return true;
        }

        /// <summary>
        /// The quickest round trips say best how far apart the two clocks are, because they
        /// had the least waiting in them. Small corrections ease in, so the race clock never jumps.
        /// </summary>
        private void LearnClock(double sent, double hostTime)
        {
            double now = Time.GetTicksUsec() * 1e-6, trip = now - sent;
            if (trip < 0.0 || trip > 5.0)
            {
                return;
            }

            _pings.Add((trip, hostTime + trip * 0.5 - now));
            if (_pings.Count > 24) _pings.RemoveAt(0);
            double best = _pings.OrderBy(p => p.Trip).First().Offset;
            _offset = Math.Abs(best - _offset) > 0.05 || _pings.Count < 6 ? best : _offset + (best - _offset) * 0.2;
        }
    }
}
