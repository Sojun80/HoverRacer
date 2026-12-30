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
        public float Limit;     // how far round a car should be at most, so that it is off the ceiling before that ends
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
        private const float LetDown = 1.2f;       // radians up the wall (about 70 degrees) a car is at most by the time the ceiling opens
        public const float OpeningShare = 0.4f;   // of the way out of a pipe is the ceiling opening. Before that, cars are let down

        private readonly List<float> _pipeLimits = new List<float>();

        public bool HasPipe(int i) => Tubes.Count > 0 && Tubes[Wrap(i)].IsPipe;

        /// <summary>
        /// How far round the wall a car should be at most at each sample of a pipe. On the way out that comes down from
        /// the ceiling to low on the wall first, and only then does the ceiling open.
        /// </summary>
        internal void FindPipeLimits()
        {
            _pipeLimits.Clear();
            for (int i = 0; i < Count; i++) _pipeLimits.Add(Tubes[i].IsPipe && !Tubes[i].IsClosed ? Mathf.Max(Mathf.Min(Tubes[i].Reach(-1), Tubes[i].Reach(1)) - 1.5f, 3.0f) : NoLimit);
            for (int open = 1; open < Count; open++)
            {
                if (Tubes[open].IsClosed || !Tubes[open - 1].IsClosed) continue;
                int end = open;
                while (end < Count - 1 && Tubes[end].IsPipe) end++;
                int before = Mathf.RoundToInt((end - open) * (1.0f / OpeningShare - 1.0f));
                for (int i = Mathf.Max(open - before, 0); i < end; i++)
                {
                    TubeSlice t = Tubes[i];
                    float lean = i < open ? Mathf.Lerp(Mathf.Pi, LetDown, Mathf.SmoothStep(open - before, open, i)) : LetDown * (1.0f - Mathf.SmoothStep(open, open + 0.8f * (end - open), i));
                    _pipeLimits[i] = Mathf.Min(t.Floor, 9.0f) + t.Round * lean; // and well clear of the road's edge at the end
                }
            }
        }

        private const float NoLimit = 1000.0f;

        /// <summary>How far along the letting down is at sample i of a pipe, 0 to 1: where the ceiling is about to end.</summary>
        public float NearCeilingEnd(int i)
        {
            i = Wrap(i);
            return !HasPipe(i) || _pipeLimits[i] >= NoLimit ? 0.0f : Mathf.Clamp((Mathf.Pi - (_pipeLimits[i] - Tubes[i].Floor) / Tubes[i].Round) / 0.6f, 0.0f, 1.0f);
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
            float floor = Mathf.Lerp(a.Floor, b.Floor, f), round = Mathf.Lerp(a.Curve, b.Curve, f), x = off.Dot(right), y = off.Dot(up);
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
            };
            return true;
        }
    }
}
