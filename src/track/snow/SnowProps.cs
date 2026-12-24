using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// What stands on a Snow track's mountain: pines, rocks, the village, the stadium
    /// round the Bowl, the cable car and the frozen waterfall. Pines and rocks near the
    /// road are solid; buildings have a fence in front.
    /// </summary>
    public class SnowProps
    {
        private static readonly Color White = new Color(0.93f, 0.95f, 0.99f);
        private readonly Node3D _parent;
        private readonly TrackPath _path;
        private readonly TrackPath[] _roads;
        private readonly SnowTerrain _land;
        private readonly CoastKit _kit = new CoastKit();
        private readonly RandomNumberGenerator _random = new RandomNumberGenerator { Seed = 77 };
        private readonly StaticBody3D _solid;
        private readonly List<(Vector2 at, float room)> _taken = new List<(Vector2, float)>();

        public SnowProps(Node3D parent, TrackPath path, TrackPath[] roads, SnowTerrain land)
        {
            _parent = parent;
            _path = path;
            _roads = roads;
            _land = land;
            _solid = new StaticBody3D { Name = "Solid", CollisionLayer = TrackBuilder.WallLayer, CollisionMask = 0, PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.05f, Bounce = 0.0f } };
        }

        public void Place(DetailSet surfaces)
        {
            StandardMaterial3D paint = CoastKit.Paint();
            _kit.Define("Pine", Pine(), paint, true, 620.0f);
            _kit.Define("PineSmall", PineSmall(), paint, false, 420.0f);
            _kit.Define("Rock", Rock(), paint, true, 520.0f);
            Buildings();
            Pines();
            Rocks();
            _kit.Commit(_parent);
            _parent.AddChild(_solid);
        }

        private Vector3 Ground(Vector2 p) { return new Vector3(p.X, _land.Height(p.X, p.Y), p.Y); }

        private bool Free(Vector2 p, float room)
        {
            foreach (var t in _taken)
            {
                if (t.at.DistanceTo(p) < t.room + room) return false;
            }

            return true;
        }

        // ---- Trees and rocks -----------------------------------------------

        private static Mesh Pine()
        {
            var s = new Shape();
            var green = Shape.Of(new Color(0.12f, 0.27f, 0.23f), 1.0f);
            var snow = Shape.Of(White, 1.0f);
            s.Tube(new Vector3(0, -0.6f, 0), new Vector3(0, 1.6f, 0), 0.28f, 0.22f, 5, Shape.Of(new Color(0.24f, 0.17f, 0.13f), 1.0f));
            for (int k = 0; k < 4; k++)
            {
                // Branches in tiers, each with snow lying on its upper part.
                float y = 1.0f + k * 1.75f, r = 2.3f - k * 0.50f, h = 2.7f - k * 0.18f;
                s.Tube(new Vector3(0, y, 0), new Vector3(0, y + h, 0), r, 0.05f, 7, green);
                s.Tube(new Vector3(0, y + h * 0.30f, 0), new Vector3(0, y + h * 1.02f, 0), r * 0.735f, 0.06f, 7, snow);
            }

            return s.Done();
        }

        private static Mesh PineSmall()
        {
            var s = new Shape();
            s.Tube(new Vector3(0, 0, 0), new Vector3(0, 4.4f, 0), 1.5f, 0.05f, 6, Shape.Of(new Color(0.14f, 0.30f, 0.26f), 1.0f));
            s.Tube(new Vector3(0, 1.7f, 0), new Vector3(0, 4.5f, 0), 1.0f, 0.05f, 6, Shape.Of(White, 1.0f));
            return s.Done();
        }

        private static Mesh Rock()
        {
            var s = new Shape();
            float Lump(Vector3 d) => 0.86f + 0.16f * Mathf.Sin(d.X * 5.1f + d.Z * 3.3f) + 0.10f * Mathf.Sin(d.Y * 7.7f + d.X * 4.0f);
            s.Ball(Vector3.Zero, Vector3.One * 2.0f, 9, 6, Shape.Of(new Color(0.34f, 0.36f, 0.42f), 1.0f), -1.0f, 1.0f, Lump);
            s.Ball(new Vector3(0, 0.10f, 0), Vector3.One * 2.0f, 9, 3, Shape.Of(White, 1.0f), 0.55f, 1.0f, Lump);
            return s.Done();
        }

        private void Pines()
        {
            var noise = new FastNoiseLite { Seed = 9, Frequency = 0.012f };
            Vector2 size = _land.Max - _land.Min;
            var tint = new Color(1, 1, 1);
            for (int n = 0; n < 15000; n++)
            {
                Vector2 p = _land.Min + new Vector2(_random.Randf() * size.X, _random.Randf() * size.Y);
                float road = _land.FromRoad(p.X, p.Y);
                if (road < 11.0f || _land.OnLake(p.X, p.Y) > 0.02f) continue;
                Vector3 at = Ground(p);
                float thick = noise.GetNoise2D(p.X, p.Y) + (NearPines(p) ? 0.55f : 0.0f) - Mathf.Max(at.Y - 118.0f, 0.0f) * 0.014f; // thins out higher up
                if (thick < 0.12f + _random.Randf() * 0.35f) continue;
                if (_land.Normal(p.X, p.Y).Y < 0.80f || !Free(p, 2.0f)) continue;
                float tall = _random.RandfRange(0.8f, 1.7f);
                bool small = road > 150.0f || _random.Randf() < 0.22f;
                var basis = Basis.Identity.Rotated(Vector3.Up, _random.Randf() * Mathf.Tau).Scaled(new Vector3(tall, tall * _random.RandfRange(0.9f, 1.25f), tall));
                float light = _random.RandfRange(0.86f, 1.04f);
                _kit.Add(small ? "PineSmall" : "Pine", new Transform3D(basis, at), tint * new Color(light, light, light));
                if (road < 60.0f && !small)
                {
                    _solid.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.45f * tall, Height = 9.0f }, Position = at + Vector3.Up * 3.5f });
                }

                _taken.Add((p, small ? 0.6f : 1.6f));
            }
        }

        private bool NearPines(Vector2 p)
        {
            var (from, to) = _path.Snowfields.Pines;
            for (int i = from; i <= to; i += 12)
            {
                if (p.DistanceTo(new Vector2(_path.Points[i].X, _path.Points[i].Z)) < 95.0f) return true;
            }

            return false;
        }

        private void Rocks()
        {
            Vector2 size = _land.Max - _land.Min;
            for (int n = 0; n < 900; n++)
            {
                Vector2 p = _land.Min + new Vector2(_random.Randf() * size.X, _random.Randf() * size.Y);
                float road = _land.FromRoad(p.X, p.Y);
                if (road < 13.0f || road > 190.0f || _land.OnLake(p.X, p.Y) > 0.02f || !Free(p, 3.0f)) continue;
                float big = _random.RandfRange(0.9f, 3.4f);
                Vector3 at = Ground(p) + Vector3.Up * big * 0.15f;
                var t = new Transform3D(Basis.Identity.Rotated(Vector3.Up, _random.Randf() * Mathf.Tau).Scaled(new Vector3(big, big * _random.RandfRange(0.6f, 1.0f), big * _random.RandfRange(0.8f, 1.3f))), at);
                _kit.Add("Rock", t, Colors.White);
                if (road < 60.0f) _solid.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = big * 0.85f }, Position = at });
                _taken.Add((p, big));
            }
        }

        // ---- Buildings ---------------------------------------------------------

        private static readonly Color Log = new Color(0.45f, 0.27f, 0.15f), Plaster = new Color(0.93f, 0.89f, 0.80f), Stone = new Color(0.50f, 0.49f, 0.50f);
        private static readonly Color Lamp = new Color(1.0f, 0.78f, 0.42f);

        private void Buildings()
        {
            StandardMaterial3D paint = CoastKit.Paint(), lit = CoastKit.Glow();
            _kit.Define("Chalet", Chalet(false), paint, true, 700.0f);
            _kit.Define("ChaletLights", Chalet(true), lit, false, 700.0f);
            _kit.Define("Church", Church(false), paint, true);
            _kit.Define("ChurchLights", Church(true), lit, false);
            _kit.Define("Flag", Flag(), paint, true, 500.0f);
            _kit.Define("Fan", Fan(), paint, false, 260.0f);
            var fence = CoastKit.Begin();
            var glass = CoastKit.Begin();
            var stand = CoastKit.Begin();
            var faces = new List<Vector3>();
            Village(fence, glass, faces);
            Stadium(fence, glass, stand, faces);
            CoastKit.Show(_parent, "Fences", fence, paint, true);
            CoastKit.Show(_parent, "FenceGlass", glass, CoastKit.Outdoors(1.0f, true));
            CoastKit.Show(_parent, "Stands", stand, paint, true);
            SnowScenery.AddBody(_parent, "FenceBody", faces, TrackBuilder.WallLayer, null, 0.05f);
            Icefall();
            _parent.AddChild(CableCar.Build(_path, _land));
        }

        /// <summary>Chalets down both sides of the start straight, set well back behind one long fence.</summary>
        private void Village(SurfaceTool fence, SurfaceTool glass, List<Vector3> faces)
        {
            var (from, to) = _path.Snowfields.Village;
            int length = _path.Wrap(to - from);
            const float fenceAt = 13.0f;
            for (int side = -1; side <= 1; side += 2)
            {
                var line = new List<Vector3>();
                int clear = from + (side < 0 ? 0 : 10);
                for (int n = 0; n <= length; n += 2)
                {
                    int i = _path.Wrap(from + n);
                    // The fence swings away from the road at both ends, so there's no bare end to hit.
                    float flare = Mathf.Max(0.0f, 1.0f - Mathf.Min(n, length - n) / 14.0f) * 9.0f;
                    line.Add(Beside(i, side * (_path.HalfWidth(i) + fenceAt + flare)));
                }

                AddFence(line, fence, glass, faces);
                for (int n = 12, k = 0; n < length - 14; n += 11, k++)
                {
                    int i = _path.Wrap(clear + n);
                    float back = _path.HalfWidth(i) + fenceAt + 11.0f + _random.RandfRange(0.0f, 5.0f) + (k % 3 == 1 ? 15.0f : 0.0f);
                    bool church = side > 0 && k == 6;
                    if (church) back += 12.0f;
                    Vector3 at = Beside(i, side * back);
                    Vector3 facing = CoastKit.Flat(_path.Rights[i]) * -side;
                    facing = facing.Rotated(Vector3.Up, _random.RandfRange(-0.14f, 0.14f));
                    float size = church ? 1.0f : _random.RandfRange(0.9f, 1.25f);
                    var t = new Transform3D(new Basis(Vector3.Up.Cross(facing) * size, Vector3.Up * size, facing * size), at + Vector3.Down * 0.4f);
                    Color tint = Colors.White * _random.RandfRange(0.88f, 1.06f);
                    _kit.Add(church ? "Church" : "Chalet", t, tint);
                    _kit.Add(church ? "ChurchLights" : "ChaletLights", t, Colors.White);
                    _taken.Add((new Vector2(at.X, at.Z), 11.0f * size));
                    if (!church && k % 2 == 0) Row(i, side, _path.HalfWidth(i) + fenceAt + 2.2f);
                }
            }

            // Flags along the last of the straight and the start.
            for (int n = length / 3; n < length; n += 9)
            {
                int i = _path.Wrap(from + n);
                for (int side = -1; side <= 1; side += 2) _kit.Add("Flag", new Transform3D(new Basis(Vector3.Up, _random.RandfRange(-0.3f, 0.3f)), Beside(i, side * (_path.HalfWidth(i) + fenceAt + 1.4f))), Tint());
            }
        }

        private Color Tint()
        {
            var colors = new[] { new Color(0.95f, 0.18f, 0.15f), new Color(0.12f, 0.45f, 0.92f), new Color(1.0f, 0.78f, 0.12f), new Color(0.15f, 0.72f, 0.42f), new Color(0.95f, 0.95f, 0.97f), new Color(0.75f, 0.25f, 0.75f), new Color(1.0f, 0.45f, 0.10f) };
            return colors[_random.RandiRange(0, colors.Length - 1)];
        }

        private Vector3 Beside(int i, float right)
        {
            i = _path.Wrap(i);
            Vector3 p = _path.Points[i] + CoastKit.Flat(_path.Rights[i]) * right;
            return new Vector3(p.X, _land.Height(p.X, p.Z), p.Z);
        }

        /// <summary>A few people along the fence.</summary>
        private void Row(int i, int side, float at)
        {
            for (int n = -4; n <= 4; n++)
            {
                if (_random.Randf() < 0.35f) continue;
                Vector3 p = Beside(i, side * (at + _random.RandfRange(0.0f, 1.8f))) + CoastKit.Flat(_path.Tangents[_path.Wrap(i)]) * (n * 1.1f + _random.RandfRange(-0.3f, 0.3f));
                _kit.Add("Fan", new Transform3D(new Basis(Vector3.Up, _random.Randf() * 0.6f + (side > 0 ? -1.57f : 1.57f)), p + Vector3.Up * 0.1f), Tint());
            }
        }

        /// <summary>
        /// The track's own fence: solid blue and white to 1.2 m, clear above, its top well
        /// over the road. It stands in front of what it protects, not at the road's edge.
        /// </summary>
        private void AddFence(List<Vector3> line, SurfaceTool st, SurfaceTool glass, List<Vector3> faces)
        {
            Color blue = new Color(0.10f, 0.42f, 0.82f);
            for (int k = 0; k < line.Count - 1; k++)
            {
                Vector3 a = line[k], b = line[k + 1], across = (b - a).Cross(Vector3.Up).Normalized() * 0.25f;
                a.Y = Mathf.Max(a.Y, _land.Height(a.X, a.Z)); b.Y = Mathf.Max(b.Y, _land.Height(b.X, b.Z));
                float Top(Vector3 p) { int near = NearestSample(p); return Mathf.Max(p.Y, _path.Points[near].Y); }
                float ta = Top(a), tb = Top(b);
                Vector3 Lv(Vector3 p, float y) => new Vector3(p.X, y, p.Z);
                Vector3 a0 = a + Vector3.Down, b0 = b + Vector3.Down, a1 = Lv(a, ta + 1.2f), b1 = Lv(b, tb + 1.2f), a2 = Lv(a, ta + 2.8f), b2 = Lv(b, tb + 2.8f);
                Color col = k % 2 == 0 ? blue : White;
                CoastKit.Quad(st, a0 - across, a1 - across, b1 - across, b0 - across, col);
                CoastKit.Quad(st, a0 + across, a1 + across, b1 + across, b0 + across, col);
                CoastKit.Quad(st, a1 - across, a1 + across, b1 + across, b1 - across, White);
                CoastKit.Fade(glass, a1, b1, a2, b2, new Color(0.55f, 0.82f, 1.0f, 0.45f), new Color(0.8f, 0.97f, 1.0f, 0.12f));
                CoastKit.Quad(st, a2 - across * 0.3f, a2 + across * 0.3f, b2 + across * 0.3f, b2 - across * 0.3f, White);
                SnowScenery.AddFace(faces, a0, a2 + Vector3.Up * 0.3f, b2 + Vector3.Up * 0.3f, b0);
            }
        }

        private int NearestSample(Vector3 p)
        {
            int best = 0;
            float d = float.MaxValue;
            for (int i = 0; i < _path.Count; i += 3)
            {
                float e = new Vector2(_path.Points[i].X - p.X, _path.Points[i].Z - p.Z).LengthSquared();
                if (e < d) { d = e; best = i; }
            }

            return best;
        }

        /// <summary>
        /// Stands inside the Bowl, looking out at the wall you ride: steps of snow and timber
        /// full of people, with a fence round them.
        /// </summary>
        private void Stadium(SurfaceTool fence, SurfaceTool glass, SurfaceTool stand, List<Vector3> faces)
        {
            var (from, to) = _path.Snowfields.Stadium;
            int middle = (from + to) / 2 - 10;
            // The middle of the bend, from three points on it.
            Vector3 centre = _path.Points[middle] + CoastKit.Flat(_path.Rights[middle]) * 58.0f;
            float floor = _path.Points[middle].Y;
            const int parts = 22, rows = 7;
            Vector3 mid = CoastKit.Flat(_path.Points[middle] - centre);
            float first = -1.25f, last = 1.25f;
            Vector3 P(float f, float r, float y)
            {
                Vector3 d = mid.Rotated(Vector3.Up, Mathf.Lerp(first, last, f)) * r;
                return new Vector3(centre.X + d.X, floor + y, centre.Z + d.Z);
            }

            var line = new List<Vector3>();
            for (int k = 0; k <= 26; k++) line.Add(P(k / 26.0f * 1.06f - 0.03f, 36.0f, -1.0f));
            AddFence(line, fence, glass, faces);
            for (int row = 0; row < rows; row++)
            {
                float r0 = 33.0f - row * 1.9f, r1 = r0 - 1.9f, y0 = 0.6f + row * 1.15f, y1 = y0 + 1.15f;
                for (int k = 0; k < parts; k++)
                {
                    float f0 = k / (float)parts, f1 = (k + 1) / (float)parts;
                    bool aisle = k % 7 == 3;
                    Color step = aisle ? White : new Color(0.52f, 0.36f, 0.23f);
                    CoastKit.Quad(stand, P(f0, r0, y0 - 1.15f), P(f0, r0, y0), P(f1, r0, y0), P(f1, r0, y0 - 1.15f), row == 0 ? new Color(0.10f, 0.42f, 0.82f) : step);
                    CoastKit.Quad(stand, P(f0, r0, y0), P(f0, r1, y0), P(f1, r1, y0), P(f1, r0, y0), aisle ? White : new Color(0.62f, 0.45f, 0.30f));
                    for (int n = 0; n < 3 && !aisle; n++)
                    {
                        if (_random.Randf() < 0.16f) continue;
                        float f = Mathf.Lerp(f0, f1, (n + 0.5f + _random.RandfRange(-0.2f, 0.2f)) / 3.0f);
                        Vector3 out_ = CoastKit.Flat(P(f, 1.0f, 0.0f) - P(f, 0.0f, 0.0f));
                        _kit.Add("Fan", new Transform3D(new Basis(Vector3.Up.Cross(out_), Vector3.Up, out_), P(f, (r0 + r1) * 0.5f, y0)), Tint());
                    }

                    if (row == rows - 1) CoastKit.Quad(stand, P(f0, r1, -3.0f), P(f0, r1, y1 + 1.0f), P(f1, r1, y1 + 1.0f), P(f1, r1, -3.0f), new Color(0.42f, 0.28f, 0.18f));
                }
            }

            for (int k = 0; k <= 10; k++) _kit.Add("Flag", new Transform3D(Basis.Identity, P(k / 10.0f, 19.5f, 7.0f)), Tint());
            for (float r = 0.0f; r <= 40.0f; r += 8.0f)
            {
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Mathf.Tau / 12.0f;
                    _taken.Add((new Vector2(centre.X + Mathf.Cos(a) * r, centre.Z + Mathf.Sin(a) * r), 6.0f));
                }
            }
        }

        private static Mesh Chalet(bool lights)
        {
            var s = new Shape();
            Color log = Shape.Of(Log, 1), dark = Shape.Of(Log * 0.7f, 1), snow = Shape.Of(White, 1), wall = Shape.Of(Plaster, 1), lamp = Shape.Of(Lamp, 1);
            const float w = 11.0f, d = 9.0f;
            if (lights)
            {
                for (int k = -1; k <= 1; k++)
                {
                    s.Box(new Vector3(k * 3.3f, 1.7f, d * 0.5f + 0.06f), new Vector3(1.3f, 1.4f, 0.06f), lamp);
                    s.Box(new Vector3(k * 3.0f, 4.9f, d * 0.5f + 0.06f), new Vector3(1.2f, 1.3f, 0.06f), lamp);
                }

                s.Box(new Vector3(0, 7.4f, d * 0.5f + 0.06f), new Vector3(1.0f, 1.0f, 0.06f), lamp);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int k = -1; k <= 1; k += 2) s.Box(new Vector3(side * (w * 0.5f + 0.06f), 4.7f, k * 2.2f), new Vector3(0.06f, 1.2f, 1.2f), lamp);
                }

                return s.Done();
            }

            s.Box(new Vector3(0, 1.0f, 0), new Vector3(w, 4.4f, d), wall);
            s.Box(new Vector3(0, 4.6f, 0), new Vector3(w + 0.3f, 2.9f, d + 0.1f), log);
            // The gable, then the roof with a thick layer of snow, both hanging well over.
            float y = 6.0f, top = 9.6f, half = w * 0.5f + 1.6f, deep = d * 0.5f + 1.5f;
            s.Tri(new Vector3(-w * 0.5f, y, d * 0.5f), new Vector3(0, top - 0.6f, d * 0.5f), new Vector3(w * 0.5f, y, d * 0.5f), log);
            s.Tri(new Vector3(w * 0.5f, y, -d * 0.5f), new Vector3(0, top - 0.6f, -d * 0.5f), new Vector3(-w * 0.5f, y, -d * 0.5f), log);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = new Vector3(side * half, y - 0.9f, deep), b = new Vector3(0, top, deep), c = new Vector3(0, top, -deep), e = new Vector3(side * half, y - 0.9f, -deep), up = Vector3.Up * 0.75f;
                s.Quad(a, b, c, e, dark); s.Quad(e, c, b, a, dark);
                s.Quad(a + up, b + up, c + up, e + up, snow); s.Quad(e + up, c + up, b + up, a + up, snow);
                s.Quad(a, a + up, b + up, b, snow); s.Quad(b, b + up, a + up, a, snow);
                s.Quad(a, e, e + up, a + up, snow); s.Quad(a + up, e + up, e, a, snow);
            }

            s.Box(new Vector3(0, 3.35f, d * 0.5f + 0.8f), new Vector3(w + 0.6f, 0.2f, 1.6f), dark); // balcony
            s.Box(new Vector3(0, 4.1f, d * 0.5f + 1.55f), new Vector3(w + 0.6f, 0.75f, 0.12f), log);
            s.Box(new Vector3(2.6f, 9.6f, -1.5f), new Vector3(1.1f, 3.0f, 1.1f), Shape.Of(Stone, 1));
            s.Box(new Vector3(2.6f, 11.25f, -1.5f), new Vector3(1.3f, 0.4f, 1.3f), snow);
            return s.Done();
        }

        private static Mesh Church(bool lights)
        {
            var s = new Shape();
            Color wall = Shape.Of(Plaster, 1), snow = Shape.Of(White, 1), lamp = Shape.Of(Lamp, 1), roof = Shape.Of(new Color(0.20f, 0.42f, 0.38f), 1);
            if (lights)
            {
                for (int k = 0; k < 4; k++)
                {
                    for (int side = -1; side <= 1; side += 2) s.Box(new Vector3(side * 5.06f, 4.6f, -2.0f - k * 4.0f), new Vector3(0.06f, 4.2f, 1.2f), lamp);
                }

                s.Box(new Vector3(0, 13.4f, 6.06f), new Vector3(1.6f, 2.6f, 0.06f), lamp);
                s.Box(new Vector3(0, 2.2f, 6.06f), new Vector3(2.2f, 3.6f, 0.06f), lamp);
                return s.Done();
            }

            s.Box(new Vector3(0, 3.0f, -8.0f), new Vector3(10.0f, 10.0f, 18.0f), wall);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = new Vector3(side * 6.2f, 7.4f, 1.4f), b = new Vector3(0, 14.0f, 1.4f), c = new Vector3(0, 14.0f, -17.8f), e = new Vector3(side * 6.2f, 7.4f, -17.8f);
                s.Quad(a, b, c, e, snow); s.Quad(e, c, b, a, snow);
            }

            s.Tri(new Vector3(-5, 8, -17), new Vector3(0, 13.6f, -17), new Vector3(5, 8, -17), wall);
            s.Tri(new Vector3(5, 8, -17), new Vector3(0, 13.6f, -17), new Vector3(-5, 8, -17), wall);
            s.Box(new Vector3(0, 7.5f, 3.0f), new Vector3(6.0f, 19.0f, 6.0f), wall);
            s.Frustum(new Vector3(0, 17.0f, 3.0f), 7.0f, 7.0f, 0.1f, 0.1f, 15.0f, Vector3.Zero, roof);
            s.Frustum(new Vector3(0, 17.2f, 3.0f), 7.2f, 7.2f, 4.6f, 4.6f, 4.8f, Vector3.Zero, snow);
            s.Bar(new Vector3(0, 31.5f, 3.0f), new Vector3(0, 34.5f, 3.0f), 0.25f, Shape.Of(new Color(0.95f, 0.75f, 0.25f), 1));
            return s.Done();
        }

        private static Mesh Flag()
        {
            var s = new Shape();
            s.Bar(new Vector3(0, -0.5f, 0), new Vector3(0, 7.0f, 0), 0.14f, Shape.Of(new Color(0.85f, 0.87f, 0.9f), 1));
            for (int face = 0; face < 2; face++)
            {
                // A tall banner, a little bowed by the wind. White, so the instance's colour shows.
                Vector3[] l = { new Vector3(0.1f, 6.8f, 0), new Vector3(0.8f, 6.7f, 0.16f), new Vector3(1.5f, 6.8f, 0) };
                for (int k = 0; k < 2; k++)
                {
                    Vector3 a = l[k], b = l[k + 1], c = b + Vector3.Down * 4.2f, d = a + Vector3.Down * 4.2f;
                    if (face == 0) s.Quad(a, b, c, d, Colors.White); else s.Quad(d, c, b, a, Colors.White);
                }
            }

            return s.Done();
        }

        /// <summary>Someone in a thick coat and a hat, arms up now and then.</summary>
        private static Mesh Fan()
        {
            var s = new Shape();
            s.Frustum(Vector3.Zero, 0.42f, 0.36f, 0.62f, 0.42f, 1.2f, Vector3.Zero, Colors.White);
            s.Box(new Vector3(0, 1.42f, 0), new Vector3(0.32f, 0.36f, 0.32f), new Color(0.88f, 0.68f, 0.55f));
            s.Box(new Vector3(0, 1.68f, 0), new Vector3(0.38f, 0.22f, 0.38f), new Color(0.75f, 0.75f, 0.78f));
            s.Bar(new Vector3(-0.32f, 1.05f, 0), new Vector3(-0.50f, 1.75f, 0.1f), 0.14f, Colors.White);
            s.Bar(new Vector3(0.32f, 1.05f, 0), new Vector3(0.44f, 0.55f, 0.1f), 0.14f, Colors.White);
            return s.Done();
        }

        // ---- The frozen waterfall ----------------------------------------------

        /// <summary>A river stopped as it fell: ribs and columns of blue ice down a cliff at the head of the lake.</summary>
        private void Icefall()
        {
            Vector3 facing = _land.IcefallFacing, across = Vector3.Up.Cross(facing), foot = _land.Icefall;
            const int wide = 72, tall = 14;
            const float w = SnowTerrain.IcefallWide + 24.0f, h = SnowTerrain.IcefallTall;
            Vector3 P(int x, int y)
            {
                float f = y / (float)tall, u = x / (float)wide;
                // Ribs of different sizes, fuller toward the foot, stepping out over two ledges.
                float rib = Mathf.Abs(Mathf.Sin(x * 0.61f + Mathf.Sin(x * 0.23f) * 2.0f)) * 2.6f + Mathf.Abs(Mathf.Sin(x * 1.37f + 0.7f)) * 1.5f;
                float ledge = (f < 0.34f ? 6.0f : (f < 0.68f ? 3.0f : 0.0f)) + 7.0f * (1.0f - f) * (1.0f - f);
                float edge = Mathf.Clamp(Mathf.Min(u, 1.0f - u) * 5.0f, 0.0f, 1.0f);
                float top = h * (0.42f + 0.60f * Mathf.Sqrt(edge)) + 3.0f * Mathf.Sin(x * 0.4f) + 2.0f * Mathf.Sin(x * 1.1f);
                u = Mathf.Lerp(u, 0.5f, 0.16f * f); // narrower at the top
                return foot + across * ((u - 0.5f) * w) + facing * ((rib * (1.15f - 0.5f * f) + ledge) * edge - 2.0f) + Vector3.Up * (f * top - 2.0f);
            }

            SurfaceTool st = SnowScenery.BeginIce();
            for (int x = 0; x < wide; x++)
            {
                for (int y = 0; y < tall; y++)
                {
                    Vector3 a = P(x, y + 1), b = P(x + 1, y + 1), c = P(x + 1, y), d = P(x, y);
                    Vector3 n = (b - a).Cross(d - a).Normalized();
                    if (n.Dot(facing) < 0.0f) n = -n;
                    SnowScenery.IceQuad(st, a, b, c, d, n, x * 1.7f, (tall - y) * 3.6f, 0.22f + 0.3f * (y / (float)tall));
                }
            }

            CoastKit.Show(_parent, "Icefall", st, SnowScenery.IceMaterial(true));
            var faces = new List<Vector3>();
            SnowScenery.AddFace(faces, P(0, 0) + facing * 6.0f, P(0, tall) + facing * 6.0f, P(wide, tall) + facing * 6.0f, P(wide, 0) + facing * 6.0f);
            SnowScenery.AddBody(_parent, "IcefallBody", faces, TrackBuilder.WallLayer, null, 0.05f);
            for (float x = -w * 0.5f; x < w * 0.5f; x += 8.0f) _taken.Add((new Vector2(foot.X + across.X * x + facing.X * 8.0f, foot.Z + across.Z * x + facing.Z * 8.0f), 12.0f));
        }
    }

    /// <summary>A cable car from the village up over the hairpins to the ridge, its cabins going round for ever.</summary>
    public partial class CableCar : Node3D
    {
        private Vector3[] _line;
        private float _length, _at;
        private readonly List<Node3D> _cabins = new List<Node3D>();

        public static CableCar Build(TrackPath path, SnowTerrain land)
        {
            var car = new CableCar { Name = "CableCar" };
            SnowMarks s = path.Snowfields;
            int low = path.Wrap(s.Village.To - 40);
            Vector3 a = path.Points[low] - CoastKit.Flat(path.Rights[low]) * 62.0f, b = path.Points[s.Lip - 70] - CoastKit.Flat(path.Rights[s.Lip - 70]) * 48.0f;
            var points = new List<Vector3>();
            var paint = CoastKit.Begin();
            const int towers = 6;
            Vector3 along = CoastKit.Flat(b - a), across = Vector3.Up.Cross(along);
            var top = new Vector3[towers];
            for (int k = 0; k < towers; k++)
            {
                Vector3 p = a.Lerp(b, k / (float)(towers - 1));
                p.Y = land.Height(p.X, p.Z);
                top[k] = p + Vector3.Up * 24.0f;
                SnowScenery.AddBox(paint, CoastKit.Standing(p + Vector3.Down * 2.0f, along, 1.1f, 27.0f, 1.1f), new Color(0.55f, 0.60f, 0.66f));
                SnowScenery.AddBox(paint, CoastKit.Standing(top[k], along, 7.0f, 0.7f, 0.9f), new Color(0.85f, 0.16f, 0.14f));
            }

            for (int way = -1; way <= 1; way += 2)
            {
                for (int n = 0; n <= (towers - 1) * 6; n++)
                {
                    int m = way < 0 ? n : (towers - 1) * 6 - n, k = Mathf.Min(m / 6, towers - 2);
                    float f = m / 6.0f - k;
                    points.Add(top[k].Lerp(top[k + 1], f) + across * way * 3.0f + Vector3.Down * (16.0f * f * (1.0f - f) * 0.35f));
                }
            }

            points.Add(points[0]);
            car._line = points.ToArray();
            for (int k = 0; k < points.Count - 1; k++)
            {
                Vector3 p = points[k], q = points[k + 1], up = Vector3.Up * 0.12f;
                CoastKit.Quad(paint, p, p + up, q + up, q, new Color(0.15f, 0.16f, 0.2f));
                CoastKit.Quad(paint, p - across * 0.06f, p + across * 0.06f, q + across * 0.06f, q - across * 0.06f, new Color(0.15f, 0.16f, 0.2f));
                car._length += p.DistanceTo(q);
            }

            CoastKit.Show(car, "Line", paint, CoastKit.Paint());
            var cabin = new Shape();
            cabin.Bar(new Vector3(0, 0, 0), new Vector3(0, -2.4f, 0), 0.16f, Shape.Of(new Color(0.2f, 0.2f, 0.25f), 1));
            cabin.Box(new Vector3(0, -3.9f, 0), new Vector3(2.2f, 2.6f, 2.8f), Shape.Of(new Color(0.90f, 0.20f, 0.12f), 1));
            cabin.Box(new Vector3(0, -3.5f, 0), new Vector3(2.26f, 1.2f, 2.86f), Shape.Of(new Color(0.20f, 0.34f, 0.46f), 1));
            cabin.Box(new Vector3(0, -2.5f, 0), new Vector3(2.4f, 0.3f, 3.0f), Shape.Of(new Color(0.95f, 0.96f, 0.98f), 1));
            Mesh mesh = cabin.Done();
            for (int k = 0; k < 12; k++)
            {
                var node = new MeshInstance3D { Mesh = mesh, MaterialOverride = CoastKit.Paint(), CastShadow = CoastKit.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
                car.AddChild(node);
                car._cabins.Add(node);
            }

            return car;
        }

        public override void _Process(double delta)
        {
            _at = (_at + (float)delta * 5.0f) % _length;
            for (int c = 0; c < _cabins.Count; c++)
            {
                float d = (_at + c * _length / _cabins.Count) % _length;
                int k = 0;
                while (k < _line.Length - 2 && d > _line[k].DistanceTo(_line[k + 1])) d -= _line[k].DistanceTo(_line[++k]);
                Vector3 to = CoastKit.Flat(_line[k + 1] - _line[k]);
                Vector3 p = _line[k].Lerp(_line[k + 1], d / Mathf.Max(_line[k].DistanceTo(_line[k + 1]), 0.01f));
                _cabins[c].Transform = new Transform3D(new Basis(Vector3.Up.Cross(to), Vector3.Up, to), p);
            }
        }
    }
}
