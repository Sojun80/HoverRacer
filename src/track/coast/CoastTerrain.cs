using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The island under a Coast track: a height grid shaped from the road
    /// itself (so moving the road moves the land with it), cut and filled along
    /// both routes, and the sea round it. Only something to look at: the craft
    /// never touches it.
    /// </summary>
    public class CoastTerrain
    {
        public const float Cell = 8.0f;
        public const float Ceiling = 10.0f; // clear height inside tunnels

        private enum Bed { Ground, Quay, Cliff, Bridge, Tunnel, Glass, Building }

        private readonly TrackPath _path;
        private readonly TrackPath[] _roads;
        private readonly Vector2 _origin;
        private readonly int _nx, _nz;
        private readonly float[] _height;
        private readonly float[] _inland; // metres inland from the water's edge; negative at sea
        private readonly float[] _beach;  // 1 = sand
        private readonly float _sea;
        private readonly List<Vector2> _coast = new List<Vector2>();
        private readonly List<(Vector2 at, float radius)> _keys = new List<(Vector2, float)>();

        public float Sea => _sea;

        /// <summary>The small sandy islands out in the water: centre and radius.</summary>
        public IReadOnlyList<(Vector2 at, float radius)> Keys => _keys;
        public Vector2 Min => _origin;
        public Vector2 Max => _origin + new Vector2(_nx - 1, _nz - 1) * Cell;

        public CoastTerrain(TrackPath path, TrackPath[] roads)
        {
            _path = path;
            _roads = roads;
            _sea = path.WaterLevel;
            Vector2 min = new Vector2(1e9f, 1e9f), max = -min;
            foreach (TrackPath road in roads)
            {
                foreach (Vector3 p in road.Points)
                {
                    min = min.Min(new Vector2(p.X, p.Z));
                    max = max.Max(new Vector2(p.X, p.Z));
                }
            }

            const float margin = 330.0f;
            _origin = min - new Vector2(margin, margin);
            _nx = Mathf.CeilToInt((max.X - min.X + 2.0f * margin) / Cell) + 1;
            _nz = Mathf.CeilToInt((max.Y - min.Y + 2.0f * margin) / Cell) + 1;
            _height = new float[_nx * _nz];
            _inland = new float[_nx * _nz];
            _beach = new float[_nx * _nz];
            TraceCoast();
            PlaceKeys();
            Shape();
            Carve();
        }

        /// <summary>Ground (or sea bed) height at a point.</summary>
        public float Height(float x, float z) { return Bilinear(_height, x, z); }

        /// <summary>Metres inland from the water's edge; negative out at sea.</summary>
        public float Inland(float x, float z) { return Bilinear(_inland, x, z); }

        /// <summary>Highest and lowest ground under a square footprint.</summary>
        public (float low, float high) Range(Vector2 c, float reach)
        {
            float low = float.MaxValue, high = float.MinValue;
            for (int ix = -1; ix <= 1; ix++)
            {
                for (int iz = -1; iz <= 1; iz++)
                {
                    float h = Height(c.X + ix * reach, c.Y + iz * reach);
                    low = Mathf.Min(low, h);
                    high = Mathf.Max(high, h);
                }
            }

            return (low, high);
        }

        private float Bilinear(float[] data, float x, float z)
        {
            float fx = Mathf.Clamp((x - _origin.X) / Cell, 0.0f, _nx - 1.001f), fz = Mathf.Clamp((z - _origin.Y) / Cell, 0.0f, _nz - 1.001f);
            int i = (int)fx, k = (int)fz;
            float a = Mathf.Lerp(data[k * _nx + i], data[k * _nx + i + 1], fx - i);
            float b = Mathf.Lerp(data[(k + 1) * _nx + i], data[(k + 1) * _nx + i + 1], fx - i);
            return Mathf.Lerp(a, b, fz - k);
        }

        private Vector2 At(int i) { return _origin + new Vector2(i % _nx, i / _nx) * Cell; }

        // ---- The coastline -----------------------------------------------

        /// <summary>A crescent of land: out along the left of the road, then back along the right of it round the lagoon.</summary>
        private void TraceCoast()
        {
            CoastPlace quay = Find(_path, CoastKind.Quay), hotel = Find(_path, CoastKind.GrandHotel), lookout = Find(_path, CoastKind.Lookout);
            CoastPlace village = Find(_path, CoastKind.Village), tunnel = Find(_path, CoastKind.Tunnel), beach = Find(_path, CoastKind.Beach);
            CoastPlace bridge = Find(_path, CoastKind.Bridge), light = Find(_path, CoastKind.Lighthouse);
            void Out(TrackPath road, int i, float offset)
            {
                i = road.Wrap(i);
                Vector3 p = road.Points[i] + CoastKit.Flat(road.Rights[i]) * offset;
                _coast.Add(new Vector2(p.X, p.Z));
            }

            void Run(TrackPath road, int from, int to, int step, float offset)
            {
                for (int i = from; i <= to; i += step) Out(road, i, offset);
            }

            Out(_path, light.From - 34, -36.0f);
            Run(_path, light.From - 5, light.To + 5, 10, -40.0f);
            Run(_path, quay.From + 6, quay.To, 12, -23.0f);
            Out(_path, village.From - 6, -34.0f);
            Out(_path, village.From + 10, -56.0f);
            Run(_path, hotel.From - 110, hotel.From - 30, 20, -70.0f); // round the top of the town
            Run(_path, hotel.From, hotel.To + 20, 20, -80.0f);
            Out(_path, lookout.From - 18, -44.0f);
            Run(_path, lookout.From, lookout.To, 10, -23.0f);
            Out(_path, lookout.To + 14, -48.0f);
            Run(_path, tunnel.From, tunnel.To, 16, -100.0f);
            Out(_path, beach.From - 10, -84.0f);
            Run(_path, beach.From + 12, beach.To, 14, -58.0f);
            Out(_path, beach.To + 25, -46.0f);
            Out(_path, bridge.From, -26.0f);
            Out(_path, bridge.From + 9, 0.0f);
            Out(_path, bridge.From, 25.0f);

            if (_path.Branch != null)
            {
                TrackPath lagoon = _path.Branch;
                CoastPlace aquarium = Find(lagoon, CoastKind.Aquarium);
                Out(lagoon, aquarium.To, -30.0f);
                Out(lagoon, aquarium.To + 12, -20.0f);
                Out(lagoon, aquarium.To + 12, 26.0f);
                Out(lagoon, aquarium.From + 6, 60.0f);
            }

            for (int i = beach.To; i >= beach.From; i -= 20)
            {
                Out(_path, i, 150.0f); // behind the hotels
            }

            Out(_path, tunnel.From + 20, 170.0f);
            Out(_path, quay.To - 10, 250.0f);
            Out(_path, quay.To - 60, 170.0f);
            Out(_path, quay.To - 120, 150.0f);
            Out(_path, 20, 130.0f);
            if (_path.Branch != null)
            {
                TrackPath lagoon = _path.Branch;
                int up = lagoon.Places[lagoon.Places.Count - 1].From; // where the glass ends, coming back
                Out(lagoon, up + 6, 44.0f);
                Out(lagoon, up - 4, 14.0f);
                Out(lagoon, up - 4, -14.0f);
            }

            Out(_path, bridge.To + 2, 18.0f);
            Out(_path, bridge.To - 4, 0.0f);
            Out(_path, bridge.To + 4, -28.0f);
        }

        private void PlaceKeys()
        {
            CoastPlace bridge = Find(_path, CoastKind.Bridge), quay = Find(_path, CoastKind.Quay), beach = Find(_path, CoastKind.Beach);
            void Key(int i, float offset, float radius)
            {
                i = _path.Wrap(i);
                Vector3 p = _path.Points[i] + CoastKit.Flat(_path.Rights[i]) * offset;
                _keys.Add((new Vector2(p.X, p.Z), radius));
            }

            int length = bridge.To - bridge.From;
            Key(bridge.From + length * 25 / 100, -120.0f, 34.0f);
            Key(bridge.From + length * 42 / 100, 62.0f, 30.0f);
            Key(bridge.From + length * 56 / 100, -95.0f, 42.0f);
            Key(bridge.From + length * 76 / 100, -110.0f, 30.0f);
            Key(beach.From + 60, -230.0f, 44.0f);
            Key(quay.To - 60, -190.0f, 36.0f);
        }

        private void Shape()
        {
            // Land heights follow the road's own: a weighted average of the road round about.
            var guide = new List<(Vector2 at, float h)>();
            for (int i = 0; i < _path.Count; i += 5)
            {
                Bed bed = Kind(_path, i);
                if (bed != Bed.Bridge)
                {
                    float h = _path.Points[i].Y - _sea + (bed == Bed.Tunnel ? Ceiling + 14.0f : 0.0f);
                    guide.Add((new Vector2(_path.Points[i].X, _path.Points[i].Z), h));
                }
            }

            CoastPlace beach = Find(_path, CoastKind.Beach);
            var noise = new FastNoiseLite { Seed = 11, Frequency = 0.012f, FractalOctaves = 3 };
            for (int n = 0; n < _height.Length; n++)
            {
                Vector2 p = At(n);
                float rough = noise.GetNoise2D(p.X, p.Y);
                float inland = Signed(p) + rough * 9.0f;
                float key = -1e9f;
                foreach (var k in _keys)
                {
                    key = Mathf.Max(key, k.radius - p.DistanceTo(k.at) + rough * 14.0f);
                }

                float sum = 0.0f, weight = 0.0f, near = 1e9f;
                foreach (var g in guide)
                {
                    float d = p.DistanceSquaredTo(g.at);
                    float w = 1.0f / Mathf.Pow(d + 700.0f, 1.6f);
                    sum += g.h * w;
                    weight += w;
                    near = Mathf.Min(near, d);
                }

                float land = sum / weight;
                // Sand where the beach is and on the small islands, rock and grass elsewhere.
                float sand = 0.0f;
                for (int i = beach.From - 10; i <= beach.To + 45; i += 8)
                {
                    Vector3 q = _path.Point(i);
                    sand = Mathf.Max(sand, 1.0f - Mathf.Clamp((p.DistanceTo(new Vector2(q.X, q.Z)) - 105.0f) / 40.0f, 0.0f, 1.0f));
                }

                float h;
                if (inland >= 0.0f)
                {
                    float run = Mathf.Lerp(34.0f, 46.0f, sand); // how far in before the land is at full height
                    float f = Mathf.Clamp(inland / run, 0.0f, 1.0f);
                    h = land * (sand > 0.5f ? f : Mathf.Sqrt(f)) + rough * 5.0f * f * (1.0f - sand);
                    h = Mathf.Max(h, Mathf.Min(inland * 0.12f, 1.5f));
                }
                else
                {
                    h = Mathf.Max(inland * Mathf.Lerp(0.55f, 0.16f, sand), -23.0f + rough * 3.0f);
                }

                if (key > inland)
                {
                    sand = 1.0f;
                    h = Mathf.Max(h, key > 0.0f ? Mathf.Min(key * 0.16f, 3.2f) : Mathf.Max(key * 0.22f, -23.0f));
                    inland = key;
                }

                _height[n] = _sea + h;
                _inland[n] = inland;
                _beach[n] = sand;
            }
        }

        // ---- Fitting the land to the road --------------------------------

        private static CoastPlace Find(TrackPath road, CoastKind kind)
        {
            foreach (CoastPlace p in road.Places)
            {
                if (p.Kind == kind) return p;
            }

            throw new InvalidOperationException($"{road.Name} has no {kind}.");
        }

        private Bed Kind(TrackPath road, int i)
        {
            foreach (CoastPlace p in road.Places)
            {
                bool inside = (i >= p.From && i <= p.To) || (!road.Open && i - road.Count >= p.From && i - road.Count <= p.To);
                if (!inside) continue;
                if (p.Kind == CoastKind.Bridge) return Bed.Bridge;
                if (p.Kind == CoastKind.Tunnel) return Bed.Tunnel;
                if (p.Kind == CoastKind.GlassTunnel) return Bed.Glass;
                if (p.Kind == CoastKind.Aquarium) return Bed.Building;
                if (p.Kind == CoastKind.Quay) return Bed.Quay;
                if (p.Kind == CoastKind.Lookout) return Bed.Cliff;
            }

            return Bed.Ground;
        }

        /// <summary>True where the road runs over plain ground (not a quay, cliff, bridge, tunnel or building).</summary>
        public bool PlainGround(TrackPath road, int i)
        {
            return Kind(road, i) == Bed.Ground;
        }

        /// <summary>
        /// The land above the water as triangles, for driving on off the road: the same
        /// surface that is drawn, minus anything the keep(x, z, y) test turns down.
        /// </summary>
        public List<Vector3> DrivableFaces(Func<Vector3, bool> keep)
        {
            var faces = new List<Vector3>();
            for (int z = 0; z < _nz - 1; z++)
            {
                for (int x = 0; x < _nx - 1; x++)
                {
                    int a = z * _nx + x, b = a + 1, c = a + _nx, d = c + 1;
                    foreach (var tri in new[] { (a, b, c), (b, d, c) })
                    {
                        if (InTunnel(tri.Item1, tri.Item2, tri.Item3)) continue;
                        float low = Mathf.Min(_height[tri.Item1], Mathf.Min(_height[tri.Item2], _height[tri.Item3]));
                        if (low < _sea + 0.2f) continue; // the water's edge and the sea: you splash in
                        Vector3 p0 = new Vector3(At(tri.Item1).X, _height[tri.Item1], At(tri.Item1).Y);
                        Vector3 p1 = new Vector3(At(tri.Item2).X, _height[tri.Item2], At(tri.Item2).Y);
                        Vector3 p2 = new Vector3(At(tri.Item3).X, _height[tri.Item3], At(tri.Item3).Y);
                        if (!keep((p0 + p1 + p2) / 3.0f)) continue;
                        faces.Add(p0);
                        faces.Add(p1);
                        faces.Add(p2);
                    }
                }
            }

            return faces;
        }

        public bool OnGround(TrackPath road, int i)
        {
            Bed bed = Kind(road, i);
            return bed == Bed.Ground || bed == Bed.Quay || bed == Bed.Cliff;
        }

        private void Carve()
        {
            // Nearest piece of each road for every grid point within reach: how
            // far out from its edge, which side, and how high the road is.
            const int reach = 9;
            foreach (bool raise in new[] { true, false })
            {
                foreach (TrackPath road in _roads)
                {
                    var best = new float[_height.Length];
                    var at = new int[_height.Length];
                    Array.Fill(best, float.MaxValue);
                    for (int i = 0; i < road.Count; i += 2)
                    {
                        Vector3 p = road.Points[i];
                        int cx = Mathf.RoundToInt((p.X - _origin.X) / Cell), cz = Mathf.RoundToInt((p.Z - _origin.Y) / Cell);
                        for (int z = Math.Max(0, cz - reach); z <= Math.Min(_nz - 1, cz + reach); z++)
                        {
                            for (int x = Math.Max(0, cx - reach); x <= Math.Min(_nx - 1, cx + reach); x++)
                            {
                                int n = z * _nx + x;
                                float d = At(n).DistanceTo(new Vector2(p.X, p.Z)) - road.HalfWidth(i);
                                if (d < best[n])
                                {
                                    best[n] = d;
                                    at[n] = i;
                                }
                            }
                        }
                    }

                    for (int n = 0; n < _height.Length; n++)
                    {
                        if (best[n] == float.MaxValue) continue;
                        int i = at[n];
                        Vector3 p = road.Points[i];
                        Vector2 q = At(n);
                        // Banking puts one edge of the road below its centre line: go by the edge on this side.
                        float lateral = (new Vector3(q.X, 0, q.Y) - new Vector3(p.X, 0, p.Z)).Dot(CoastKit.Flat(road.Rights[i])), half = road.HalfWidth(i) + 1.0f;
                        bool left = lateral < 0.0f;
                        p.Y += road.Rights[i].Y * Mathf.Clamp(lateral, -half, half);
                        // Beside a run-off strip on plain ground the land comes up to the strip's outer edge.
                        TrackApron strip = road.Aprons.Find(a => a.Side == (left ? -1 : 1) && i >= a.From && i < a.To);
                        float past = Kind(road, i) == Bed.Ground ? Mathf.Max(best[n] - strip.Width, 0.0f) : best[n];
                        _height[n] = raise ? Mathf.Max(_height[n], Floor(Kind(road, i), p.Y, past, left)) : Mathf.Min(_height[n], Roof(Kind(road, i), p.Y, best[n], left));
                    }
                }
            }
        }

        /// <summary>The lowest the ground may be, `e` metres out from the edge of a road at height y.</summary>
        private float Floor(Bed bed, float y, float e, bool left)
        {
            switch (bed)
            {
                case Bed.Tunnel: return y + Ceiling + 5.0f - Mathf.Max(0.0f, e - 12.0f) * 0.9f;
                case Bed.Glass: return y - 3.5f - Mathf.Max(0.0f, e - 8.0f) * 0.5f;
                case Bed.Bridge: return float.MinValue;
                case Bed.Quay when left: return float.MinValue;
                case Bed.Cliff when left: return y - 14.0f - Mathf.Max(0.0f, e - 6.0f) * 2.5f;
                default: return y - 1.4f - Mathf.Max(0.0f, e - 8.0f) * 0.9f;
            }
        }

        /// <summary>The highest the ground may be there.</summary>
        private float Roof(Bed bed, float y, float e, bool left)
        {
            switch (bed)
            {
                case Bed.Tunnel: return float.MaxValue;
                case Bed.Glass: return y - 1.6f + Mathf.Max(0.0f, e - 10.0f) * 0.7f;
                case Bed.Bridge: return y - 7.0f + Mathf.Max(0.0f, e - 10.0f);
                case Bed.Building: return y - 1.2f + Mathf.Max(0.0f, e - 8.0f) * 3.0f;
                case Bed.Quay when left: return e < 6.0f ? _sea - 4.0f : _sea - 2.0f;
                case Bed.Cliff when left: return y - 11.0f - e * 1.2f;
                default: return y - 1.2f + Mathf.Max(0.0f, e - 12.0f) * 1.1f;
            }
        }

        private float Signed(Vector2 p)
        {
            float best = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = _coast.Count - 1; i < _coast.Count; j = i++)
            {
                Vector2 a = _coast[i], b = _coast[j], e = b - a, w = p - a;
                Vector2 d = w - e * Mathf.Clamp(w.Dot(e) / Mathf.Max(e.LengthSquared(), 1e-4f), 0.0f, 1.0f);
                best = Mathf.Min(best, d.LengthSquared());
                if ((a.Y > p.Y) != (b.Y > p.Y) && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X)
                {
                    inside = !inside;
                }
            }

            return Mathf.Sqrt(best) * (inside ? 1.0f : -1.0f);
        }

        // ---- Meshes ------------------------------------------------------

        /// <summary>The land, and the sea bed where the glass tunnel lets you see it, in tiles so that off-screen parts cost nothing.</summary>
        public void AddTo(Node3D parent, Material land, Material water)
        {
            var normals = new Vector3[_height.Length];
            for (int n = 0; n < _height.Length; n++)
            {
                int x = n % _nx, z = n / _nx;
                float l = _height[z * _nx + Math.Max(x - 1, 0)], r = _height[z * _nx + Math.Min(x + 1, _nx - 1)];
                float u = _height[Math.Max(z - 1, 0) * _nx + x], d = _height[Math.Min(z + 1, _nz - 1) * _nx + x];
                normals[n] = new Vector3(l - r, 2.0f * Cell, u - d).Normalized();
            }

            bool[] seen = SeenFromBelow();
            const int tile = 28;
            for (int tz = 0; tz < _nz - 1; tz += tile)
            {
                for (int tx = 0; tx < _nx - 1; tx += tile)
                {
                    SurfaceTool st = CoastKit.Begin();
                    int count = 0;
                    for (int z = tz; z < Math.Min(tz + tile, _nz - 1); z++)
                    {
                        for (int x = tx; x < Math.Min(tx + tile, _nx - 1); x++)
                        {
                            int a = z * _nx + x, b = a + 1, c = a + _nx, d = c + 1;
                            float top = Mathf.Max(Mathf.Max(_height[a], _height[b]), Mathf.Max(_height[c], _height[d]));
                            if (top < _sea - 1.0f && !seen[a])
                            {
                                continue; // deep water: nothing to see
                            }

                            foreach (var tri in new[] { (a, b, c), (b, d, c) })
                            {
                                if (InTunnel(tri.Item1, tri.Item2, tri.Item3)) continue;
                                foreach (int n in new[] { tri.Item1, tri.Item2, tri.Item3 })
                                {
                                    st.SetNormal(normals[n]);
                                    st.SetColor(new Color(_beach[n], Mathf.Clamp(_inland[n] / 60.0f, 0.0f, 1.0f), 0.0f));
                                    st.AddVertex(new Vector3(At(n).X, _height[n], At(n).Y));
                                }

                                count++;
                            }
                        }
                    }

                    if (count > 0)
                    {
                        parent.AddChild(new MeshInstance3D { Name = $"Land_{tx}_{tz}", Mesh = st.Commit(), MaterialOverride = land, CastShadow = CoastKit.Off });
                    }
                }
            }

            AddSea(parent, water);
        }

        private bool[] SeenFromBelow()
        {
            var seen = new bool[_height.Length];
            if (_path.Branch == null) return seen;
            const int reach = 19;
            for (int i = 0; i < _path.Branch.Count; i += 4)
            {
                if (Kind(_path.Branch, i) != Bed.Glass) continue;
                Vector3 p = _path.Branch.Points[i];
                int cx = Mathf.RoundToInt((p.X - _origin.X) / Cell), cz = Mathf.RoundToInt((p.Z - _origin.Y) / Cell);
                for (int z = Math.Max(0, cz - reach); z <= Math.Min(_nz - 1, cz + reach); z++)
                {
                    for (int x = Math.Max(0, cx - reach); x <= Math.Min(_nx - 1, cx + reach); x++)
                    {
                        seen[z * _nx + x] = true;
                    }
                }
            }

            return seen;
        }

        /// <summary>True for a piece of ground that would cut across the inside of a tunnel: the tunnel's front wall hides the hole.</summary>
        private bool InTunnel(int a, int b, int c)
        {
            Vector3 P(int n) => new Vector3(At(n).X, _height[n], At(n).Y);
            Vector3 pa = P(a), pb = P(b), pc = P(c), mid = (pa + pb + pc) / 3.0f;
            float low = Mathf.Min(pa.Y, Mathf.Min(pb.Y, pc.Y)), high = Mathf.Max(pa.Y, Mathf.Max(pb.Y, pc.Y));
            foreach (TrackPath road in _roads)
            {
                foreach (CoastPlace place in road.Places)
                {
                    if (place.Kind != CoastKind.Tunnel && place.Kind != CoastKind.GlassTunnel) continue;
                    for (int i = place.From - 4; i <= place.To + 4; i += 2)
                    {
                        Vector3 r = road.Point(i);
                        if (high < r.Y - 0.9f || low > r.Y + Ceiling + 1.0f) continue;
                        foreach (Vector3 q in new[] { pa, pb, pc, mid, (pa + pb) * 0.5f, (pb + pc) * 0.5f, (pc + pa) * 0.5f })
                        {
                            if (new Vector2(q.X - r.X, q.Z - r.Z).Length() < road.HalfWidth(i) + 1.5f) return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>True where the water's surface would show inside a passage going down through the ground.</summary>
        private bool CutsTunnel(Vector2 cell)
        {
            foreach (TrackPath road in _roads)
            {
                foreach (CoastPlace place in road.Places)
                {
                    if (place.Kind != CoastKind.Tunnel && place.Kind != CoastKind.Aquarium) continue;
                    for (int i = place.From; i <= place.To; i += 2)
                    {
                        Vector3 p = road.Points[i];
                        if (p.Y - 2.0f < _sea && p.Y + Ceiling + 1.0f > _sea && cell.DistanceTo(new Vector2(p.X, p.Z)) < road.HalfWidth(i) + 7.5f) return true;
                    }
                }
            }

            return false;
        }

        private void AddSea(Node3D parent, Material water)
        {
            // Water everywhere but well inland, so that it can't show through a
            // cutting where the road dips below sea level.
            SurfaceTool st = CoastKit.Begin();
            void Sheet(float x0, float z0, float x1, float z1)
            {
                foreach (var p in new[] { (x0, z0), (x1, z0), (x1, z1), (x0, z0), (x1, z1), (x0, z1) })
                {
                    st.SetNormal(Vector3.Up);
                    st.AddVertex(new Vector3(p.Item1, _sea, p.Item2));
                }
            }

            const float far = 5200.0f;
            Vector2 min = Min, max = Max, mid = (min + max) * 0.5f;
            Sheet(mid.X - far, mid.Y - far, mid.X + far, min.Y);
            Sheet(mid.X - far, max.Y, mid.X + far, mid.Y + far);
            Sheet(mid.X - far, min.Y, min.X, max.Y);
            Sheet(max.X, min.Y, mid.X + far, max.Y);
            for (int z = 0; z < _nz - 1; z++)
            {
                int from = -1;
                for (int x = 0; x <= _nx - 1; x++)
                {
                    int n = z * _nx + x;
                    bool wet = x < _nx - 1 && Mathf.Min(Mathf.Min(_inland[n], _inland[n + 1]), Mathf.Min(_inland[n + _nx], _inland[n + _nx + 1])) < 14.0f
                        && !CutsTunnel(At(n) + new Vector2(Cell, Cell) * 0.5f);
                    if (wet && from < 0) from = x;
                    if (!wet && from >= 0)
                    {
                        Sheet(min.X + from * Cell, min.Y + z * Cell, min.X + x * Cell, min.Y + (z + 1) * Cell);
                        from = -1;
                    }
                }
            }

            parent.AddChild(new MeshInstance3D { Name = "Sea", Mesh = st.Commit(), MaterialOverride = water, CastShadow = CoastKit.Off });
        }

        /// <summary>How deep the water is at each grid point, for the sea's colour: black at the shore, white from 14 m down.</summary>
        public ImageTexture DepthTexture()
        {
            var image = Image.CreateEmpty(_nx, _nz, false, Image.Format.R8);
            for (int n = 0; n < _height.Length; n++)
            {
                float depth = Mathf.Clamp((_sea - _height[n]) / 14.0f, 0.0f, 1.0f);
                image.SetPixel(n % _nx, n / _nx, new Color(depth, depth, depth));
            }

            return ImageTexture.CreateFromImage(image);
        }
    }
}
