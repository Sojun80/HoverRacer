using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The mountain under a Snow track: a height grid shaped from the road itself, so
    /// moving the road moves the mountain with it, cut and filled along both routes.
    /// It is drawn and driven on.
    /// </summary>
    public class SnowTerrain
    {
        public const float Cell = 8.0f;
        public const float CaveRoof = 14.0f;     // clear height of the cave above its floor
        private const float Margin = 320.0f;

        private enum Bed { Ground, Run, Lake, Cave }

        private readonly TrackPath _path;
        private readonly TrackPath[] _roads;
        private readonly Vector2 _origin;
        private readonly int _nx, _nz;
        private readonly float[] _height, _far, _ice, _crack; // _crack: 1 over the crevasse and the way out of it
        private readonly float _lake;

        public Vector2 Min => _origin;
        public Vector2 Max => _origin + new Vector2(_nx - 1, _nz - 1) * Cell;
        public float LakeLevel => _lake;

        /// <summary>The frozen waterfall at the head of the lake: the middle of its foot, and the way it faces.</summary>
        public Vector3 Icefall { get; private set; }
        public Vector3 IcefallFacing { get; private set; }
        public const float IcefallWide = 96.0f, IcefallTall = 52.0f;

        public SnowTerrain(TrackPath path, TrackPath[] roads)
        {
            _path = path;
            _roads = roads;
            _lake = path.Points[(path.Snowfields.LakeFrom + path.Snowfields.LakeTo) / 2].Y - 0.25f;
            Vector2 min = new Vector2(1e9f, 1e9f), max = -min;
            foreach (TrackPath road in roads)
            {
                foreach (Vector3 p in road.Points)
                {
                    min = min.Min(new Vector2(p.X, p.Z));
                    max = max.Max(new Vector2(p.X, p.Z));
                }
            }

            if (path.Snowfields.Frame is Rect2 frame) (min, max) = (frame.Position, frame.End);
            _origin = min - new Vector2(Margin, Margin);
            _nx = Mathf.CeilToInt((max.X - min.X + 2.0f * Margin) / Cell) + 1;
            _nz = Mathf.CeilToInt((max.Y - min.Y + 2.0f * Margin) / Cell) + 1;
            _height = new float[_nx * _nz];
            _far = new float[_nx * _nz];
            _ice = new float[_nx * _nz];
            _crack = new float[_nx * _nz];
            // Straight ahead as you come out of the Chute, across the lake.
            int out_ = path.Snowfields.LakeFrom + 26;
            IcefallFacing = -CoastKit.Flat(path.Tangents[out_]);
            Icefall = path.Points[out_] - IcefallFacing * 262.0f;
            Icefall = new Vector3(Icefall.X, _lake, Icefall.Z);
            Shape();
            RaiseIcefall();
            Carve();
            RaiseSkiHill(); // needs the distances to the road
            RaiseRidges();
            Widen();
            Blunt();
            ShapeMouths();
            CutCrevasse();
        }

        /// <summary>Ground height at a point.</summary>
        public float Height(float x, float z) { return Bilinear(_height, x, z); }
        public float Height(Vector3 p) { return Height(p.X, p.Z); }

        /// <summary>Metres from the nearest road's edge.</summary>
        public float FromRoad(float x, float z) { return Bilinear(_far, x, z); }

        /// <summary>1 on the frozen lake, 0 off it.</summary>
        public float OnLake(float x, float z) { return Bilinear(_ice, x, z); }

        public Vector3 Normal(float x, float z)
        {
            return new Vector3(Height(x - 4, z) - Height(x + 4, z), 8.0f, Height(x, z - 4) - Height(x, z + 4)).Normalized();
        }

        /// <summary>The middle of the ski hill inside the lap, and how far its slopes reach.</summary>
        public static readonly Vector2 SkiHill = new Vector2(308.0f, -228.0f);
        public const float SkiHillReach = 230.0f;

        /// <summary>A hill with a flat top for the ski resort. It fades out well before it gets near a road.</summary>
        private void RaiseSkiHill()
        {
            for (int n = 0; n < _height.Length; n++)
            {
                float d = At(n).DistanceTo(SkiHill) / 128.0f;
                if (d > 3.0f) continue;
                _height[n] += Mathf.Min(74.0f * Mathf.Exp(-d * d), 62.0f) * Mathf.SmoothStep(45.0f, 130.0f, _far[n]);
            }
        }

        /// <summary>Points along the middle of a ridge, every other sample.</summary>
        public static List<Vector2> RidgeLine(TrackPath path, SnowRidge r)
        {
            var line = new List<Vector2>();
            for (int k = r.From; k <= r.To; k += 2)
            {
                Vector3 p = (path.Points[path.Wrap(r.Bend - k)] + path.Points[path.Wrap(r.Bend + k)]) * 0.5f;
                line.Add(new Vector2(p.X, p.Z));
            }

            return line;
        }

        private void RaiseRidges()
        {
            foreach (SnowRidge r in _path.Snowfields.Ridges)
            {
                List<Vector2> line = RidgeLine(_path, r);
                for (int n = 0; n < _height.Length; n++)
                {
                    float d = float.MaxValue;
                    foreach (Vector2 q in line) d = Mathf.Min(d, q.DistanceTo(At(n)));
                    if (d < 40.0f) _height[n] += r.Tall * Mathf.Exp(-d * d / 200.0f) * Mathf.SmoothStep(9.0f, 20.0f, _far[n]);
                }
            }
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

        private Bed Kind(TrackPath road, int i)
        {
            SnowMarks s = _path.Snowfields;
            if (road != _path && i >= s.CaveFrom && i <= s.CaveTo) return Bed.Cave;
            if (road.HasTube(i)) return Bed.Run;
            if (road == _path && i >= s.LakeFrom && i <= s.LakeTo) return Bed.Lake;
            return Bed.Ground;
        }

        private void Shape()
        {
            var guide = new List<Vector3>();
            foreach (TrackPath road in _roads)
            {
                for (int i = 0; i < road.Count; i += 6)
                {
                    if (Kind(road, i) != Bed.Cave) guide.Add(road.Points[i]);
                }
            }

            var soft = new FastNoiseLite { Seed = 4, Frequency = 0.011f, FractalOctaves = 3 };
            var peaks = new FastNoiseLite { Seed = 21, Frequency = 0.0042f, FractalType = FastNoiseLite.FractalTypeEnum.Ridged, FractalOctaves = 4 };
            for (int n = 0; n < _height.Length; n++)
            {
                Vector2 p = At(n);
                float sum = 0.0f, weight = 0.0f, near = 1e9f;
                foreach (Vector3 g in guide)
                {
                    float d = p.DistanceSquaredTo(new Vector2(g.X, g.Z));
                    float w = 1.0f / Mathf.Pow(d + 500.0f, 1.7f);
                    sum += g.Y * w;
                    weight += w;
                    near = Mathf.Min(near, d);
                }

                near = Mathf.Sqrt(near);
                float away = Mathf.Clamp((near - 45.0f) / 230.0f, 0.0f, 1.0f);
                float rise = Inside(p) ? 26.0f : 118.0f; // low inside the lap, so you can see across it
                _height[n] = sum / weight + soft.GetNoise2D(p.X, p.Y) * Mathf.Lerp(2.0f, 14.0f, away)
                    + away * away * rise + away * rise * 0.75f * (peaks.GetNoise2D(p.X, p.Y) + 0.25f);
            }

            // The lake: level ground out from the road over it, with a soft shore.
            SnowMarks s = _path.Snowfields;
            for (int n = 0; n < _height.Length; n++)
            {
                Vector2 p = At(n);
                float d = 1e9f;
                for (int i = s.LakeFrom + 8; i <= s.LakeTo - 12; i += 5)
                {
                    Vector3 q = _path.Points[i];
                    d = Mathf.Min(d, p.DistanceTo(new Vector2(q.X, q.Z)));
                }

                float shore = 74.0f + soft.GetNoise2D(p.X * 1.7f, p.Y * 1.7f) * 26.0f;
                float on = 1.0f - Mathf.Clamp((d - shore) / 34.0f, 0.0f, 1.0f);
                on = on * on * (3.0f - 2.0f * on);
                _height[n] = Mathf.Lerp(_height[n], _lake, on);
                _ice[n] = Mathf.Clamp((on - 0.9f) * 10.0f, 0.0f, 1.0f);
            }
        }

        /// <summary>The cliff the frozen waterfall hangs from: a shelf of land behind it, level with its top.</summary>
        private void RaiseIcefall()
        {
            Vector3 across = Vector3.Up.Cross(IcefallFacing);
            for (int n = 0; n < _height.Length; n++)
            {
                Vector2 p = At(n);
                var off = new Vector3(p.X - Icefall.X, 0.0f, p.Y - Icefall.Z);
                float behind = -off.Dot(IcefallFacing), w = Mathf.Abs(off.Dot(across));
                float wide = 1.0f - Mathf.Clamp((w - IcefallWide * 0.5f) / 60.0f, 0.0f, 1.0f);
                if (behind > 5.0f) _height[n] = Mathf.Max(_height[n], _lake + (IcefallTall - 1.0f) * wide * Mathf.Clamp(1.6f - behind / 220.0f, 0.0f, 1.0f));
                else if (behind > -46.0f && w < IcefallWide * 0.5f + 14.0f) _height[n] = Mathf.Min(_height[n], _lake + Mathf.Max(0.0f, w - IcefallWide * 0.5f) * 0.6f);
            }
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

        // ---- Fitting the land to the road --------------------------------

        private void Carve()
        {
            Array.Fill(_far, 200.0f);
            const int reach = 9;
            foreach (bool raise in new[] { true, false })
            {
                foreach (TrackPath road in _roads)
                {
                    var best = new float[_height.Length];
                    var at = new int[_height.Length];
                    Array.Fill(best, float.MaxValue);
                    for (int i = 0; i < road.Count; i++)
                    {
                        Vector3 p = road.Points[i];
                        int cx = Mathf.RoundToInt((p.X - _origin.X) / Cell), cz = Mathf.RoundToInt((p.Z - _origin.Y) / Cell);
                        for (int z = Math.Max(0, cz - reach); z <= Math.Min(_nz - 1, cz + reach); z++)
                        {
                            for (int x = Math.Max(0, cx - reach); x <= Math.Min(_nx - 1, cx + reach); x++)
                            {
                                int n = z * _nx + x;
                                float d = At(n).DistanceTo(new Vector2(p.X, p.Z)) - road.HalfWidth(i);
                                if (d < best[n]) { best[n] = d; at[n] = i; }
                            }
                        }
                    }

                    for (int n = 0; n < _height.Length; n++)
                    {
                        if (best[n] == float.MaxValue) continue;
                        int i = at[n];
                        Bed bed = Kind(road, i);
                        if (bed != Bed.Cave) _far[n] = Mathf.Min(_far[n], best[n]);
                        Vector3 p = road.Points[i];
                        Vector2 q = At(n);
                        float across = (q.X - p.X) * road.Rights[i].X + (q.Y - p.Z) * road.Rights[i].Z, half = road.HalfWidth(i) + 1.0f;
                        p.Y += road.Rights[i].Y * Mathf.Clamp(across, -half, half); // banking lowers one edge
                        _height[n] = raise ? Mathf.Max(_height[n], Floor(bed, p.Y, best[n])) : Mathf.Min(_height[n], Roof(bed, p.Y, best[n]));
                    }
                }
            }
        }

        /// <summary>The lowest the ground may be, `e` metres out from the edge of a road at height y.</summary>
        private static float Floor(Bed bed, float y, float e)
        {
            switch (bed)
            {
                case Bed.Cave: return y + CaveRoof + 4.0f - Mathf.Max(0.0f, e - 6.0f) * 0.8f;
                case Bed.Run: return y - 3.0f - Mathf.Max(0.0f, e - 10.0f) * 0.8f;
                case Bed.Lake: return y - 0.9f;
                default: return y - 1.4f - Mathf.Max(0.0f, e - 9.0f) * 0.75f;
            }
        }

        /// <summary>The highest the ground may be there.</summary>
        private static float Roof(Bed bed, float y, float e)
        {
            switch (bed)
            {
                case Bed.Cave: return float.MaxValue;
                case Bed.Run: return y - 2.6f + Mathf.Max(0.0f, e - 1.0f) * 0.75f;
                case Bed.Lake: return y - 0.9f + Mathf.Max(0.0f, e - 6.0f) * 0.1f;
                default: return y - 1.2f + Mathf.Max(0.0f, e - 12.0f) * 0.85f;
            }
        }

        /// <summary>
        /// The crevasse under the jump: a deep crack across the ridge, narrowing away from the road. Towards the lower side
        /// its floor climbs gently and opens on to the snow there, so a car that fell in can drive out.
        /// </summary>
        private void CutCrevasse()
        {
            SnowMarks s = _path.Snowfields;
            if (s.Land <= s.Lip) return;
            Vector3 a = _path.Points[s.Lip], b = _path.Points[s.Land];
            _crackMiddle = (a + b) * 0.5f;
            _crackAlong = CoastKit.Flat(b - a);
            _crackAcross = Vector3.Up.Cross(_crackAlong);
            _crackHalf = new Vector2(b.X - a.X, b.Z - a.Z).Length() * 0.5f - 1.0f;
            _crackTop = b.Y;
            if (Height(_crackMiddle + _crackAcross * WayOutTo) > Height(_crackMiddle - _crackAcross * WayOutTo)) _crackAcross = -_crackAcross; // + is the way out
            float mouth = Height(_crackMiddle + _crackAcross * WayOutTo), floor = b.Y - CrackDeep;
            for (int n = 0; n < _height.Length; n++)
            {
                Vector2 p = At(n);
                var off = new Vector3(p.X - _crackMiddle.X, 0.0f, p.Y - _crackMiddle.Z);
                float w = off.Dot(_crackAcross), u = AlongCrack(off, w);
                float open = _crackHalf * Mathf.Clamp(1.25f - Mathf.Abs(w) / 130.0f, 0.0f, 1.0f);
                float room = w > WayOutFrom ? 34.0f : _crackHalf * Mathf.Clamp(1.25f - Mathf.Abs(w) / 130.0f, 0.5f, 1.0f) + 14.0f;
                if (w > -125.0f && w < WayOutTo && Mathf.Abs(u) < room && FromAnyOther(p, s, 14.0f)) _crack[n] = 1.0f; // not the road it opens on to
                if (Mathf.Abs(u) < open && FromAnyOther(p, s, 34.0f)) _height[n] = Mathf.Min(_height[n], b.Y - 46.0f * Mathf.Clamp(1.4f - Mathf.Abs(w) / 95.0f, 0.0f, 1.0f));
                // The way out: one even slope, with sides that lean back more and more.
                if (w < WayOutFrom - 8.0f || w > WayOutTo + 8.0f || !FromAnyOther(p, s, 18.0f)) continue;
                float rise = Mathf.Lerp(floor, mouth, Mathf.Clamp((w - WayOutFrom) / (WayOutTo - WayOutFrom), 0.0f, 1.0f));
                float lean = Mathf.Lerp(8.0f, 1.5f, Mathf.Clamp((w - 46.0f) / 30.0f, 0.0f, 1.0f)); // upright as far as the ice faces hang
                _height[n] = Mathf.Min(_height[n], rise + Mathf.Max(0.0f, Mathf.Abs(u) - 13.0f) * lean);
            }
        }

        private const float CrackDeep = 46.0f, WayOutFrom = 24.0f, WayOutTo = 115.0f; // metres: its floor below the road, and where the way out starts and ends
        private Vector3 _crackMiddle, _crackAlong, _crackAcross;
        private float _crackHalf, _crackTop = float.MinValue;

        /// <summary>How far a point is from the middle of the crack, which winds a little.</summary>
        private float AlongCrack(Vector3 off, float w) => off.Dot(_crackAlong) - Mathf.Sin(w * 0.045f) * Mathf.Min(Mathf.Abs(w) * 0.12f, 9.0f);

        /// <summary>Down in the crevasse or on the way out of it.</summary>
        public bool InCrevasse(Vector3 p) { return p.Y < _crackTop - 5.0f && Bilinear(_crack, p.X, p.Z) > 0.5f; }

        /// <summary>On the floor of the crevasse or of the way out, where nothing should stand in a car's way.</summary>
        public bool CrevasseFloor(Vector3 p) { return p.Y < _crackTop - 30.0f && Bilinear(_crack, p.X, p.Z) > 0.5f; }

        /// <summary>True well away from every piece of road but the jump itself.</summary>
        private bool FromAnyOther(Vector2 p, SnowMarks s, float clear)
        {
            for (int i = 0; i < _path.Count; i += 4)
            {
                if (i > s.Lip - 40 && i < s.Land + 40) continue;
                if (p.DistanceTo(new Vector2(_path.Points[i].X, _path.Points[i].Z)) < _path.HalfWidth(i) + clear) return false;
            }

            return true;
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

        /// <summary>Round each mouth of the cave the hill comes down no higher than the ice front, so nothing sticks up beside the run.</summary>
        private void ShapeMouths()
        {
            if (_path.Branch == null) return;
            SnowMarks s = _path.Snowfields;
            foreach (var (mouth, way) in new[] { (s.CaveFrom, -1), (s.CaveTo, 1) })
            {
                Vector3 p = _path.Branch.Points[mouth], along = CoastKit.Flat(_path.Branch.Tangents[mouth]) * way;
                for (int n = 0; n < _height.Length; n++)
                {
                    Vector2 q = At(n);
                    var off = new Vector3(q.X - p.X, 0.0f, q.Y - p.Z);
                    float ahead = off.Dot(along), side = Mathf.Abs(off.Dot(Vector3.Up.Cross(along)));
                    if (ahead < -10.0f || ahead > 60.0f || side > 70.0f) continue;
                    float e = Mathf.Max(0.0f, side - _path.Branch.HalfWidth(mouth) - 4.0f);
                    _height[n] = Mathf.Min(_height[n], p.Y - 2.0f + e * 0.45f + Mathf.Max(0.0f, -ahead) * 0.5f);
                }
            }
        }

        // ---- Triangles ----------------------------------------------------

        private IEnumerable<(int, int, int)> Triangles(int x0, int z0, int x1, int z1)
        {
            for (int z = z0; z < z1; z++)
            {
                for (int x = x0; x < x1; x++)
                {
                    int a = z * _nx + x, b = a + 1, c = a + _nx, d = c + 1;
                    if (!InCave(a, b, c)) yield return (a, b, c);
                    if (!InCave(b, d, c)) yield return (b, d, c);
                }
            }
        }

        // ---- Solid out past the put-back line --------------------------------

        private float[] _wide;

        /// <summary>
        /// How far each point of the land is past the edge of the nearest road, out to well past where a car is put
        /// back (LapTimer.SolidPast). The cave counts as a road here, so the snow on top of it is solid too.
        /// Only for which ground is solid: the land's shape doesn't use it.
        /// </summary>
        private void Widen()
        {
            _wide = new float[_nx * _nz];
            Array.Fill(_wide, float.MaxValue);
            int reach = Mathf.CeilToInt((LapTimer.SolidPast + 30.0f) / Cell);
            foreach (TrackPath road in _roads)
            {
                for (int i = 0; i < road.Count; i += 2)
                {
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

        /// <summary>The land as triangles, for driving on, out to `within` metres from a road, minus any the test turns down.</summary>
        public List<Vector3> DrivableFaces(float within, Func<Vector3, bool> keep)
        {
            var faces = new List<Vector3>();
            foreach (var t in Triangles(0, 0, _nx - 1, _nz - 1))
            {
                if (Mathf.Min(_far[t.Item1], Mathf.Min(_far[t.Item2], _far[t.Item3])) > within && !WithinSolid(t.Item1, t.Item2, t.Item3)) continue;
                Vector3 a = Corner(t.Item1), b = Corner(t.Item2), c = Corner(t.Item3);
                if (!keep((a + b + c) / 3.0f)) continue;
                faces.Add(a); faces.Add(b); faces.Add(c);
            }

            foreach (var (a, b, c) in CaveRims())
            {
                if (!keep((a + b + c) / 3.0f)) continue;
                faces.Add(a); faces.Add(b); faces.Add(c);
            }

            return faces;
        }

        private Vector3 Corner(int n) { Vector2 p = At(n); return new Vector3(p.X, _height[n], p.Y); }

        /// <summary>True for a piece of ground that would cut across the inside of the cave; the fronts at its mouths hide the hole.</summary>
        private bool InCave(int a, int b, int c) => InCave(Corner(a), Corner(b), Corner(c), 1.5f);

        private bool InCave(Vector3 pa, Vector3 pb, Vector3 pc, float spare)
        {
            if (_path.Branch == null) return false;
            float low = Mathf.Min(pa.Y, Mathf.Min(pb.Y, pc.Y)), high = Mathf.Max(pa.Y, Mathf.Max(pb.Y, pc.Y));
            TrackPath road = _path.Branch;
            for (int i = _path.Snowfields.CaveFrom; i <= _path.Snowfields.CaveTo; i += 2)
            {
                Vector3 r = road.Points[i];
                if (high < r.Y - 0.9f || low > r.Y + CaveRoof + 1.0f) continue;
                if (new Vector2(pa.X - r.X, pa.Z - r.Z).Length() > 40.0f) continue;
                float room = road.HalfWidth(i) + spare;
                foreach (Vector3 q in new[] { pa, pb, pc, (pa + pb) * 0.5f, (pb + pc) * 0.5f, (pc + pa) * 0.5f, (pa + pb + pc) / 3.0f })
                {
                    if (OutsideMouth(road, q)) continue;
                    if (new Vector2(q.X - r.X, q.Z - r.Z).Length() < room) return true;
                }
            }

            return false;
        }

        /// <summary>True where the snow heaped over the cave lies higher than the land, so nothing should stand on the land itself.</summary>
        public bool UnderCaveSnow(Vector2 p)
        {
            if (_path.Branch == null) return false;
            for (int i = _path.Snowfields.CaveFrom - 4; i <= _path.Snowfields.CaveTo + 4; i += 3)
            {
                Vector3 r = _path.Branch.Points[i];
                if (p.DistanceTo(new Vector2(r.X, r.Z)) < 32.0f && Height(p.X, p.Y) < r.Y + CaveRoof + 1.8f) return true;
            }

            return false;
        }

        /// <summary>True for a point just outside one of the cave's mouths: the ground stays whole right up to the ice front.</summary>
        private bool OutsideMouth(TrackPath cave, Vector3 q)
        {
            foreach (var (mouth, way) in new[] { (_path.Snowfields.CaveFrom, -1), (_path.Snowfields.CaveTo, 1) })
            {
                float ahead = (q - cave.Points[mouth]).Dot(CoastKit.Flat(cave.Tangents[mouth]) * way);
                if (ahead > 0.3f && ahead < 20.0f) return true;
            }

            return false;
        }

        /// <summary>The ground squares cut by the cave, in small pieces, so the hole is no wider than the cave itself.</summary>
        private List<(Vector3, Vector3, Vector3)> CaveRims()
        {
            if (_rims != null) return _rims;
            _rims = new List<(Vector3, Vector3, Vector3)>();
            void Split(Vector3 a, Vector3 b, Vector3 c, int deep)
            {
                if (!InCave(a, b, c, 0.6f)) { _rims.Add((a, b, c)); return; }
                if (deep == 0) return;
                Vector3 ab = (a + b) * 0.5f, bc = (b + c) * 0.5f, ca = (c + a) * 0.5f;
                Split(a, ab, ca, deep - 1); Split(ab, b, bc, deep - 1); Split(ca, bc, c, deep - 1); Split(ab, bc, ca, deep - 1);
            }

            for (int z = 0; z < _nz - 1; z++)
            {
                for (int x = 0; x < _nx - 1; x++)
                {
                    int a = z * _nx + x, b = a + 1, c = a + _nx, d = c + 1;
                    if (InCave(a, b, c)) Split(Corner(a), Corner(b), Corner(c), 3);
                    if (InCave(b, d, c)) Split(Corner(b), Corner(d), Corner(c), 3);
                }
            }

            return _rims;
        }

        private List<(Vector3, Vector3, Vector3)> _rims;

        /// <summary>The land as meshes, in tiles so that off-screen parts cost nothing.</summary>
        public void AddTo(Node3D parent, Material snow)
        {
            const int tile = 28;
            SurfaceTool rims = CoastKit.Begin();
            foreach (var (a, b, c) in CaveRims())
            {
                Vector3 up = (b - a).Cross(c - a).Normalized();
                foreach (Vector3 q in new[] { a, b, c })
                {
                    rims.SetNormal(up.Y < 0.0f ? -up : up);
                    rims.SetColor(Colors.Black);
                    rims.AddVertex(q);
                }
            }

            CoastKit.Show(parent, "CaveRims", rims, snow);
            for (int tz = 0; tz < _nz - 1; tz += tile)
            {
                for (int tx = 0; tx < _nx - 1; tx += tile)
                {
                    SurfaceTool st = CoastKit.Begin();
                    foreach (var t in Triangles(tx, tz, Math.Min(tx + tile, _nx - 1), Math.Min(tz + tile, _nz - 1)))
                    {
                        foreach (int n in new[] { t.Item1, t.Item2, t.Item3 })
                        {
                            int x = n % _nx, z = n / _nx;
                            float l = _height[z * _nx + Math.Max(x - 1, 0)], r = _height[z * _nx + Math.Min(x + 1, _nx - 1)];
                            float u = _height[Math.Max(z - 1, 0) * _nx + x], d = _height[Math.Min(z + 1, _nz - 1) * _nx + x];
                            st.SetNormal(new Vector3(l - r, 2.0f * Cell, u - d).Normalized());
                            st.SetColor(new Color(_ice[n], 0.0f, 0.0f));
                            st.AddVertex(Corner(n));
                        }
                    }

                    CoastKit.Show(parent, $"Land_{tx}_{tz}", st, snow);
                }
            }
        }
    }
}
