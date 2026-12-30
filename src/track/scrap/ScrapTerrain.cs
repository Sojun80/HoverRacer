using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The ground of a Scrap track: a height grid shaped from the road, its yards, cliffs and short cuts, so moving
    /// the road moves the heaps and pits with it. It is drawn and driven on. Far out it sinks into the flood.
    /// </summary>
    public class ScrapTerrain
    {
        /// <summary>A piece of road or short cut as the ground sees it.</summary>
        public sealed class Strip
        {
            public TrackPath Road;  // null for a short cut
            public TrackCut Cut;
            public Vector3[] Points, Rights;
            public float[] Half;
            public bool[] Clear;    // stands clear of the ground here: a bridge, or the hole of a jump
            public int Count => Points.Length;
        }

        public const float Cell = 6.0f;
        private const float Margin = 330.0f;

        public readonly List<Strip> Strips = new List<Strip>();
        private readonly TrackPath _path;
        private readonly Vector2 _origin;
        private readonly int _nx, _nz;
        private readonly float[] _height, _far;
        private readonly float _low;

        public Vector2 Min => _origin;
        public Vector2 Max => _origin + new Vector2(_nx - 1, _nz - 1) * Cell;
        public float Water => _path.WaterLevel;

        public ScrapTerrain(TrackPath path, TrackPath[] roads)
        {
            _path = path;
            foreach (TrackPath road in roads)
            {
                var s = new Strip { Road = road, Points = road.Points.ToArray(), Rights = road.Rights.ToArray(), Half = new float[road.Count], Clear = new bool[road.Count] };
                for (int i = 0; i < road.Count; i++)
                {
                    s.Half[i] = road.HalfWidth(i);
                    s.Clear[i] = road.Gap[i] || road.OnBridge(i);
                }

                Strips.Add(s);
            }

            foreach (TrackCut cut in path.Cuts)
            {
                cut.Lay(path);
                var s = new Strip { Cut = cut, Points = cut.Points, Rights = cut.Rights, Half = new float[cut.Points.Length], Clear = new bool[cut.Points.Length] };
                Array.Fill(s.Half, cut.Width * 0.5f);
                Strips.Add(s);
            }

            Vector2 min = new Vector2(1e9f, 1e9f), max = -min;
            foreach (Vector3 p in path.Points)
            {
                min = min.Min(new Vector2(p.X, p.Z));
                max = max.Max(new Vector2(p.X, p.Z));
            }

            _origin = min - new Vector2(Margin, Margin);
            _nx = Mathf.CeilToInt((max.X - min.X + 2.0f * Margin) / Cell) + 1;
            _nz = Mathf.CeilToInt((max.Y - min.Y + 2.0f * Margin) / Cell) + 1;
            _low = float.IsInfinity(path.WaterLevel) ? 0.0f : path.WaterLevel;
            _height = new float[_nx * _nz];
            _far = new float[_nx * _nz];
            Shape();
            Carve();
            UnderBridges();
            Trenches();
        }

        public float Height(float x, float z) { return Bilinear(_height, x, z); }
        public float Height(Vector3 p) { return Height(p.X, p.Z); }

        /// <summary>Metres from the edge of the nearest road or short cut.</summary>
        public float FromRoad(float x, float z) { return Bilinear(_far, x, z); }

        public Vector3 Normal(float x, float z)
        {
            return new Vector3(Height(x - 3, z) - Height(x + 3, z), 6.0f, Height(x, z - 3) - Height(x, z + 3)).Normalized();
        }

        private float Bilinear(float[] data, float x, float z)
        {
            float fx = Mathf.Clamp((x - _origin.X) / Cell, 0.0f, _nx - 1.001f), fz = Mathf.Clamp((z - _origin.Y) / Cell, 0.0f, _nz - 1.001f);
            int i = (int)fx, k = (int)fz;
            // The same two triangles the ground is drawn and driven with.
            float a = data[k * _nx + i], b = data[k * _nx + i + 1], c = data[(k + 1) * _nx + i], d = data[(k + 1) * _nx + i + 1];
            fx -= i; fz -= k;
            return fx + fz <= 1.0f ? a + (b - a) * fx + (c - a) * fz : d + (c - d) * (1.0f - fx) + (b - d) * (1.0f - fz);
        }

        private Vector2 At(int n) { return _origin + new Vector2(n % _nx, n / _nx) * Cell; }

        // ---- Shaping --------------------------------------------------------

        /// <summary>The land before the road is cut into it: between the heights of the roads near it, with heaps, and sinking into the flood far out.</summary>
        private void Shape()
        {
            var guide = new List<Vector3>();
            foreach (Strip s in Strips)
            {
                for (int i = 0; i < s.Count; i += 6) if (!s.Clear[i]) guide.Add(s.Points[i]);
            }

            var soft = new FastNoiseLite { Seed = 7, Frequency = 0.011f, FractalOctaves = 3 };
            var heaps = new FastNoiseLite { Seed = 19, Frequency = 0.016f, FractalType = FastNoiseLite.FractalTypeEnum.Ridged, FractalOctaves = 2 };
            System.Threading.Tasks.Parallel.For(0, _height.Length, n =>
            {
                Vector2 p = At(n);
                float sum = 0.0f, weight = 0.0f, near = 1e9f;
                foreach (Vector3 g in guide)
                {
                    float d = p.DistanceSquaredTo(new Vector2(g.X, g.Z)), w = 1.0f / Mathf.Pow(d + 200.0f, 1.9f);
                    sum += g.Y * w;
                    weight += w;
                    near = Mathf.Min(near, d);
                }

                near = Mathf.Sqrt(near);
                float heap = Mathf.SmoothStep(30.0f, 80.0f, near) * Mathf.Max(heaps.GetNoise2D(p.X, p.Y), 0.0f) * 17.0f;
                float land = sum / weight + soft.GetNoise2D(p.X, p.Y) * 3.0f + heap - 3.0f;
                float sea = _low - 5.0f + soft.GetNoise2D(p.X * 0.7f, p.Y * 0.7f + 900.0f) * 9.0f;
                _height[n] = Mathf.Lerp(land, sea, Mathf.SmoothStep(110.0f, 270.0f, near));
            });
        }

        /// <summary>The ground shape on one side of a sample: how far the flat reaches, and the cliff there if any.</summary>
        private (float yard, float cliff, float floor) Beside(Strip s, int i, int side)
        {
            float yard = 0.0f, cliff = -1.0f, floor = 0.0f;
            if (s.Road != _path) return (yard, cliff, floor);
            foreach (GroundShape g in _path.Grounds)
            {
                if (i < g.From || i > g.To || (g.Side != 0 && g.Side != side)) continue;
                if (g.Cliff) (cliff, floor) = (g.Wide, g.Floor);
                // A yard grows out over its first 40 m, and back in over its last.
                else yard = Mathf.Max(yard, g.Wide * Mathf.Min(1.0f, Mathf.Min(i - g.From + 1, g.To - i + 1) / 20.0f));
            }

            return (yard, cliff, floor);
        }

        /// <summary>Fits the land to the roads: filled up under them, then cut down beside them, and last of all made firm right at their edges.</summary>
        private void Carve()
        {
            Array.Fill(_far, 400.0f);
            var near = new List<(float[] best, int[] at)>();
            foreach (Strip s in Strips)
            {
                var best = new float[_height.Length];
                var at = new int[_height.Length];
                Array.Fill(best, float.MaxValue);
                for (int i = 0; i < s.Count; i++)
                {
                    var p = new Vector2(s.Points[i].X, s.Points[i].Z);
                    float reach = s.Half[i] + 45.0f + Mathf.Max(Beside(s, i, -1).yard, Beside(s, i, 1).yard);
                    if (s.Clear[i]) continue;
                    Around(p, reach, n =>
                    {
                        float d = At(n).DistanceTo(p) - s.Half[i];
                        if (d < best[n]) { best[n] = d; at[n] = i; }
                    });
                    float half = s.Half[i];
                    if (i % 3 == 0) Around(p, 140.0f, n => _far[n] = Mathf.Min(_far[n], At(n).DistanceTo(p) - half));
                }

                near.Add((best, at));
            }

            for (int pass = 0; pass < 3; pass++)
            {
                for (int k = 0; k < Strips.Count; k++)
                {
                    Strip s = Strips[k];
                    (float[] best, int[] at) = near[k];
                    for (int n = 0; n < _height.Length; n++)
                    {
                        float e = best[n];
                        if (e == float.MaxValue || (pass == 2 && e > 5.0f)) continue;
                        int i = at[n];
                        Vector3 p = s.Points[i], right = s.Rights[i];
                        Vector2 q = At(n);
                        float across = (q.X - p.X) * right.X + (q.Y - p.Z) * right.Z, half = s.Half[i] + 1.0f;
                        // Banking lowers one edge; right under the road, keep below the lower one.
                        float y = p.Y + (e < 1.0f ? -Mathf.Abs(right.Y) * half : right.Y * Mathf.Clamp(across, -half, half));
                        (float yard, float cliff, float floor) = Beside(s, i, across < 0.0f ? -1 : 1);
                        bool over = cliff >= 0.0f && e > cliff + 2.0f;
                        if (pass == 2) { if (!over) _height[n] = Mathf.Max(_height[n], Floor(y, e)); }
                        else if (over) { if (pass == 1) _height[n] = Mathf.Min(_height[n], floor + 2.5f * Mathf.Sin(q.X * 0.09f) * Mathf.Sin(q.Y * 0.11f)); }
                        else if (pass == 0) _height[n] = Mathf.Max(_height[n], Floor(y, e - yard));
                        else _height[n] = Mathf.Min(_height[n], Roof(y, e - yard));
                    }
                }
            }
        }

        /// <summary>The lowest the ground may be, `e` metres out from the edge of a road at height y, and the highest.</summary>
        private static float Floor(float y, float e) { return y - 1.4f - Mathf.Clamp(e - 9.0f, 0.0f, 20.0f) * 0.20f - Mathf.Max(0.0f, e - 29.0f) * 0.75f; }
        private static float Roof(float y, float e) { return y - 1.2f + Mathf.Clamp(e - 8.0f, 0.0f, 16.0f) * 0.16f + Mathf.Max(0.0f, e - 24.0f) * 0.85f; }

        private void Around(Vector2 p, float reach, Action<int> visit)
        {
            int r = Mathf.CeilToInt(reach / Cell), cx = Mathf.RoundToInt((p.X - _origin.X) / Cell), cz = Mathf.RoundToInt((p.Y - _origin.Y) / Cell);
            for (int z = Math.Max(0, cz - r); z <= Math.Min(_nz - 1, cz + r); z++)
            {
                for (int x = Math.Max(0, cx - r); x <= Math.Min(_nx - 1, cx + r); x++) visit(z * _nx + x);
            }
        }

        private void UnderBridges()
        {
            foreach (Strip s in Strips)
            {
                for (int i = 0; i < s.Count; i++)
                {
                    if (s.Road == null || !s.Road.OnBridge(i)) continue;
                    var p = new Vector2(s.Points[i].X, s.Points[i].Z);
                    float y = s.Points[i].Y - 2.5f, half = s.Half[i];
                    Around(p, half + 14.0f, n => { float d = At(n).DistanceTo(p) - half; if (d < 12.0f) _height[n] = Mathf.Min(_height[n], y + Mathf.Max(0.0f, d - 5.0f) * 0.5f); });
                }
            }
        }

        /// <summary>The hole under each jump: a trench across the road, running out to both sides, with the flood in the bottom if it is deep enough.</summary>
        private void Trenches()
        {
            foreach (TrackLedge l in _path.Ledges)
            {
                Vector3 a = _path.Points[l.Lip], b = _path.Points[l.Land], mid = (a + b) * 0.5f, along = CoastKit.Flat(b - a), across = Vector3.Up.Cross(along);
                float half = new Vector2(b.X - a.X, b.Z - a.Z).Length() * 0.5f - 1.0f, wide = _path.HalfWidth(l.Lip) + 45.0f;
                Around(new Vector2(mid.X, mid.Z), wide + 30.0f, n =>
                {
                    Vector2 p = At(n);
                    var off = new Vector3(p.X - mid.X, 0.0f, p.Y - mid.Z);
                    float w = Mathf.Abs(off.Dot(across)), open = half * Mathf.Clamp((wide + 14.0f - w) / 14.0f, 0.0f, 1.0f);
                    if (Mathf.Abs(off.Dot(along)) >= open || w > wide || !ClearOfOthers(p, l)) return;
                    _height[n] = Mathf.Min(_height[n], b.Y - 17.0f * Mathf.Clamp((wide + 10.0f - w) / 20.0f, 0.0f, 1.0f));
                });
            }
        }

        private bool ClearOfOthers(Vector2 p, TrackLedge l)
        {
            foreach (Strip s in Strips)
            {
                for (int i = 0; i < s.Count; i += 4)
                {
                    if (s.Road == _path && i > l.Lip - 40 && i < l.Land + 40) continue;
                    if (p.DistanceTo(new Vector2(s.Points[i].X, s.Points[i].Z)) < s.Half[i] + 14.0f) return false;
                }
            }

            return true;
        }

        // ---- Triangles ------------------------------------------------------

        /// <summary>The land as triangles, for driving on, out to well past where a car is put back, minus any the test turns down.</summary>
        public List<Vector3> DrivableFaces(Func<Vector3, bool> keep)
        {
            var faces = new List<Vector3>();
            for (int z = 0; z < _nz - 1; z++)
            {
                for (int x = 0; x < _nx - 1; x++)
                {
                    int a = z * _nx + x, b = a + 1, c = a + _nx, d = c + 1;
                    foreach (var (i, j, k) in new[] { (a, b, c), (b, d, c) })
                    {
                        if (Mathf.Min(_far[i], Mathf.Min(_far[j], _far[k])) > LapTimer.SolidPast) continue;
                        Vector3 p = Corner(i), q = Corner(j), r = Corner(k);
                        if (!keep((p + q + r) / 3.0f)) continue;
                        faces.Add(p); faces.Add(q); faces.Add(r);
                    }
                }
            }

            return faces;
        }

        private Vector3 Corner(int n) { Vector2 p = At(n); return new Vector3(p.X, _height[n], p.Y); }

        /// <summary>The land as meshes, in tiles so that off-screen parts cost nothing.</summary>
        public void AddTo(Node3D parent, Material ground)
        {
            const int tile = 36;
            for (int tz = 0; tz < _nz - 1; tz += tile)
            {
                for (int tx = 0; tx < _nx - 1; tx += tile)
                {
                    SurfaceTool st = CoastKit.Begin();
                    for (int z = tz; z < Math.Min(tz + tile, _nz - 1); z++)
                    {
                        for (int x = tx; x < Math.Min(tx + tile, _nx - 1); x++)
                        {
                            int a = z * _nx + x, b = a + 1, c = a + _nx, d = c + 1;
                            foreach (var (i, j, k) in new[] { (a, b, c), (b, d, c) })
                            {
                                if (Mathf.Max(_height[i], Mathf.Max(_height[j], _height[k])) < _low - 1.5f) continue; // deep under water
                                foreach (int n in new[] { i, j, k })
                                {
                                    Vector3 p = Corner(n);
                                    st.SetNormal(Normal(p.X, p.Z));
                                    st.SetColor(Tint(p));
                                    st.AddVertex(p);
                                }
                            }
                        }
                    }

                    CoastKit.Show(parent, $"Land_{tx}_{tz}", st, ground);
                }
            }
        }

        /// <summary>For the ground's shader: red is how far from the road a spot is, 0 to 1 over 40 m; green how near the water, 1 at its edge.</summary>
        public Color Tint(Vector3 p) { return new Color(Mathf.Clamp(FromRoad(p.X, p.Z) / 40.0f, 0.0f, 1.0f), 1.0f - Mathf.Clamp((p.Y - _low) / 6.0f, 0.0f, 1.0f), 0.0f); }
    }
}
