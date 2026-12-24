using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The shape of an ice run at one sample: a flat floor whose sides curl up into
    /// walls, like a bobsled track. Everything across it is measured along the
    /// surface: s metres from the centre line, right positive, floor first and
    /// then up the wall. With no curl on either side it is plain flat road.
    /// </summary>
    public struct TubeSlice
    {
        /// <summary>How tightly the walls curl. The car floats 1.2 m up, so it follows a circle that much smaller.</summary>
        public const float Radius = 9.0f;

        public float Floor;       // half the flat part, metres
        public float Left, Right; // how far each wall curls up, radians (1.57 = upright, more leans over the road)

        public bool IsTube => Left > 0.001f || Right > 0.001f;
        public float Curl(int side) { return side < 0 ? Left : Right; }

        /// <summary>From the centre line to the top of a wall, measured along the surface.</summary>
        public float Reach(int side) { return Floor + Radius * Curl(side); }

        /// <summary>Metres right of the centre line and metres up, for a point s metres across the surface.</summary>
        public Vector2 At(float s)
        {
            float a = Mathf.Max(Mathf.Abs(s) - Floor, 0.0f) / Radius;
            float x = Mathf.Min(Mathf.Abs(s), Floor) + Radius * Mathf.Sin(a);
            return new Vector2(x * Mathf.Sign(s), Radius * (1.0f - Mathf.Cos(a)));
        }

        /// <summary>How far the surface leans at s, radians, signed like s.</summary>
        public float Lean(float s) { return Mathf.Max(Mathf.Abs(s) - Floor, 0.0f) / Radius * Mathf.Sign(s); }

        /// <summary>Half the width seen from above.</summary>
        public float HalfWidth(int side) { return Floor + Radius * Mathf.Sin(Mathf.Min(Curl(side), Mathf.Pi * 0.5f)); }

        // The surface is cut into strips at the same places on every slice, so slices join up:
        // from the top of the left wall (0) across the floor to the top of the right one (Strips).
        public const int WallStrips = 16, FloorStrips = 4, Strips = 2 * WallStrips + FloorStrips;

        /// <summary>Where cut k is, in metres across the surface.</summary>
        public float Cut(int k)
        {
            if (k < WallStrips) return -Floor - Radius * Left * (1.0f - k / (float)WallStrips);
            if (k > WallStrips + FloorStrips) return Floor + Radius * Right * ((k - WallStrips - FloorStrips) / (float)WallStrips);
            return Mathf.Lerp(-Floor, Floor, (k - WallStrips) / (float)FloorStrips);
        }
    }

    public partial class TrackPath
    {
        /// <summary>The ice run's shape at each sample, or empty on a track without any.</summary>
        public readonly List<TubeSlice> Tubes = new List<TubeSlice>();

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
        private readonly List<(float s, float floor, float left, float right)> _tubes = new List<(float, float, float, float)>();

        /// <summary>
        /// Shape of an ice run at distance s: half the flat floor (metres) and how far the
        /// left and right walls curl up (degrees), eased between keys. Start and end each run
        /// with a key of no curl, where the floor is the road's own half width; between runs
        /// the road is flat.
        /// </summary>
        public TrackPathBuilder Tube(float s, float floor, float leftDeg, float rightDeg)
        {
            _tubes.Add((s, floor, Mathf.DegToRad(leftDeg), Mathf.DegToRad(rightDeg)));
            return this;
        }

        private void AddTubes(TrackPath path, int startIndex, int n)
        {
            if (_tubes.Count == 0) return;
            for (int j = 0; j < n; j++)
            {
                float s = (j + startIndex) % n * TrackPath.Step;
                // Where a run starts and ends its floor is the whole road.
                float FloorOf((float s, float floor, float left, float right) key) => key.left + key.right > 0.0f ? key.floor : path.HalfWidth(j);
                var slice = new TubeSlice { Floor = path.HalfWidth(j) };
                for (int k = 0; k < _tubes.Count - 1; k++)
                {
                    var a = _tubes[k];
                    var b = _tubes[k + 1];
                    if (s < a.s || s > b.s || a.left + a.right + b.left + b.right <= 0.0f) continue;
                    float f = (s - a.s) / Mathf.Max(b.s - a.s, 0.01f);
                    f = f * f * (3.0f - 2.0f * f);
                    slice = new TubeSlice { Floor = Mathf.Lerp(FloorOf(a), FloorOf(b), f), Left = Mathf.Lerp(a.left, b.left, f), Right = Mathf.Lerp(a.right, b.right, f) };
                }

                path.Tubes.Add(slice);
                if (!slice.IsTube) continue;
                path.Widths[j] = 2.0f * Mathf.Max(slice.HalfWidth(-1), slice.HalfWidth(1));
                path.LeftEdge[j] = path.HalfWidth(j);
                path.LeftWalls[j] = path.RightWalls[j] = TrackPath.Merged; // the ice is the wall
            }
        }
    }
}
