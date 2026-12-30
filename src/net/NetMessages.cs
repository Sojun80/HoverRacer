using Godot;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HoverRacer
{
    /// <summary>What one PC tells another. The first byte of every packet.</summary>
    public enum NetMessage : byte
    {
        // The first two never change their layout, whatever else does, so that two
        // different builds can always tell each other so.
        Hello = 1,    // joining PC: mark, build, then name and paint
        Refused = 2,  // host: why, and the host's build
        Welcome = 3,  // host: your number
        Lobby = 4,    // host: the race options and who is here
        SetUp = 5,    // host: get this race ready
        Ready = 6,    // joining PC: it is
        Go = 7,       // host: GO is at this time on the host's clock
        Finished = 8, // a car crossed the line for the last time
        Left = 9,     // host: this player has gone
        ToLobby = 10, // host: the race is over, back to the lobby
        Bye = 11,     // leaving on purpose
        Look = 12,    // joining PC: change my color and car
        Ping = 20,
        Pong = 21,
        Cars = 30,    // where the cars I run are, about 60 times a second
    }

    public enum RefusedWhy : byte { Build = 1, Full = 2, NotTheGame = 3 }

    /// <summary>Someone in the lobby. Id 0 is the host.</summary>
    public sealed class NetPlayer
    {
        public int Id;
        public string Name = "";
        public int Paint;
        public string Car = "";        // CarProfile Id
        public bool Ready;             // has the race loaded
        public ENetPacketPeer Peer;    // on the host only
        public ulong Heard;            // when a packet last came, ms
    }

    /// <summary>What the host has picked for the next race.</summary>
    public sealed class RaceOptions
    {
        public int Mode = 4;
        public int Laps = RaceSetup.DefaultLaps;
        public int AlternateLaps = 1;  // how many of them by the alternate route, before RaceSetup.FitAlternate
        public int Computers = 4;
        public AiLevel Level = AiLevel.Medium;
        public bool CatchUp;           // AI racers only
        public bool Obstacles = true;  // things that get in the way, like snowmen
        public LightChoice Light;      // time of day and fog, the same for everyone
    }

    /// <summary>Where one car is and what it is doing, as sent between PCs.</summary>
    public struct CarState
    {
        public const byte FlagDrift = 1, FlagBoost1 = 2, FlagBoost2 = 4, FlagEnergy = 8, FlagGhost = 16, FlagBranch = 32, FlagPad = 64;

        public byte Car;            // its place on the grid
        public byte Flags;
        public Vector3 Position, Velocity, Spin;
        public Quaternion Turn;
        public byte Throttle;       // 0 to 255
        public byte Energy;
        public byte Charge;
        public sbyte Slip;          // degrees
        public byte Lap;
        public ushort Index, BranchIndex;
        public float Distance;

        public void Write(BinaryWriter w)
        {
            w.Write(Car);
            w.Write(Flags);
            w.Write(Position.X); w.Write(Position.Y); w.Write(Position.Z);
            Small(w, Velocity, 100.0f);
            Small(w, Spin, 1000.0f);
            Quaternion q = Turn.W < 0.0f ? new Quaternion(-Turn.X, -Turn.Y, -Turn.Z, -Turn.W) : Turn;
            Small(w, new Vector3(q.X, q.Y, q.Z), 32000.0f);
            w.Write(Throttle); w.Write(Energy); w.Write(Charge); w.Write(Slip); w.Write(Lap);
            w.Write(Index); w.Write(BranchIndex);
            w.Write(Distance);
        }

        public static CarState Read(BinaryReader r)
        {
            var s = new CarState { Car = r.ReadByte(), Flags = r.ReadByte(), Position = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) };
            s.Velocity = Small(r, 100.0f);
            s.Spin = Small(r, 1000.0f);
            Vector3 q = Small(r, 32000.0f);
            s.Turn = new Quaternion(q.X, q.Y, q.Z, Mathf.Sqrt(Mathf.Max(0.0f, 1.0f - q.LengthSquared()))).Normalized();
            s.Throttle = r.ReadByte(); s.Energy = r.ReadByte(); s.Charge = r.ReadByte(); s.Slip = r.ReadSByte(); s.Lap = r.ReadByte();
            s.Index = r.ReadUInt16(); s.BranchIndex = r.ReadUInt16();
            s.Distance = r.ReadSingle();
            return s;
        }

        /// <summary>Whether every number in it makes sense. Anything can arrive on a network port.</summary>
        public readonly bool Sound => Position.IsFinite() && Position.Length() < 50000.0f && float.IsFinite(Distance);

        private static void Small(BinaryWriter w, Vector3 v, float scale)
        {
            for (int i = 0; i < 3; i++) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v[i] * scale), short.MinValue, short.MaxValue));
        }

        private static Vector3 Small(BinaryReader r, float scale) => new Vector3(r.ReadInt16() / scale, r.ReadInt16() / scale, r.ReadInt16() / scale);
    }

    /// <summary>Building and reading packets.</summary>
    public static class NetPacket
    {
        public const uint Mark = 0x52564F48; // "HOVR"

        public static byte[] Make(NetMessage message, System.Action<BinaryWriter> body = null)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream, Encoding.UTF8);
            writer.Write((byte)message);
            body?.Invoke(writer);
            writer.Flush();
            return stream.ToArray();
        }

        public static BinaryReader Read(byte[] packet) => new BinaryReader(new MemoryStream(packet, false), Encoding.UTF8);

        /// <summary>A name fit to show: one short line of ordinary characters.</summary>
        public static string CleanName(string name, string fallback = "Player")
        {
            var kept = new StringBuilder();
            foreach (char c in (name ?? "").Trim())
            {
                if (!char.IsControl(c) && !char.IsSurrogate(c) && kept.Length < 14) kept.Append(c);
            }

            string clean = kept.ToString().Trim();
            return clean.Length > 0 ? clean : fallback;
        }
    }
}
