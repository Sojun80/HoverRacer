using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HoverRacer
{
    /// <summary>
    /// The shape of an ice run at one sample: a flat floor whose sides curl up into
    /// walls, like a bobsled track. Everything across it is measured along the
    /// surface: s metres from the centre line, right positive, floor first and
    /// then up the wall. With no curl on either side it is plain flat road.
    /// </summary>
    public partial struct TubeSlice
    {
        /// <summary>How tightly the walls curl. The car floats 1.2 m up, so it follows a circle that much smaller.</summary>
        public const float Radius = 9.0f;

        public float Floor;       // half the flat part, metres
        public float Left, Right; // how far each wall curls up, radians (1.57 = upright, more leans over the road)
        public float Curve;       // how tightly the walls of a pipe curl, metres. 0 for an ice run: Radius
        public float Hold;        // how much a pipe holds the car in place of gravity, 0 to 1. Always 0 on an ice run
        public bool Unrolling;    // on the way out of a pipe, where it unrolls into flat road (TrackPipe.cs)

        /// <summary>Part of a pipe (TrackPipe.cs), not an ice run.</summary>
        public bool IsPipe => Curve > 0.0f;
        /// <summary>The radius of the walls here, metres.</summary>
        public float Round => Curve > 0.0f ? Curve : Radius;

        public bool IsTube => Left > 0.001f || Right > 0.001f;
        public float Curl(int side) { return side < 0 ? Left : Right; }

        /// <summary>From the centre line to the top of a wall, measured along the surface.</summary>
        public float Reach(int side) { return Floor + Round * Curl(side); }

        /// <summary>Metres right of the centre line and metres up, for a point s metres across the surface.</summary>
        public Vector2 At(float s)
        {
            float a = Mathf.Max(Mathf.Abs(s) - Floor, 0.0f) / Round;
            float x = Mathf.Min(Mathf.Abs(s), Floor) + Round * Mathf.Sin(a);
            return new Vector2(x * Mathf.Sign(s), Round * (1.0f - Mathf.Cos(a)));
        }

        /// <summary>How far the surface leans at s, radians, signed like s.</summary>
        public float Lean(float s) { return Mathf.Max(Mathf.Abs(s) - Floor, 0.0f) / Round * Mathf.Sign(s); }

        /// <summary>Half the width seen from above.</summary>
        public float HalfWidth(int side) { return Floor + Round * Mathf.Sin(Mathf.Min(Curl(side), Mathf.Pi * 0.5f)); }

        // The surface is cut into strips at the same places on every slice, so slices join up:
        // from the top of the left wall (0) across the floor to the top of the right one (Strips).
        public const int WallStrips = 16, FloorStrips = 4, Strips = 2 * WallStrips + FloorStrips;

        /// <summary>Where cut k is, in metres across the surface.</summary>
        public float Cut(int k)
        {
            if (k < WallStrips) return -Floor - Round * Left * (1.0f - k / (float)WallStrips);
            if (k > WallStrips + FloorStrips) return Floor + Round * Right * ((k - WallStrips - FloorStrips) / (float)WallStrips);
            return Mathf.Lerp(-Floor, Floor, (k - WallStrips) / (float)FloorStrips);
        }
    }

    public partial class TrackPath
    {
        /// <summary>The ice run's shape at each sample, or empty on a track without any.</summary>
        public readonly List<TubeSlice> Tubes = new List<TubeSlice>();

        /// <summary>The ice runs of this road let a car fly off over the top: they don't save one that steers up the wall.</summary>
        public bool OpenRuns;

        public bool HasTube(int i) { return Tubes.Count > 0 && Tubes[Wrap(i)].IsTube; }

        /// <summary>A point on the surface of the ice run at sample i, s metres across it and `up` metres off it.</summary>
        public Vector3 TubePoint(int i, float s, float up = 0.0f)
        {
            i = Wrap(i);
            Vector2 p = Tubes[i].At(s);
            return Points[i] + Rights[i] * p.X + Ups[i] * p.Y + TubeUp(i, s) * up;
        }

        /// <summary>Straight off the surface of the ice run at sample i, s metres across it.</summary>
        public Vector3 TubeUp(int i, float s)
        {
            i = Wrap(i);
            float lean = Tubes[i].Lean(s);
            return Ups[i] * Mathf.Cos(lean) - Rights[i] * Mathf.Sin(lean);
        }
    }

    public partial class TrackPathBuilder
    {
        private readonly List<(float s, float floor, float left, float right, float curve)> _tubes = new List<(float, float, float, float, float)>();

        /// <summary>
        /// Shape of an ice run at distance s: half the flat floor (metres) and how far the
        /// left and right walls curl up (degrees), eased between keys. Start and end each run
        /// with a key of no curl, where the floor is the road's own half width; between runs
        /// the road is flat. With a `curve` between two keys the stretch is part of a pipe of that radius.
        /// </summary>
        public TrackPathBuilder Tube(float s, float floor, float leftDeg, float rightDeg, float curve = 0.0f)
        {
            _tubes.Add((s, floor, Mathf.DegToRad(leftDeg), Mathf.DegToRad(rightDeg), curve));
            return this;
        }

        private readonly List<(float from, float end, float unroll, float to, float round)> _pipeEnds = new List<(float, float, float, float, float)>();

        /// <summary>A pipe of radius `round`: over `close` metres its sides rise and shut, over the last `unroll` + `narrow` it becomes road again.</summary>
        public TrackPathBuilder Pipe(float from, float to, float round, float close, float unroll, float narrow)
        {
            float end = to - unroll - narrow;
            _pipeEnds.Add((from, end, unroll, to, round));
            return Tube(from, 0.0f, 0.0f, 0.0f, round).Tube(from + close, 0.0f, 180.0f, 180.0f, round).Tube(end, 0.0f, 180.0f, 180.0f, round).Tube(to, 0.0f, 0.0f, 0.0f, round);
        }

        private void AddTubes(TrackPath path, int startIndex, int n)
        {
            if (_tubes.Count == 0) return;
            var keys = _tubes.OrderBy(t => t.s).ToList(); // a track file gives its bowls first and then its pipes
            for (int j = 0; j < n; j++)
            {
                float s = (j + startIndex) % n * TrackPath.Step;
                // Where a run starts and ends its floor is the whole road.
                float FloorOf((float s, float floor, float left, float right, float curve) key) => key.left + key.right > 0.0f ? key.floor : path.HalfWidth(j);
                var slice = new TubeSlice { Floor = path.HalfWidth(j) };
                for (int k = 0; k < keys.Count - 1; k++)
                {
                    var a = keys[k];
                    var b = keys[k + 1];
                    if (s < a.s || s > b.s || a.left + a.right + b.left + b.right <= 0.0f) continue;
                    float f = (s - a.s) / Mathf.Max(b.s - a.s, 0.01f);
                    f = f * f * (3.0f - 2.0f * f);
                    slice = new TubeSlice { Floor = Mathf.Lerp(FloorOf(a), FloorOf(b), f), Left = Mathf.Lerp(a.left, b.left, f), Right = Mathf.Lerp(a.right, b.right, f) };
                    if (a.curve > 0.0f && b.curve > 0.0f) slice = slice.AsPipe(Mathf.Lerp(a.curve, b.curve, f));
                }

                path.Tubes.Add(slice);
                if (!slice.IsTube || _pipeEnds.Any(p => s > p.end && s <= p.to)) continue;
                path.Widths[j] = 2.0f * Mathf.Max(slice.HalfWidth(-1), slice.HalfWidth(1));
                path.LeftEdge[j] = path.HalfWidth(j);
                path.LeftWalls[j] = path.RightWalls[j] = TrackPath.Merged; // the ice is the wall
            }

            path.StartPipes();
            for (int j = 0; j < n; j++)
            {
                float s = (j + startIndex) % n * TrackPath.Step;
                foreach (var p in _pipeEnds)
                {
                    if (s < p.from || s > p.to) continue;
                    path.NotePipeEnd(j, p.end - s, p.round);
                    if (s > p.end) path.UnrollPipe(j, s - p.end, p.unroll, p.to - p.end - p.unroll, p.round);
                }
            }
        }
    }
}
