using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>Where something is inside a pipe.</summary>
    public struct PipeSpot
    {
        public Vector3 Up;      // straight off the wall there, toward the middle of the pipe
        public Vector3 Along;   // the way the pipe goes
        public Vector3 Across;  // round the wall, to the right as a car driving along sees it
        public float S;         // metres round the wall from the lowest line, right positive; the ceiling is at half the way round
        public float Off;       // metres off the wall
        public float Hold;      // how much the pipe holds a car in place of gravity, 0 to 1
        public float Limit;     // on the way in, how far round a car should be at most, while the sides are still low
        public bool Unrolling;  // on the way out, where the pipe unrolls into flat road
        public float Curve;     // the pipe's radius
        public bool Closed;     // the wall goes all the way round here
    }

    public partial struct TubeSlice
    {
        /// <summary>This shape as part of a pipe, which holds a car wherever it is on the wall once the sides are up.</summary>
        public TubeSlice AsPipe(float curve)
        {
            Curve = curve;
            Hold = Mathf.SmoothStep(Mathf.DegToRad(60.0f), Mathf.DegToRad(120.0f), Mathf.Min(Left, Right));
            return this;
        }

        public bool IsClosed => IsPipe && Left > 3.13f && Right > 3.13f;
    }

    /// <summary>
    /// Pipes: road whose sides curl up until they meet overhead, so there is wall all the way round. The pipe holds a
    /// car to its wall in place of gravity (HoverCraft.Pipe.cs), so it can be driven upside down.
    /// </summary>
    public partial class TrackPath
    {
        // The way out. The pipe splits high up on the right, where nobody has a reason to be, and unrolls to the left
        // like a carpet: floor, wall and ceiling all come down to be one wide flat road, and that narrows to the road's
        // own width. A car stays on the piece of wall it is on and is carried the right way up.
        private const float SeamLeft = 225.0f, SeamRight = 135.0f; // degrees of wall on each side of the lowest line
        private const float FlatLeft = 46.0f, FlatRight = 31.0f;   // metres of it left once it lies flat
        private const float CeilingOut = 0.7f;                     // where the ceiling's lane ends up on the road, as a share of the way to its left edge
        private const float EdgeGrip = 0.5f;                       // metres past the edge where a car is still held
        private const float Flattest = 3000.0f;                    // metres, the radius that counts as flat

        private readonly List<float> _pipeLimits = new List<float>(), _pipeEnds = new List<float>(), _pipeRadius = new List<float>();
        private readonly List<Vector2> _lanes = new List<Vector2>(); // how wide the lanes are drawn on the left and the right, 1 = as in the pipe

        public bool HasPipe(int i) => Tubes.Count > 0 && Tubes[Wrap(i)].IsPipe;

        /// <summary>Metres from sample i of a pipe to where it starts to unroll. Less than 0 past that.</summary>
        public float ToPipeEnd(int i) => _pipeEnds[Wrap(i)];

        /// <summary>The radius of the whole pipe that sample i is part of, also where it is being unrolled.</summary>
        public float PipeRadius(int i) => _pipeRadius[Wrap(i)];

        /// <summary>A place across the wall counted in the pipe's own lanes, which run on over the unrolled part and narrow with the road.</summary>
        public float LaneAt(int i, float s) => s / (s < 0.0f ? _lanes[Wrap(i)].X : _lanes[Wrap(i)].Y);

        /// <summary>
        /// Shapes the way out of a pipe: `along` metres into it, over `unroll` metres it goes flat and over `narrow`
        /// metres it narrows to the road. The wall's bend goes evenly, so nothing jolts a car.
        /// </summary>
        internal void UnrollPipe(int i, float along, float unroll, float narrow, float round)
        {
            float f = Mathf.Clamp(along / unroll, 0.0f, 1.0f), g = Mathf.Clamp((along - unroll) / narrow, 0.0f, 1.0f);
            f = Even(f);
            g = Even(g);
            float left = Mathf.Lerp(Mathf.DegToRad(SeamLeft) * round, FlatLeft, f), right = Mathf.Lerp(Mathf.DegToRad(SeamRight) * round, FlatRight, f);
            float half = LeftEdge[i], bend = Mathf.Max((1.0f - f) / round, 1.0f / Flattest);
            _lanes[i] = new Vector2(Mathf.Lerp(1.0f, CeilingOut * half / (Mathf.Pi * round), g), Mathf.Lerp(1.0f, half / right, g));
            left = Mathf.Lerp(left, half, g);
            right = Mathf.Lerp(right, half, g);
            Tubes[i] = new TubeSlice { Left = left * bend, Right = right * bend, Curve = 1.0f / bend, Hold = 1.0f, Unrolling = true };
            Widths[i] = 2.0f * Mathf.Max(Tubes[i].HalfWidth(-1), Tubes[i].HalfWidth(1));
            LeftEdge[i] = Widths[i] * 0.5f;
            // Once it is flat it has a wall along each edge, like the road it turns into.
            float wall = Mathf.SmoothStep(0.0f, 1.0f, (along - unroll) / 40.0f);
            LeftWalls[i] = along < unroll ? Merged : LeftWalls[i] * wall;
            RightWalls[i] = along < unroll ? Merged : RightWalls[i] * wall;
        }

        private static float Even(float f) => f * f * f * (10.0f - 15.0f * f + 6.0f * f * f); // 0 to 1, with no kick at either end

        /// <summary>The shape at sample j as the end of the strips from the one before it. The road a pipe ends in counts as its last flat piece.</summary>
        public TubeSlice SliceAfter(int j)
        {
            TubeSlice b = Tubes[Wrap(j)];
            if (b.IsPipe || !Tubes[Wrap(j - 1)].Unrolling) return b;
            return new TubeSlice { Left = b.Floor / Flattest, Right = b.Floor / Flattest, Curve = Flattest };
        }

        /// <summary>The shape at sample i, cut open at the same place as the next one, so that the strips between them don't twist.</summary>
        public TubeSlice SliceBefore(int i)
        {
            TubeSlice a = Tubes[i], b = Tubes[Wrap(i + 1)];
            if (!b.Unrolling || !a.IsClosed) return a;
            a.Left = Mathf.DegToRad(SeamLeft);
            a.Right = Mathf.DegToRad(SeamRight);
            return a;
        }

        /// <summary>Gets the lists for pipes ready, one entry for each sample.</summary>
        internal void StartPipes()
        {
            _pipeLimits.Clear(); _pipeEnds.Clear(); _pipeRadius.Clear(); _lanes.Clear();
            for (int i = 0; i < Count; i++)
            {
                TubeSlice t = Tubes[i];
                _pipeLimits.Add(t.IsPipe && !t.IsClosed ? Mathf.Max(Mathf.Min(t.Reach(-1), t.Reach(1)) - 1.5f, 3.0f) : NoLimit);
                _pipeEnds.Add(NoLimit * 10.0f);
                _pipeRadius.Add(t.Round);
                _lanes.Add(Vector2.One);
            }
        }

        /// <summary>Notes for sample i how far it is to the end of its pipe.</summary>
        internal void NotePipeEnd(int i, float metres, float round)
        {
            _pipeEnds[i] = metres;
            _pipeRadius[i] = round;
            if (metres < 0.0f) _pipeLimits[i] = NoLimit;
        }

        private const float NoLimit = 1000.0f;

        /// <summary>The way a lane goes at sample i.</summary>
        private Vector3 LaneAlong(int i, float lane)
        {
            Vector3 On(int k) => TubePoint(k, lane * (lane < 0.0f ? _lanes[Wrap(k)].X : _lanes[Wrap(k)].Y));
            int next = Tubes[Wrap(i + 1)].IsPipe ? i + 1 : i;
            return On(next) - On(i - 1);
        }

        /// <summary>Works out where a point is in a pipe. False if it isn't in one. `near` is the sample found last time (-1 = look everywhere).</summary>
        public bool InPipe(Vector3 at, ref int near, out PipeSpot spot)
        {
            spot = default;
            if (Tubes.Count == 0) return false;
            if (near >= Count || (near >= 0 && Points[near].DistanceSquaredTo(at) > 60.0f * 60.0f)) near = -1;
            int from = near < 0 ? 0 : near - 12, to = near < 0 ? Count : near + 12;
            float best = float.MaxValue;
            for (int k = from; k < to; k++)
            {
                int n = Wrap(k);
                float d = Points[n].DistanceSquaredTo(at);
                if (d < best) { best = d; near = n; }
            }

            int i = near;
            if (!Tubes[i].IsPipe) return false;
            // The slice of the pipe through the point, between two samples.
            float f = (at - Points[i]).Dot(Tangents[i]) / Step;
            int j = Wrap(i + (f < 0.0f ? -1 : 1));
            f = Mathf.Clamp(Mathf.Abs(f), 0.0f, 1.0f);
            TubeSlice a = Tubes[i], b = Tubes[j].IsPipe ? Tubes[j] : a;
            Vector3 along = Tangents[i].Lerp(Tangents[j], f).Normalized(), right = Rights[i].Lerp(Rights[j], f), up = Ups[i].Lerp(Ups[j], f), off = at - Points[i].Lerp(Points[j], f);
            float floor = Mathf.Lerp(a.Floor, b.Floor, f), round = 1.0f / Mathf.Lerp(1.0f / a.Curve, 1.0f / b.Curve, f), x = off.Dot(right), y = off.Dot(up);
            float side = x < 0.0f ? -1.0f : 1.0f, turn = 0.0f, high = y;
            if (Mathf.Abs(x) > floor)
            {
                var arm = new Vector2(Mathf.Abs(x) - floor, round - y); // from the middle of the curl
                turn = Mathf.Atan2(arm.X, arm.Y);
                high = round - arm.Length();
            }
            else if (y > round)
            {
                turn = Mathf.Pi; // under the gap in the ceiling, where it opens
                high = 2.0f * round - y;
            }

            if (high < -1.5f) return false;
            float lean = turn * side;
            bool unrolling = a.Unrolling || b.Unrolling;
            if (unrolling)
            {
                // It is open somewhere: past the edge there is nothing to hold a car, and it falls.
                float left = Mathf.Lerp(a.Unrolling ? a.Left : Mathf.DegToRad(SeamLeft), b.Unrolling ? b.Left : Mathf.DegToRad(SeamLeft), f);
                float rightMost = Mathf.Lerp(a.Unrolling ? a.Right : Mathf.DegToRad(SeamRight), b.Unrolling ? b.Right : Mathf.DegToRad(SeamRight), f);
                if (lean > rightMost && lean - Mathf.Tau > -left - (lean - rightMost)) lean -= Mathf.Tau;
                if (lean > rightMost + EdgeGrip / round || lean < -left - EdgeGrip / round) return false;
                side = lean < 0.0f ? -1.0f : 1.0f;
                turn = Mathf.Abs(lean);
            }

            spot = new PipeSpot
            {
                Up = (up * Mathf.Cos(lean) - right * Mathf.Sin(lean)).Normalized(),
                Across = (right * Mathf.Cos(lean) + up * Mathf.Sin(lean)).Normalized(),
                Along = along,
                S = side * (Mathf.Min(Mathf.Abs(x), floor) + round * turn),
                Off = high,
                Hold = Mathf.Lerp(a.Hold, b.Hold, f),
                Limit = Mathf.Lerp(_pipeLimits[i], Tubes[j].IsPipe && _pipeLimits[j] < NoLimit ? _pipeLimits[j] : _pipeLimits[i], f),
                Curve = round,
                Closed = a.IsClosed && b.IsClosed,
                Unrolling = unrolling,
            };
            if (unrolling)
            {
                // The wall itself moves over and down as it goes: along is the way its lanes go, and up is straight off it.
                if (!Tubes[j].IsPipe) j = i; // the last piece before the road
                float lane = Mathf.Lerp(LaneAt(i, spot.S), LaneAt(j, spot.S), f);
                Vector3 across = spot.Across;
                spot.Along = LaneAlong(i, lane).Normalized().Lerp(LaneAlong(j, lane).Normalized(), f).Normalized();
                spot.Across = (across - spot.Along * across.Dot(spot.Along)).Normalized();
                spot.Up = spot.Across.Cross(spot.Along);
            }

            return true;
        }
    }
}
