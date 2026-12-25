using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The ground under a Forest track: a height grid shaped from the road itself, so moving
    /// the road moves the hills with it. It is drawn and driven on. It also knows how wide the
    /// clearing round the road is, and so where the fence in front of the trees runs.
    /// </summary>
    public class ForestTerrain
    {
        public const float Cell = 8.0f;
        private const float Margin = 260.0f;
        private const int Reach = 9;            // cells either side of the road that are fitted to it
        private const float LowDeck = 9.0f;     // a deck less than this above the ground gets a clearing too

        private readonly TrackPath _path;
        private readonly TrackPath[] _roads;
        private readonly Vector2 _origin;
        private readonly int _nx, _nz;
        private readonly float[] _height, _far, _clear, _roadY;
        private readonly List<Vector2> _giants = new List<Vector2>();
        private readonly FastNoiseLite _edge = new FastNoiseLite { Seed = 12, Frequency = 0.013f, FractalOctaves = 2 };

        public Vector2 Min => _origin;
        public Vector2 Max => _origin + new Vector2(_nx - 1, _nz - 1) * Cell;

        /// <summary>The mill pond: its middle at the height of the water, and how far it reaches.</summary>
        public Vector3 Pond { get; private set; }
        public const float PondReach = 18.0f;

        public ForestTerrain(TrackPath path, TrackPath[] roads)
        {
            _path = path;
            _roads = roads;
            Vector2 min = new Vector2(1e9f, 1e9f), max = -min;
            foreach (TrackPath road in roads)
            {
                foreach (Vector3 p in road.Points)
                {
                    min = min.Min(new Vector2(p.X, p.Z));
                    max = max.Max(new Vector2(p.X, p.Z));
                }
            }

            foreach (ForestGiant giant in path.Woods.Giants)
            {
                Vector3 at = GiantAt(path, giant);
                _giants.Add(new Vector2(at.X, at.Z));
            }

            _origin = min - new Vector2(Margin, Margin);
            _nx = Mathf.CeilToInt((max.X - min.X + 2.0f * Margin) / Cell) + 1;
            _nz = Mathf.CeilToInt((max.Y - min.Y + 2.0f * Margin) / Cell) + 1;
            _height = new float[_nx * _nz];
            _far = new float[_nx * _nz];
            _clear = new float[_nx * _nz];
            _roadY = new float[_nx * _nz];
            Shape();
            Carve();
            Widen((road, i) => OnDeck(_path, road, i));
            Blunt();
            UnderDeck();
            DigPond();
            CutGully();
            Clear();
        }

        /// <summary>True where the alternate route is a deck on stilts, which the ground takes no notice of.</summary>
        public static bool OnDeck(TrackPath main, TrackPath road, int i) { return road != main && i >= main.Woods.WalkFrom && i <= main.Woods.WalkTo; }

        public float Height(float x, float z) { return Bilinear(_height, x, z); }
        public float Height(Vector3 p) { return Height(p.X, p.Z); }

        /// <summary>Metres from the nearest road's edge, decks left out.</summary>
        public float FromRoad(float x, float z) { return Bilinear(_far, x, z); }

        /// <summary>Metres past the edge of the clearing: below 0 is open ground, above it is forest.</summary>
        public float IntoForest(float x, float z) { return Bilinear(_clear, x, z) - Room(x, z); }

        /// <summary>Height of the nearest road.</summary>
        public float RoadHeight(float x, float z) { return Bilinear(_roadY, x, z); }

        /// <summary>How far the clearing reaches from the edge of the road: further round the lone giants, to leave room to cut past them.</summary>
        private float Room(float x, float z)
        {
            float wide = 0.0f;
            foreach (Vector2 giant in _giants) wide = Mathf.Max(wide, 1.0f - Mathf.SmoothStep(30.0f, 70.0f, giant.DistanceTo(new Vector2(x, z))));
            return 15.0f + 5.0f * _edge.GetNoise2D(x, z) + 14.0f * wide;
        }

        /// <summary>Where a lone giant stands.</summary>
        public static Vector3 GiantAt(TrackPath path, ForestGiant giant) { return path.Points[giant.At] + CoastKit.Flat(path.Rights[giant.At]) * giant.Side * (path.HalfWidth(giant.At) + giant.Out); }

        public Vector3 Normal(float x, float z)
        {
            return new Vector3(Height(x - 4, z) - Height(x + 4, z), 8.0f, Height(x, z - 4) - Height(x, z + 4)).Normalized();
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

        private void Shape()
        {
            var guide = new List<Vector3>();
            foreach (TrackPath road in _roads)
            {
                for (int i = 0; i < road.Count; i += 5)
                {
                    if (!OnDeck(_path, road, i) && !road.Gap[i]) guide.Add(road.Points[i]);
                }
            }

            var soft = new FastNoiseLite { Seed = 3, Frequency = 0.012f, FractalOctaves = 3 };
            System.Threading.Tasks.Parallel.For(0, _height.Length, n =>
            {
                Vector2 p = At(n);
                float sum = 0.0f, weight = 0.0f, near = 1e9f;
                foreach (Vector3 g in guide)
                {
                    float d = p.DistanceSquaredTo(new Vector2(g.X, g.Z));
                    float w = 1.0f / Mathf.Pow(d + 200.0f, 1.9f);
                    sum += g.Y * w;
                    weight += w;
                    near = Mathf.Min(near, d);
                }

                float away = Mathf.Clamp((Mathf.Sqrt(near) - 45.0f) / 200.0f, 0.0f, 1.0f);
                _height[n] = sum / weight + soft.GetNoise2D(p.X, p.Y) * Mathf.Lerp(1.5f, 16.0f, away) + away * (Inside(p) ? 8.0f : 46.0f);
            });
        }

        /// <summary>True inside the loop the main road makes.</summary>
        private bool Inside(Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = (_path.Count - 1) / 8 * 8; i < _path.Count; j = i, i += 8)
            {
                Vector3 a = _path.Points[i], b = _path.Points[j];
                if ((a.Z > p.Y) != (b.Z > p.Y) && p.X < (b.X - a.X) * (p.Y - a.Z) / (b.Z - a.Z) + a.X) inside = !inside;
            }

            return inside;
        }

        /// <summary>Fit the land to the roads: cut and filled, with gentle ground out to where the trees begin.</summary>
        private void Carve()
        {
            Array.Fill(_far, 200.0f);
            Array.Fill(_roadY, -1000.0f);
            foreach (bool raise in new[] { true, false })
            {
                foreach (TrackPath road in _roads)
                {
                    var best = new float[_height.Length];
                    var at = new int[_height.Length];
                    Array.Fill(best, float.MaxValue);
                    for (int i = 0; i < road.Count; i++)
                    {
                        if (OnDeck(_path, road, i)) continue;
                        Around(road.Points[i], n =>
                        {
                            float d = At(n).DistanceTo(new Vector2(road.Points[i].X, road.Points[i].Z)) - road.HalfWidth(i);
                            if (d < best[n]) { best[n] = d; at[n] = i; }
                        });
                    }

                    for (int n = 0; n < _height.Length; n++)
                    {
                        if (best[n] == float.MaxValue) continue;
                        int i = at[n];
                        Vector3 p = road.Points[i];
                        if (best[n] < _far[n]) { _far[n] = best[n]; _roadY[n] = p.Y; }
                        Vector2 q = At(n);
                        float across = (q.X - p.X) * road.Rights[i].X + (q.Y - p.Z) * road.Rights[i].Z, half = road.HalfWidth(i) + 1.0f;
                        // Banking lowers one edge; right under the road, keep below the lower one.
                        p.Y += best[n] < 1.0f ? -Mathf.Abs(road.Rights[i].Y) * half : road.Rights[i].Y * Mathf.Clamp(across, -half, half);
                        _height[n] = raise ? Mathf.Max(_height[n], Floor(p.Y, best[n])) : Mathf.Min(_height[n], Roof(p.Y, best[n]));
                    }
                }
            }
        }

        /// <summary>The lowest the ground may be, `e` metres out from the edge of a road at height y, and the highest.</summary>
        private static float Floor(float y, float e) { return y - 1.4f - Mathf.Clamp(e - 9.0f, 0.0f, 20.0f) * 0.20f - Mathf.Max(0.0f, e - 29.0f) * 0.75f; }
        private static float Roof(float y, float e) { return y - 1.2f + Mathf.Clamp(e - 10.0f, 0.0f, 19.0f) * 0.20f + Mathf.Max(0.0f, e - 29.0f) * 0.85f; }

        private void Around(Vector3 p, Action<int> visit)
        {
            int cx = Mathf.RoundToInt((p.X - _origin.X) / Cell), cz = Mathf.RoundToInt((p.Z - _origin.Y) / Cell);
            for (int z = Math.Max(0, cz - Reach); z <= Math.Min(_nz - 1, cz + Reach); z++)
            {
                for (int x = Math.Max(0, cx - Reach); x <= Math.Min(_nx - 1, cx + Reach); x++) visit(z * _nx + x);
            }
        }

        /// <summary>Take the tip off any single point left standing far above the ground round it.</summary>
        private void Blunt()
        {
            for (int z = 1; z < _nz - 1; z++)
            {
                for (int x = 1; x < _nx - 1; x++)
                {
                    float top = float.MinValue;
                    foreach (int by in new[] { -1, 1, -_nx, _nx }) top = Mathf.Max(top, _height[z * _nx + x + by]);
                    _height[z * _nx + x] = Mathf.Min(_height[z * _nx + x], top + 3.0f);
                }
            }
        }

        /// <summary>Keeps the ground clear of the underside of the deck.</summary>
        private void UnderDeck()
        {
            if (_path.Branch == null) return;
            for (int i = _path.Woods.WalkFrom; i <= _path.Woods.WalkTo; i++)
            {
                Vector3 p = _path.Branch.Points[i];
                float half = _path.Branch.HalfWidth(i);
                Around(p, n =>
                {
                    float d = At(n).DistanceTo(new Vector2(p.X, p.Z)) - half;
                    if (d < 24.0f) _height[n] = Mathf.Min(_height[n], p.Y - 2.0f + Mathf.Max(0.0f, d - 9.0f) * 0.4f);
                });
            }
        }

        /// <summary>The mill pond, inside the last bend.</summary>
        private void DigPond()
        {
            ForestMarks w = _path.Woods;
            Vector3 a = _path.Points[w.Pond + 10], b = _path.Points[w.PondEnd - 10], ra = CoastKit.Flat(_path.Rights[w.Pond + 10]), rb = CoastKit.Flat(_path.Rights[w.PondEnd - 10]);
            // The middle of the bend: where the lines across the road at both its ends meet.
            float along = ((b.X - a.X) * rb.Z - (b.Z - a.Z) * rb.X) / (ra.X * rb.Z - ra.Z * rb.X);
            Vector3 middle = a + ra * along;
            Pond = new Vector3(middle.X, _path.Points[(w.Pond + w.PondEnd) / 2].Y - 2.6f, middle.Z);
            for (int n = 0; n < _height.Length; n++)
            {
                float d = At(n).DistanceTo(new Vector2(Pond.X, Pond.Z));
                if (d < PondReach + 10.0f) _height[n] = Mathf.Min(_height[n], Pond.Y - 1.0f + Mathf.Max(0.0f, d - PondReach + 6.0f) * 0.2f);
            }
        }

        /// <summary>The gully under the jump: a deep cut across the ridge, narrowing away from the road.</summary>
        private void CutGully()
        {
            ForestMarks s = _path.Woods;
            if (s.Land <= s.Lip) return;
            Vector3 a = _path.Points[s.Lip], b = _path.Points[s.Land], mid = (a + b) * 0.5f;
            Vector3 along = CoastKit.Flat(b - a), across = Vector3.Up.Cross(along);
            float half = new Vector2(b.X - a.X, b.Z - a.Z).Length() * 0.5f - 1.0f;
            for (int n = 0; n < _height.Length; n++)
            {
                Vector2 p = At(n);
                var off = new Vector3(p.X - mid.X, 0.0f, p.Y - mid.Z);
                float w = off.Dot(across), u = off.Dot(along) - Mathf.Sin(w * 0.045f) * Mathf.Min(Mathf.Abs(w) * 0.12f, 9.0f);
                float open = half * Mathf.Clamp(1.25f - Mathf.Abs(w) / 110.0f, 0.0f, 1.0f);
                if (Mathf.Abs(u) < open && ClearOfOthers(p, s)) _height[n] = Mathf.Min(_height[n], b.Y - 30.0f * Mathf.Clamp(1.4f - Mathf.Abs(w) / 80.0f, 0.0f, 1.0f));
            }
        }

        private bool ClearOfOthers(Vector2 p, ForestMarks s)
        {
            for (int i = 0; i < _path.Count; i += 4)
            {
                if (i > s.Lip - 40 && i < s.Land + 40) continue;
                if (p.DistanceTo(new Vector2(_path.Points[i].X, _path.Points[i].Z)) < _path.HalfWidth(i) + 34.0f) return false;
            }

            return true;
        }

        /// <summary>The clearing: along the roads, and along a deck while it is still close to the ground.</summary>
        private void Clear()
        {
            Array.Copy(_far, _clear, _far.Length);
            for (int n = 0; n < _clear.Length; n++) _clear[n] = Mathf.Min(_clear[n], At(n).DistanceTo(new Vector2(Pond.X, Pond.Z)) - PondReach);
            if (_path.Branch == null) return;
            TrackPath walk = _path.Branch;
            for (int i = _path.Woods.WalkFrom; i <= _path.Woods.WalkTo; i++)
            {
                Vector3 p = walk.Points[i];
                if (p.Y - Height(p) > LowDeck) continue;
                Around(p, n => _clear[n] = Mathf.Min(_clear[n], At(n).DistanceTo(new Vector2(p.X, p.Z)) - walk.HalfWidth(i)));
            }
        }

        // ---- The line of the fence -------------------------------------------

        /// <summary>
        /// The edge of the clearing all round, as smooth lines with the open ground on their left.
        /// Patches of forest too small to be worth a fence are left out, and nothing grows there.
        /// </summary>
        public (List<List<Vector2>> Fences, List<List<Vector2>> Small) Edges()
        {
            // Marching squares: a short piece of line through every cell the edge crosses...
            var next = new Dictionary<(int, int), ((int, int) to, Vector2 at)>();
            float Value(int x, int z) { Vector2 p = At(z * _nx + x); return IntoForest(p.X, p.Y) + 0.0001f; }
            for (int z = 0; z < _nz - 1; z++)
            {
                for (int x = 0; x < _nx - 1; x++)
                {
                    // Corners in order round the cell; edge k runs from corner k to corner k + 1.
                    var corner = new[] { (x, z), (x + 1, z), (x + 1, z + 1), (x, z + 1) };
                    var v = new float[4];
                    for (int k = 0; k < 4; k++) v[k] = Value(corner[k].Item1, corner[k].Item2);
                    (int, int) Key(int k) => (corner[k].Item1 + corner[(k + 1) % 4].Item1, corner[k].Item2 + corner[(k + 1) % 4].Item2);
                    Vector2 Cross(int k)
                    {
                        Vector2 a = At(corner[k].Item2 * _nx + corner[k].Item1), b = At(corner[(k + 1) % 4].Item2 * _nx + corner[(k + 1) % 4].Item1);
                        return a.Lerp(b, v[k] / (v[k] - v[(k + 1) % 4]));
                    }

                    for (int k = 0; k < 4; k++)
                    {
                        if (!(v[k] < 0.0f && v[(k + 1) % 4] >= 0.0f)) continue; // here the line comes in; it leaves at the next way back
                        int o = (k + 1) % 4;
                        while (!(v[o] >= 0.0f && v[(o + 1) % 4] < 0.0f)) o = (o + 1) % 4;
                        next[Key(k)] = (Key(o), Cross(k));
                    }
                }
            }

            // ...joined end to end into loops.
            var fences = new List<List<Vector2>>();
            var small = new List<List<Vector2>>();
            while (next.Count > 0)
            {
                var loop = new List<Vector2>();
                var e = next.Keys.GetEnumerator();
                e.MoveNext();
                (int, int) at = e.Current;
                while (next.Remove(at, out var step)) { loop.Add(step.at); at = step.to; }
                float length = 0.0f;
                for (int i = 0; i < loop.Count; i++) length += loop[i].DistanceTo(loop[(i + 1) % loop.Count]);
                if (length < 90.0f) small.Add(loop);
                else fences.Add(Smooth(loop, 3.0f));
            }

            return (fences, small);
        }

        /// <summary>True inside one of the patches of forest too small for a fence.</summary>
        public static bool InPatch(List<List<Vector2>> small, float x, float z)
        {
            var p = new Vector2(x, z);
            foreach (List<Vector2> patch in small)
            {
                if (p.DistanceTo(patch[0]) < 90.0f && Geometry2D.IsPointInPolygon(p, patch.ToArray())) return true;
            }

            return false;
        }

        /// <summary>Rounds a loop off and lays its points `step` metres apart, so there are no corners for a car to catch on.</summary>
        private static List<Vector2> Smooth(List<Vector2> loop, float step)
        {
            for (int pass = 0; pass < 6; pass++)
            {
                var soft = new List<Vector2>();
                for (int i = 0; i < loop.Count; i++) soft.Add(loop[(i + loop.Count - 1) % loop.Count] * 0.25f + loop[i] * 0.5f + loop[(i + 1) % loop.Count] * 0.25f);
                loop = soft;
            }

            var even = new List<Vector2>();
            float left = 0.0f;
            for (int i = 0; i < loop.Count; i++)
            {
                Vector2 a = loop[i], b = loop[(i + 1) % loop.Count];
                float length = a.DistanceTo(b);
                while (left < length) { even.Add(a.Lerp(b, left / length)); left += step; }
                left -= length;
            }

            return even;
        }

        // ---- Solid out past the put-back line --------------------------------

        private float[] _wide;

        /// <summary>
        /// How far each point of the land is past the edge of the nearest road, out to well past where a car is put
        /// back (LapTimer.SolidPast). Only for which ground is solid: the land's shape doesn't use it.
        /// </summary>
        private void Widen(Func<TrackPath, int, bool> skip)
        {
            _wide = new float[_nx * _nz];
            Array.Fill(_wide, float.MaxValue);
            int reach = Mathf.CeilToInt((LapTimer.SolidPast + 30.0f) / Cell);
            foreach (TrackPath road in _roads)
            {
                for (int i = 0; i < road.Count; i += 2)
                {
                    if (skip(road, i)) continue;
                    Vector3 p = road.Points[i];
                    float half = road.HalfWidth(i);
                    int cx = Mathf.RoundToInt((p.X - _origin.X) / Cell), cz = Mathf.RoundToInt((p.Z - _origin.Y) / Cell);
                    for (int z = Math.Max(0, cz - reach); z <= Math.Min(_nz - 1, cz + reach); z++)
                    {
                        for (int x = Math.Max(0, cx - reach); x <= Math.Min(_nx - 1, cx + reach); x++)
                        {
                            int n = z * _nx + x;
                            float d = At(n).DistanceTo(new Vector2(p.X, p.Z)) - half;
                            if (d < _wide[n]) _wide[n] = d;
                        }
                    }
                }
            }
        }

        private bool WithinSolid(int a, int b, int c) => _wide != null && Mathf.Min(_wide[a], Mathf.Min(_wide[b], _wide[c])) <= LapTimer.SolidPast;

        // ---- Triangles ------------------------------------------------------

        /// <summary>The land as triangles, for driving on, out to `within` metres from a road, minus any the test turns down.</summary>
        public List<Vector3> DrivableFaces(float within, Func<Vector3, bool> keep)
        {
            var faces = new List<Vector3>();
            for (int z = 0; z < _nz - 1; z++)
            {
                for (int x = 0; x < _nx - 1; x++)
                {
                    int a = z * _nx + x, b = a + 1, c = a + _nx, d = c + 1;
                    foreach (var (i, j, k) in new[] { (a, b, c), (b, d, c) })
                    {
                        if (Mathf.Min(_clear[i], Mathf.Min(_clear[j], _clear[k])) > within && !WithinSolid(i, j, k)) continue;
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
            const int tile = 28;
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
                            foreach (int n in new[] { a, b, c, b, d, c })
                            {
                                Vector3 p = Corner(n);
                                st.SetNormal(Normal(p.X, p.Z));
                                st.SetColor(Tint(p.X, p.Z));
                                st.AddVertex(p);
                            }
                        }
                    }

                    CoastKit.Show(parent, $"Land_{tx}_{tz}", st, ground);
                }
            }
        }

        /// <summary>For the ground's shader: red is how far into the trees a spot is, 0 at the road and 1 in the forest.</summary>
        public Color Tint(float x, float z) { return new Color(Mathf.Clamp(FromRoad(x, z) / 30.0f, 0.0f, 1.0f), 0.0f, 0.0f); }
    }
}
