using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// One way round a track, for the AI racers: the road's shape sample by
    /// sample, a smooth line through it and how fast each part of that line can be
    /// taken. Worked out once from the TrackPath and a car's own tuning when a race
    /// loads, and shared by every driver of that car.
    /// </summary>
    public sealed class RacingLine
    {
        public const float EdgeRoom = 2.4f; // metres kept between the car's middle and the road edge

        private const float PipeRoom = 7.0f;     // and how far to each side it may go in a pipe: some way up the walls, enough to pass

        public readonly TrackPath Track;
        public readonly bool Alternate;
        public readonly int Count;
        public readonly Vector3[] Centre, Right, Up, Along;
        public readonly float[] Left, RightEdge;  // how far the middle of the car may go either way, metres right of the centre
        public readonly float[] Offset;           // the line, metres right of the centre
        public readonly float[] Bend;             // how tightly it turns there, 1/m; positive = right
        public readonly float[] Speed;            // m/s, with room to brake for what follows
        public readonly int[] Main;               // the sample of the main road level with this one
        public readonly float[] NeedSpeed;        // on the run-up to a jump: the least speed to arrive with. 0 elsewhere
        public readonly bool[] FlatOut;           // the whole run-up the track gives a jump: no cruising here, though corners still count
        public readonly bool[] Run;               // an ice run: its walls turn the car, so no braking or sliding
        public readonly bool[] Steady;            // no passing, mistakes or slowing down here (run-up and flight of a jump)
        public readonly int ForkAt, JoinAt;       // samples just before the routes part and just after they meet again, or -1

        private readonly List<RoadPatch>[] _patches;

        public RacingLine(TrackPath track, CraftTuning t, bool alternate)
        {
            Track = track;
            Alternate = alternate && track.Branch != null;
            var road = new List<(TrackPath path, int i, int main)>();
            if (Alternate)
            {
                for (int i = 0; i <= track.BranchFrom; i++) road.Add((track, i, i));
                for (int k = 1; k < track.Branch.Count - 1; k++) road.Add((track.Branch, k, track.BranchToMain(k)));
                for (int i = track.BranchTo + 1; i < track.Count; i++) road.Add((track, i, i));
            }
            else
            {
                for (int i = 0; i < track.Count; i++) road.Add((track, i, i));
            }

            int n = Count = road.Count;
            ForkAt = track.Branch != null ? track.BranchFrom : -1;
            JoinAt = track.Branch == null ? -1 : (Alternate ? track.BranchFrom + track.Branch.Count - 1 : track.BranchTo);
            Centre = new Vector3[n]; Right = new Vector3[n]; Up = new Vector3[n]; Along = new Vector3[n];
            Left = new float[n]; RightEdge = new float[n]; Offset = new float[n]; Bend = new float[n]; Speed = new float[n];
            Main = new int[n]; NeedSpeed = new float[n]; Steady = new bool[n]; FlatOut = new bool[n]; Run = new bool[n];
            _patches = new List<RoadPatch>[n];
            for (int j = 0; j < n; j++)
            {
                (TrackPath p, int i, int main) = road[j];
                Centre[j] = p.Points[i]; Right[j] = p.Rights[i]; Up[j] = p.Ups[i]; Along[j] = p.Tangents[i];
                Run[j] = p.HasTube(i);
                float half = !Run[j] ? p.HalfWidth(i) : (p.HasPipe(i) ? Mathf.Max(PipeRoom, p.Tubes[i].Floor) : p.Tubes[i].Floor) + EdgeRoom; // on a run the line stays on the floor; speed takes the car up the wall
                Left[j] = Mathf.Min(-half + EdgeRoom, 0.0f);
                RightEdge[j] = Mathf.Max(half - EdgeRoom, 0.0f);
                Main[j] = main;
                foreach (RoadPatch patch in p.Patches)
                {
                    if (i >= patch.From - 4 && i <= patch.To + 1) (_patches[j] ??= new List<RoadPatch>()).Add(patch);
                }
            }

            MarkJumps(road);
            FindLine();
            FindSpeeds(t);
        }

        public int Wrap(int i) => ((i % Count) + Count) % Count;

        /// <summary>How unwelcome a spot on the road is: drifted sand is slow and puddles are slippery.</summary>
        public float PatchCost(int i, float across)
        {
            List<RoadPatch> here = _patches[i];
            if (here == null) return 0.0f;
            float cost = 0.0f;
            foreach (RoadPatch patch in here)
            {
                if (patch.Width <= 0.0f) continue; // the whole road: no way round it
                float inside = patch.Width * 0.5f + 1.4f - Mathf.Abs(across - patch.Centre);
                if (inside > 0.0f) cost += Mathf.Min(inside, 2.0f) * (patch.Water || patch.Ice ? 1.5f : 3.0f);
            }

            return cost;
        }

        /// <summary>The nearest sample to a point, looking a little behind and ahead of the last one.</summary>
        public int Near(Vector3 at, int from, int back = 5, int ahead = 14)
        {
            int best = Wrap(from);
            float distance = float.MaxValue;
            for (int k = -back; k <= ahead; k++)
            {
                int i = Wrap(from + k);
                float d = Centre[i].DistanceSquaredTo(at);
                if (d < distance) { distance = d; best = i; }
            }

            return best;
        }

        /// <summary>The nearest sample anywhere round the lap.</summary>
        public int Find(Vector3 at)
        {
            int best = 0;
            float distance = float.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                float d = Centre[i].DistanceSquaredTo(at);
                if (d < distance) { distance = d; best = i; }
            }

            return best;
        }

        /// <summary>The run-up to every hole in the road: get there fast, straight and settled.</summary>
        private void MarkJumps(List<(TrackPath path, int i, int main)> road)
        {
            for (int j = 0; j < Count; j++)
            {
                bool hole = road[j].path.Gap[road[j].i], before = road[Wrap(j - 1)].path.Gap[road[Wrap(j - 1)].i];
                if (!hole || before) continue;
                float clear = 150.0f;
                int runUp = -1;
                foreach (TrackLedge ledge in Track.Ledges)
                {
                    if (road[j].path == Track && Mathf.Abs(ledge.Lip - road[j].i) <= 2) { clear = ledge.ClearSpeed; runUp = ledge.RunUp; }
                }

                int length = 0;
                while (road[Wrap(j + length)].path.Gap[road[Wrap(j + length)].i] && length < 100) length++;
                for (int k = -45; k < length + 25; k++) Steady[Wrap(j + k)] = true;
                for (int k = -70; k <= 0; k++) NeedSpeed[Wrap(j + k)] = (clear + 38.0f) / 3.6f;
                // A slow driver needs longer: from as far back as a car that fell in is put down again.
                for (int k = 0; runUp >= 0 && k < Count; k++)
                {
                    int i = Wrap(j - k);
                    FlatOut[i] = true;
                    if (road[i].path == Track && road[i].i == runUp) break;
                }
            }
        }

        /// <summary>
        /// Pull a line through the road like a stretched rope, held inside the edges:
        /// wide on the way in, close to the inside in the middle, wide on the way out.
        /// </summary>
        private void FindLine()
        {
            int n = Count;
            const int reach = 3;
            const float use = 0.72f; // share of the road the line may use; the rest is for passing and mistakes
            for (int pass = 0; pass < 400; pass++)
            {
                for (int i = 0; i < n; i++)
                {
                    int a = i >= reach ? i - reach : i + n - reach, b = i + reach < n ? i + reach : i + reach - n;
                    Vector3 middle = (Centre[a] + Right[a] * Offset[a] + Centre[b] + Right[b] * Offset[b]) * 0.5f;
                    float pull = Mathf.Lerp(Offset[i], (middle - Centre[i]).Dot(Right[i]), 0.5f);
                    if (_patches[i] != null) pull = AroundPatches(i, pull);
                    Offset[i] = Mathf.Clamp(pull, Left[i] * use, RightEdge[i] * use);
                }
            }

            // The approach to a patch has to bend round it too, not jump sideways at its edge.
            for (int pass = 0; pass < 12; pass++)
            {
                for (int i = 0; i < n; i++)
                {
                    Offset[i] = (Offset[Wrap(i - 1)] + Offset[i] * 2.0f + Offset[Wrap(i + 1)]) * 0.25f;
                }
            }
        }

        private float AroundPatches(int i, float across)
        {
            foreach (RoadPatch patch in _patches[i])
            {
                if (patch.Width <= 0.0f) continue;
                float room = patch.Width * 0.5f + 1.6f;
                if (Mathf.Abs(across - patch.Centre) < room)
                {
                    across = patch.Centre > 0.0f ? patch.Centre - room : patch.Centre + room;
                }
            }

            return across;
        }

        /// <summary>How much of a corner's pull is left where the line crosses slick ice.</summary>
        private float IceShare(int i)
        {
            foreach (RoadPatch patch in _patches[i] ?? new List<RoadPatch>())
            {
                if (patch.Ice && (patch.Width <= 0.0f || Mathf.Abs(Offset[i] - patch.Centre) < patch.Width * 0.5f)) return 0.6f;
            }

            return 1.0f;
        }

        private void FindSpeeds(CraftTuning t)
        {
            int n = Count;
            // The most sideways pull a sliding car gets out of its jets and pads. The share was
            // measured with a test driver on the first car, so a car that grips more corners faster.
            float corner = 0.71f * (t.JetDriftTurnPush + t.DriftGrip + t.DriftLean);
            float braking = 0.8f * t.BrakeDecel;
            Vector3 Line(int i) => Centre[Wrap(i)] + Right[Wrap(i)] * Offset[Wrap(i)];
            for (int i = 0; i < n; i++)
            {
                Vector3 a = Line(i - 6), b = Line(i), c = Line(i + 6);
                Vector2 before = new Vector2(b.X - a.X, b.Z - a.Z), after = new Vector2(c.X - b.X, c.Z - b.Z);
                Bend[i] = before.AngleTo(after) / (0.5f * (before.Length() + after.Length()));
                Speed[i] = Mathf.Min(200.0f, Run[i] ? 200.0f : Mathf.Sqrt(corner * IceShare(i) / Mathf.Max(Mathf.Abs(Bend[i]), 1e-5f)));
            }

            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = n - 1; i >= 0; i--)
                {
                    float next = Speed[(i + 1) % n];
                    Speed[i] = Mathf.Min(Speed[i], Mathf.Sqrt(next * next + 2.0f * braking * TrackPath.Step));
                }
            }
        }
    }
}
