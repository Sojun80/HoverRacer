using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace HoverRacer
{
    /// <summary>A track's best times and ghosts.</summary>
    public sealed class TrackRecord
    {
        public double Best = -1, BestMain = -1, BestAlternate = -1;
        /// <summary>The best lap of all, by either route.</summary>
        public GhostLap BestLap;
        /// <summary>The best first lap, from the countdown.</summary>
        public GhostLap BestStart;
    }

    /// <summary>
    /// Keeps each track's best times and ghosts in user://ghosts between runs, one
    /// file per track. The file holds the shape of the track it was driven on, and
    /// is ignored on any other shape. A missing, damaged or unreadable file just
    /// means no record yet; nothing here can stop the game.
    /// </summary>
    public static class GhostStore
    {
        public const string Folder = "user://ghosts";
        private const uint Magic = 0x47564F48; // "HOVG"
        private const int Version = 1;
        private const int HeaderSize = 20;
        private const int LargestFile = 32 * 1024 * 1024;
        private const float SameWithin = 0.05f; // metres: rounding differs a little between computers

        private static Task _writing = Task.CompletedTask;

        public static string PathFor(string trackName)
        {
            return ProjectSettings.GlobalizePath($"{Folder}/{trackName.Replace(" ", "")}.ghost");
        }

        /// <summary>The numbers that make a track's shape: both roads, their widths and walls, the
        /// checkpoints and what lies on the road. Take it before the track is built.</summary>
        public static float[] LayoutOf(TrackPath track)
        {
            var n = new List<float>();
            for (TrackPath road = track; road != null; road = road == track ? track.Branch : null)
            {
                n.Add(road.Count);
                for (int i = 0; i < road.Count; i++)
                {
                    n.Add(road.Points[i].X);
                    n.Add(road.Points[i].Y);
                    n.Add(road.Points[i].Z);
                    n.Add(road.HalfWidth(i));
                    n.Add(i < road.Banks.Count ? road.Banks[i] : 0.0f);
                    n.Add(i < road.LeftWalls.Count ? road.LeftWalls[i] : 0.0f);
                    n.Add(i < road.RightWalls.Count ? road.RightWalls[i] : 0.0f);
                    n.Add(i < road.Gap.Count && road.Gap[i] ? 1.0f : 0.0f);
                }

                foreach (RoadPatch p in road.Patches)
                {
                    n.AddRange(new[] { p.From, p.To, p.Centre, p.Width, p.Water ? 1.0f : 0.0f });
                }

                foreach (BoostPad p in road.Pads)
                {
                    n.AddRange(new[] { p.From, p.Length, p.Centre, p.Width });
                }

                foreach (int checkpoint in road.Checkpoints)
                {
                    n.Add(checkpoint);
                }
            }

            // Short cuts and bowls, only for tracks that have them, so that the records of the others stay.
            foreach (TrackCut c in track.Cuts) n.AddRange(new[] { c.From, c.To, c.Side, c.Width, c.Hump });
            if (track.File != null) foreach (TubeSlice t in track.Tubes) if (t.IsTube) n.AddRange(t.IsPipe ? new[] { t.Floor, t.Left, t.Right, t.Curve } : new[] { t.Floor, t.Left, t.Right });
            n.AddRange(new[] { track.BranchFrom, track.BranchTo, track.OffRoad ? 1.0f : 0.0f });
            return n.ToArray();
        }

        /// <summary>The saved record for a track of this shape, or an empty one.</summary>
        public static TrackRecord Load(string trackName, float[] layout)
        {
            try
            {
                Finish();
                string file = PathFor(trackName);
                if (!File.Exists(file))
                {
                    return new TrackRecord();
                }

                if (new FileInfo(file).Length > LargestFile)
                {
                    throw new InvalidDataException("too big");
                }

                return Read(File.ReadAllBytes(file), layout) ?? new TrackRecord();
            }
            catch (Exception e)
            {
                GD.Print($"Saved ghost for {trackName} can't be read, starting fresh: {e.Message}");
                return new TrackRecord();
            }
        }

        /// <summary>Save in the background, so crossing the line never waits for the disk.</summary>
        public static void Save(string trackName, float[] layout, TrackRecord record)
        {
            // A copy of the record, since the next lap may change it. Finished laps never change.
            var copy = new TrackRecord { Best = record.Best, BestMain = record.BestMain, BestAlternate = record.BestAlternate, BestLap = record.BestLap, BestStart = record.BestStart };
            string file = PathFor(trackName);
            _writing = _writing.ContinueWith(_ =>
            {
                try
                {
                    // Written beside the old file and then swapped in, so a crash or a
                    // power cut half way leaves the old one whole.
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                    File.WriteAllBytes(file + ".new", Write(layout, copy));
                    File.Move(file + ".new", file, true);
                }
                catch (Exception e)
                {
                    GD.Print($"Couldn't save the ghost for {trackName}: {e.Message}");
                }
            }, TaskScheduler.Default);
        }

        /// <summary>Wait for a save that is still being written.</summary>
        public static void Finish()
        {
            _writing.Wait(3000);
        }

        /// <summary>The whole file, built in one buffer of the right size.</summary>
        private static byte[] Write(float[] layout, TrackRecord r)
        {
            bool same = r.BestStart == r.BestLap;
            int length = SizeOf(layout.Length) + 3 * sizeof(double) + SizeOf(r.BestLap) + 1 + (same ? 0 : SizeOf(r.BestStart));
            var bytes = new byte[HeaderSize + length];
            using var w = new BinaryWriter(new MemoryStream(bytes));
            w.Write(Magic);
            w.Write(Version);
            w.Write(length);
            w.Write(0UL); // the checksum, filled in last
            WriteFloats(w, layout);
            w.Write(r.Best);
            w.Write(r.BestMain);
            w.Write(r.BestAlternate);
            WriteLap(w, r.BestLap);
            w.Write(same);
            if (!same)
            {
                WriteLap(w, r.BestStart);
            }

            w.Seek(HeaderSize - sizeof(ulong), SeekOrigin.Begin);
            w.Write(Checksum(bytes, HeaderSize, length));
            return bytes;
        }

        private static int SizeOf(int floats) => sizeof(int) + floats * sizeof(float);

        private static int SizeOf(GhostLap lap) => 1 + (lap == null ? 0 : sizeof(double) + SizeOf(lap.Data.Count));

        /// <summary>Null if the file belongs to another shape of the track or another version of the game.</summary>
        private static TrackRecord Read(byte[] bytes, float[] layout)
        {
            using var r = new BinaryReader(new MemoryStream(bytes));
            if (bytes.Length < HeaderSize || r.ReadUInt32() != Magic)
            {
                throw new InvalidDataException("not a ghost file");
            }

            if (r.ReadInt32() != Version)
            {
                return null;
            }

            int length = r.ReadInt32();
            if (length != bytes.Length - HeaderSize || r.ReadUInt64() != Checksum(bytes, HeaderSize, length))
            {
                throw new InvalidDataException("damaged");
            }

            if (!SameLayout(ReadFloats(r), layout))
            {
                return null;
            }

            var record = new TrackRecord { Best = r.ReadDouble(), BestMain = r.ReadDouble(), BestAlternate = r.ReadDouble() };
            record.BestLap = ReadLap(r);
            record.BestStart = r.ReadBoolean() ? record.BestLap : ReadLap(r);
            return record;
        }

        private static void WriteLap(BinaryWriter w, GhostLap lap)
        {
            w.Write(lap != null);
            if (lap != null)
            {
                w.Write(lap.LapTime);
                WriteFloats(w, CollectionsMarshal.AsSpan(lap.Data));
            }
        }

        private static GhostLap ReadLap(BinaryReader r)
        {
            if (!r.ReadBoolean())
            {
                return null;
            }

            var lap = new GhostLap(r.ReadDouble(), ReadFloats(r));
            return lap.Complete ? lap : null;
        }

        private static void WriteFloats(BinaryWriter w, ReadOnlySpan<float> values)
        {
            w.Write(values.Length);
            w.Write(MemoryMarshal.AsBytes(values));
        }

        private static float[] ReadFloats(BinaryReader r)
        {
            int count = r.ReadInt32();
            if (count < 0 || count > (r.BaseStream.Length - r.BaseStream.Position) / sizeof(float))
            {
                throw new InvalidDataException("damaged");
            }

            var values = new float[count];
            Buffer.BlockCopy(r.ReadBytes(count * sizeof(float)), 0, values, 0, count * sizeof(float));
            return values;
        }

        private static bool SameLayout(float[] a, float[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (!(Mathf.Abs(a[i] - b[i]) <= SameWithin))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>FNV-1a: catches a file that was cut short or scrambled.</summary>
        private static ulong Checksum(byte[] data, int from, int length)
        {
            ulong h = 14695981039346656037UL;
            for (int i = from; i < from + length; i++)
            {
                h = (h ^ data[i]) * 1099511628211UL;
            }

            return h;
        }
    }
}
