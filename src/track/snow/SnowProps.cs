using Godot;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace HoverRacer
{
    /// <summary>
    /// What stands on a Snow track's mountain: spruces, rocks, the village, the stadium
    /// round the Bowl, the cable car and the frozen waterfall. The ski resort is in SnowResort. Pines and rocks near the
    /// road are solid; buildings have a fence in front.
    /// </summary>
    public partial class SnowProps
    {
        private static readonly Color White = new Color(0.93f, 0.95f, 0.99f);
        private readonly Node3D _parent;
        private readonly TrackPath _path;
        private readonly TrackPath[] _roads;
        private readonly SnowTerrain _land;
        private readonly ForestCrowd _trees = new ForestCrowd { Name = "Spruces", Square = 120.0f };
        private readonly CraftedCrowd _crowd = new CraftedCrowd { Name = "Crafted" };
        private readonly RandomNumberGenerator _random = new RandomNumberGenerator { Seed = 77 };
        private readonly StaticBody3D _solid;
        private readonly List<(Vector2 at, float room)> _taken = new List<(Vector2, float)>();

        /// <summary>What the buildings and things on this mountain are drawn with, and the people.</summary>
        internal static ShaderMaterial Crafted { get; private set; }
        private static ShaderMaterial _people;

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
            Crafted = CraftedLook.Make(true);
            _people = CraftedLook.Make(false, true);
            surfaces.Follow(Crafted);
            surfaces.Follow(_people);
            DefineTrees(surfaces);
            for (int k = 0; k < 3; k++) _crowd.Define("Rock" + k, Rock(k, true), Rock(k, false), SnowScenery.Ground, 110.0f, 520.0f, 60.0f);
            Buildings();
            Ridges();
            Pines();
            Rocks();
            _trees.Commit();
            _parent.AddChild(_trees);
            _crowd.Commit();
            _parent.AddChild(_crowd);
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

        /// <summary>A tall one, a broad one deep in snow, and a young one.</summary>
        private void DefineTrees(DetailSet surfaces)
        {
            ShaderMaterial needles = SnowTrees.SpruceMaterial(), far = ForestScenery.FarTreeMaterial();
            var wood = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.95f };
            surfaces.Follow(needles);
            void Tree(string name, float tall, float wide, float low, int whorls, int around, float snow, int seed)
            {
                _trees.Tree(name, new[] { (SnowTrees.Trunk(tall, wide * 0.085f), (Material)wood), (SnowTrees.Branches(tall, wide, low, whorls, around, snow, seed), needles) }, SnowTrees.Far(tall, wide, low, snow, seed), far, 1100.0f);
            }

            Tree("Spruce", 10.5f, 2.5f, 1.3f, 13, 8, 0.55f, 1);
            Tree("SpruceBroad", 8.8f, 2.9f, 0.9f, 11, 9, 0.85f, 2);
            Tree("SpruceYoung", 4.4f, 1.4f, 0.35f, 8, 7, 0.65f, 3);
        }

        /// <summary>
        /// A boulder: a lump cut by a few flat faces and roughened. It wears the land's own material, so it's
        /// bare rock where it's steep and white where snow can lie.
        /// </summary>
        private static Mesh Rock(int kind, bool fine)
        {
            var s = new SmoothShape();
            var random = new RandomNumberGenerator { Seed = (ulong)(kind * 7 + 3) };
            var rough = new FastNoiseLite { Seed = kind, Frequency = 0.9f };
            var cuts = new (Vector3 way, float at)[9];
            for (int k = 0; k < cuts.Length; k++) cuts[k] = (new Vector3(random.RandfRange(-1, 1), random.RandfRange(-0.4f, 1), random.RandfRange(-1, 1)).Normalized(), random.RandfRange(0.62f, 0.90f));
            s.Ball(Vector3.Zero, Vector3.One * 2.0f, fine ? 22 : 9, fine ? 14 : 6, Colors.Black, -1.0f, 1.0f, d =>
            {
                float r = 1.06f;
                foreach (var (way, at) in cuts) { float to = d.Dot(way); if (to > 0.05f) r = Mathf.Min(r, at / to); }
                return r + 0.10f * rough.GetNoise3D(d.X, d.Y, d.Z) + (fine ? 0.05f * rough.GetNoise3D(d.X * 3.1f, d.Y * 3.1f, d.Z * 3.1f) : 0.0f);
            });
            return s.Done();
        }

        private void Pines()
        {
            var noise = new FastNoiseLite { Seed = 9, Frequency = 0.012f };
            var trunks = new List<Vector3>();
            Vector2 size = _land.Max - _land.Min;
            for (int n = 0; n < 24000; n++)
            {
                Vector2 p = _land.Min + new Vector2(_random.Randf() * size.X, _random.Randf() * size.Y);
                float road = _land.FromRoad(p.X, p.Y);
                if (road < 11.0f || _land.OnLake(p.X, p.Y) > 0.02f || _land.UnderCaveSnow(p) || BesideBank(p)) continue;
                Vector3 at = Ground(p);
                float thick = noise.GetNoise2D(p.X, p.Y) + (NearPines(p) ? 0.55f : 0.0f) - Mathf.Max(at.Y - 118.0f, 0.0f) * 0.014f; // thins out higher up
                bool hill = p.DistanceTo(SnowTerrain.SkiHill) < SnowTerrain.SkiHillReach;
                if (hill) thick = 0.42f + 0.5f * noise.GetNoise2D(p.X, p.Y); // woods between the ski runs
                if (thick < 0.02f + _random.Randf() * 0.35f) continue;
                if (_land.Normal(p.X, p.Y).Y < (hill ? 0.68f : 0.80f) || !Free(p, 2.0f)) continue;
                float tall = _random.RandfRange(0.8f, 1.7f);
                bool small = _random.Randf() < 0.25f;
                var basis = Basis.Identity.Rotated(Vector3.Up, _random.Randf() * Mathf.Tau).Scaled(new Vector3(tall, tall * _random.RandfRange(0.9f, 1.25f), tall));
                float light = _random.RandfRange(0.86f, 1.04f);
                bool clear = !BehindRamp(p) && !UnderJump(p) && !_land.CrevasseFloor(at); // after the dice, so every other tree stays where it was
                if (clear) _trees.Add(small ? "SpruceYoung" : (n % 3 == 0 ? "SpruceBroad" : "Spruce"), new Transform3D(basis, at), new Color(light, light, light));
                if (road < 60.0f && !small && clear)
                {
                    // Flat faces, not Godot's cylinder: a hit on one of those could throw a car down through the snow.
                    ForestProps.Pillar(trunks, at, 0.45f * tall, -1.5f, 8.0f);
                }

                _taken.Add((p, small ? 0.6f : 1.6f));
            }

            SnowScenery.AddBody(_parent, "TrunkBody", trunks, TrackBuilder.WallLayer, null, 0.05f);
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
                if (road < 13.0f || road > 190.0f || _land.OnLake(p.X, p.Y) > 0.02f || !Free(p, 3.0f) || _land.UnderCaveSnow(p) || BesideBank(p)) continue;
                float big = _random.RandfRange(0.9f, 3.4f);
                Vector3 at = Ground(p) + Vector3.Up * big * 0.15f;
                var t = new Transform3D(Basis.Identity.Rotated(Vector3.Up, _random.Randf() * Mathf.Tau).Scaled(new Vector3(big, big * _random.RandfRange(0.6f, 1.0f), big * _random.RandfRange(0.8f, 1.3f))), at);
                _taken.Add((p, big));
                if (BehindRamp(p) || UnderJump(p) || _land.CrevasseFloor(at)) continue;
                _crowd.Add("Rock" + Mathf.Min((int)(Dice(at, 9) * 3.0f), 2), t, Colors.White);
                if (road < 60.0f) _solid.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = big * 0.85f }, Position = at });
            }
        }

        // ---- Buildings ---------------------------------------------------------

        private void Buildings()
        {
            for (int k = 0; k < 3; k++) _crowd.Define("Chalet" + k, AlpineHouses.Chalet(k, true), AlpineHouses.Chalet(k, false), Crafted, 170.0f, 800.0f, 1.0f);
            _crowd.Define("Church", AlpineHouses.Church(true), AlpineHouses.Church(false), Crafted, 280.0f, 0.0f, 1.0f);
            _crowd.Define("Flag", WinterThings.Banner(true), WinterThings.Banner(false), Crafted, 90.0f, 500.0f, 60.0f, true, 1.0f);
            _crowd.Define("Bench", WinterThings.Bench(true), WinterThings.Bench(false), Crafted, 60.0f, 260.0f, 60.0f);
            for (int k = 0; k < WinterPeople.Kinds; k++) _crowd.Define("Person" + k, WinterPeople.Person(k), WinterPeople.Person(k, false), _people, 55.0f, 280.0f, 40.0f, true, 0.6f);
            var glass = CoastKit.Begin();
            var stand = new SmoothShape();
            var faces = new List<Vector3>();
            Village(glass, faces);
            Stadium(glass, stand, faces);
            Resort(glass, faces);
            CoastKit.Show(_parent, "FenceGlass", glass, CoastKit.Outdoors(1.0f, true));
            Show("Stands", stand);
            SnowScenery.AddBody(_parent, "FenceBody", faces, TrackBuilder.WallLayer, null, 0.05f);
            _parent.AddChild(new PorchLights(_doors));
            Icefall();
            Jumps();
            _parent.AddChild(CableCar(_path, _land));
        }

        private void Show(string name, SmoothShape shape)
        {
            var node = new MeshInstance3D { Name = name, Mesh = shape.Done(), MaterialOverride = Crafted };
            _parent.AddChild(node);
            SceneryNotes.Add(node, name, null, new[] { SceneryNotes.Number("src/track/snow/SnowProps.cs", name == "Fences" ? "AddFence" : "Stadium") });
        }

        // ---- Each copy its own ------------------------------------------------------

        /// <summary>A number from 0 to 1 that belongs to a place, so the random numbers that put things where they are stay the same.</summary>
        private static float Dice(Vector3 p, int which)
        {
            float f = Mathf.Sin(p.X * 12.9898f + p.Z * 78.233f + which * 37.719f) * 43758.547f;
            return f - Mathf.Floor(f);
        }

        private static string ChaletAt(Vector3 p) => "Chalet" + Mathf.Min((int)(Dice(p, 1) * 3.0f), 2);

        private static Color Shutters(Vector3 p)
        {
            var colors = new[] { new Color(0.62f, 0.13f, 0.11f), new Color(0.16f, 0.36f, 0.26f), new Color(0.18f, 0.32f, 0.50f), new Color(0.78f, 0.62f, 0.30f), new Color(0.70f, 0.70f, 0.66f) };
            return colors[Mathf.Min((int)(Dice(p, 2) * colors.Length), colors.Length - 1)];
        }

        /// <summary>Someone standing here, facing +z. Those at the races cheer; the others mostly just stand about.</summary>
        private void Person(Transform3D at, Color coat, bool racing = false, [CallerMemberName] string by = "")
        {
            float dice = Dice(at.Origin, 4), size = Dice(at.Origin, 5);
            int[] kinds = racing ? new[] { 0, 1, 3, 0, 1, 4, 3, 5, 2 } : new[] { 2, 4, 5, 2, 3, 4, 5, 1 };
            size = size < 0.13f ? 0.66f + size : 0.93f + size * 0.14f; // a few children
            _crowd.Add("Person" + kinds[Mathf.Min((int)(dice * kinds.Length), kinds.Length - 1)], at.ScaledLocal(Vector3.One * size), coat, Dice(at.Origin, 6), by);
        }

        // ---- Snow against the walls ----------------------------------------------------

        private readonly List<Vector3> _doors = new List<Vector3>(); // where the village's houses have a lamp

        /// <summary>
        /// Snow blown up against a building all round, lying on the real land, so no wall just stops at the ground.
        /// It's lower in front of the door. `deck`: there's a deck in front, so none there.
        /// </summary>
        private void Bank(Transform3D t, float wide, float deep, bool deck = false)
        {
            SurfaceTool snow = CoastKit.Begin();
            const int around = 48, rings = 3;
            var p = new Vector3[around, rings + 1];
            for (int i = 0; i < around; i++)
            {
                float a = i * Mathf.Tau / around, c = Mathf.Cos(a), s = Mathf.Sin(a), n = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 8.0f) + Mathf.Pow(Mathf.Abs(s), 8.0f), -0.125f);
                float x = c * n * wide * 0.5f, z = s * n * deep * 0.5f;
                bool door = s > 0.0f && Mathf.Abs(x) < 2.2f;
                float lift = (0.35f + 0.75f * Dice(new Vector3(Mathf.Round(i / 4.0f), 0, t.Origin.X), 7)) * (door ? 0.15f : 1.0f) * (deck && s > 0.3f ? 0.0f : 1.0f);
                float reach = 1.1f + 1.3f * Dice(new Vector3(Mathf.Round(i / 5.0f), 1, t.Origin.Z), 8);
                var out_ = new Vector2(c * n, s * n).Normalized();
                for (int k = 0; k <= rings; k++)
                {
                    float f = k / (float)rings;
                    Vector3 q = t * new Vector3(x + out_.X * (f * reach - 0.25f), 0, z + out_.Y * (f * reach - 0.25f));
                    p[i, k] = new Vector3(q.X, _land.Height(q.X, q.Z) + lift * (1.0f - f) * (1.0f - f) - (k == rings ? 0.25f : 0.0f) + 0.02f, q.Z);
                }
            }

            void Point(int i, int k)
            {
                Vector3 n = (p[(i + 1) % around, k] - p[(i + around - 1) % around, k]).Cross(p[i, Mathf.Min(k + 1, rings)] - p[i, Mathf.Max(k - 1, 0)]).Normalized();
                snow.SetNormal(n.Y < 0.0f ? -n : n);
                snow.SetColor(Colors.Black);
                snow.AddVertex(p[i, k]);
            }

            for (int i = 0; i < around; i++)
            {
                int j = (i + 1) % around;
                for (int k = 0; k < rings; k++)
                {
                    Point(i, k); Point(j, k); Point(j, k + 1);
                    Point(i, k); Point(j, k + 1); Point(i, k + 1);
                }
            }

            _parent.AddChild(new MeshInstance3D { Name = "Bank", Mesh = snow.Commit(), MaterialOverride = SnowScenery.Ground, CastShadow = CoastKit.Off, VisibilityRangeEnd = 320.0f });
        }

        /// <summary>Chalets down both sides of the start straight, set well back behind one long fence.</summary>
        private void Village(SurfaceTool glass, List<Vector3> faces)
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

                AddFence(line, glass, faces);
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
                    _random.Randf(); // keeps what follows where it always was
                    _crowd.Add(church ? "Church" : ChaletAt(at), t, Shutters(at), Dice(at, 3));
                    if (church) { _doors.Add(t * new Vector3(0, 3.6f, 8.8f)); Bank(t * new Transform3D(Basis.Identity, new Vector3(0, 0, 3)), 6.3f, 6.3f); Bank(t * new Transform3D(Basis.Identity, new Vector3(0, 0, -8)), 10.3f, 18.3f, true); }
                    else
                    {
                        Bank(t, 11.0f, 9.0f);
                        _doors.Add(t * new Vector3(0.6f, 2.7f, 6.4f));
                        if (k % 2 == 1) _crowd.Add("Bench", new Transform3D(t.Basis.Orthonormalized(), OnLand(t * new Vector3(4.2f, 0, 8.2f))), Colors.White);
                    }

                    _taken.Add((new Vector2(at.X, at.Z), 11.0f * size));
                    if (!church && k % 2 == 0) Row(i, side, _path.HalfWidth(i) + fenceAt + 2.2f);
                }
            }

            // Flags along the last of the straight and the start.
            for (int n = length / 3; n < length; n += 9)
            {
                int i = _path.Wrap(from + n);
                for (int side = -1; side <= 1; side += 2) _crowd.Add("Flag", new Transform3D(new Basis(Vector3.Up, _random.RandfRange(-0.3f, 0.3f)), Beside(i, side * (_path.HalfWidth(i) + fenceAt + 1.4f))), Tint());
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

        /// <summary>A few people along the fence, on a low timber stand so they can see over it.</summary>
        private void Row(int i, int side, float at)
        {
            i = _path.Wrap(i);
            Vector3 along = CoastKit.Flat(_path.Tangents[i]), away = CoastKit.Flat(_path.Rights[i]) * side, middle = Beside(i, side * (at + 1.0f));
            float floor = _path.Points[i].Y + 0.42f, low = 0.0f;
            for (int n = -5; n <= 5; n += 5) { Vector3 q = OnLand(middle + along * n); floor = Mathf.Max(floor, q.Y + 0.3f); low = Mathf.Min(low, q.Y - floor); }
            var stand = new SmoothShape { At = new Transform3D(new Basis(along, Vector3.Up, along.Cross(Vector3.Up)), new Vector3(middle.X, floor, middle.Z)), Extra = new Vector2(1, 0) };
            Color plank = AlpineParts.Timber(AlpineParts.Honey, 0.9f), post = AlpineParts.Timber(AlpineParts.Brown, 0.8f);
            for (int k = 0; k < 9; k++) stand.Box(new Vector3(0, -0.05f, -1.2f + k * 0.3f), new Vector3(11.0f, 0.09f, 0.27f), plank, 0.015f);
            for (int k = -3; k <= 3; k++)
            {
                foreach (float z in new[] { -1.2f, 1.2f }) stand.Box(new Vector3(k * 1.78f, low * 0.5f - 0.4f, z), new Vector3(0.16f, -low + 0.8f, 0.16f), post);
                stand.Box(new Vector3(k * 1.78f, -0.17f, 0), new Vector3(0.12f, 0.16f, 2.6f), post);
            }

            Show("Stands", stand);
            for (int n = -4; n <= 4; n++)
            {
                if (_random.Randf() < 0.35f) continue;
                Vector3 p = Beside(i, side * (at + _random.RandfRange(0.0f, 1.8f))) + along * (n * 1.1f + _random.RandfRange(-0.3f, 0.3f));
                // Turned to the road, more or less.
                Vector3 to = (-away).Rotated(Vector3.Up, _random.Randf() * 0.8f - 0.4f);
                Person(new Transform3D(new Basis(Vector3.Up.Cross(to), Vector3.Up, to), new Vector3(p.X, floor, p.Z)), Tint(), true);
            }
        }

        /// <summary>
        /// The track's own fence: solid blue and white to 1.2 m, clear above, its top well
        /// over the road. It stands in front of what it protects, not at the road's edge.
        /// </summary>
        private void AddFence(List<Vector3> line, SurfaceTool glass, List<Vector3> faces)
        {
            var st = new SmoothShape();
            Color blue = SmoothShape.Of(0.10f, 0.42f, 0.82f, SmoothShape.Paint), white = SmoothShape.Of(0.92f, 0.94f, 0.98f, SmoothShape.Paint), steel = SmoothShape.Of(0.72f, 0.76f, 0.82f, SmoothShape.Metal);
            var lumps = new FastNoiseLite { Seed = 12, Frequency = 0.35f };
            // From the ground up: how far out from the middle and how high. A rail below, a padded board, a rail on top.
            var side = new (float out_, float up)[] { (0.26f, -1.4f), (0.26f, 0.20f), (0.20f, 0.26f), (0.225f, 0.50f), (0.225f, 0.74f), (0.20f, 0.98f), (0.27f, 1.02f), (0.27f, 1.16f), (0.20f, 1.22f), (0.0f, 1.24f) };
            for (int k = 0; k < line.Count - 1; k++)
            {
                if (k > 0 && k % 20 == 0) { Show("Fences", st); st = new SmoothShape(); } // in lengths, so what's out of view isn't drawn
                Vector3 a = line[k], b = line[k + 1], across = (b - a).Cross(Vector3.Up).Normalized();
                a.Y = Mathf.Max(a.Y, _land.Height(a.X, a.Z)); b.Y = Mathf.Max(b.Y, _land.Height(b.X, b.Z));
                float Top(Vector3 p) { int near = NearestSample(p); return Mathf.Max(p.Y, _path.Points[near].Y); }
                float ta = Top(a), tb = Top(b);
                Vector3 Lv(Vector3 p, float y) => new Vector3(p.X, y, p.Z);
                Vector3 a0 = a + Vector3.Down, b0 = b + Vector3.Down, a1 = Lv(a, ta + 1.2f), b1 = Lv(b, tb + 1.2f), a2 = Lv(a, ta + 2.8f), b2 = Lv(b, tb + 2.8f);
                Color board = k % 2 == 0 ? blue : white;
                foreach (int way in new[] { -1, 1 })
                {
                    for (int n = 0; n < side.Length - 1; n++)
                    {
                        Vector3 P(bool far, int m) { Vector3 p = Lv(far ? b : a, (far ? tb : ta) + side[m].up) + across * side[m].out_ * way; if (m == 0) p.Y = (far ? b0 : a0).Y; return p; }
                        float du = side[n + 1].up - side[n].up, dr = side[n].out_ - side[n + 1].out_;
                        st.Quad(P(false, n), P(true, n), P(true, n + 1), P(false, n + 1), across * way * Mathf.Max(du, 0.01f) + Vector3.Up * dr, n < 5 ? board : white);
                    }
                }

                // Closed at both ends of the fence.
                foreach (bool far in new[] { false, true })
                {
                    if (k != (far ? line.Count - 2 : 0)) continue;
                    Vector3 out_ = (b - a).Normalized() * (far ? 1.0f : -1.0f), end = far ? b : a;
                    float y = far ? tb : ta;
                    foreach (int way in new[] { -1, 1 })
                    {
                        for (int n = 0; n < side.Length - 1; n++)
                        {
                            Vector3 P(int m, float share) => new Vector3(end.X, m == 0 ? end.Y - 1.0f : y + side[m].up, end.Z) + across * side[m].out_ * way * share;
                            st.Quad(P(n, 0), P(n, 1), P(n + 1, 1), P(n + 1, 0), out_, n < 5 ? board : white);
                        }
                    }
                }

                // Posts, a tube along the top of the clear part, and snow heaped on the ledge between.
                st.Tube(Lv(a, a0.Y), a2 + Vector3.Up * 0.04f, 0.062f, 0.050f, 6, steel, true);
                if (k == line.Count - 2) st.Tube(Lv(b, b0.Y), b2 + Vector3.Up * 0.04f, 0.062f, 0.050f, 6, steel, true);
                st.Tube(a2, b2, 0.040f, 0.040f, 5, steel);
                st.Tube(a1.Lerp(a2, 0.5f), b1.Lerp(b2, 0.5f), 0.018f, 0.018f, 3, steel);
                CoastKit.Fade(glass, a1, b1, a2, b2, new Color(0.55f, 0.82f, 1.0f, 0.30f), new Color(0.8f, 0.97f, 1.0f, 0.08f));
                Vector3 along = b1 - a1;
                st.Grid((i, m) =>
                {
                    float t = Mathf.Pi * i / 5.0f, f = m / 4.0f;
                    Vector3 p = a1 + along * f;
                    float heap = 0.10f + 0.16f * Mathf.Abs(lumps.GetNoise2D(p.X * 2.0f, p.Z * 2.0f)) + 0.05f * Mathf.Sin(f * Mathf.Pi);
                    return p + across * Mathf.Cos(t) * (0.27f + heap * 0.15f) + Vector3.Up * (0.01f + Mathf.Sin(t) * heap);
                }, 5, 4, AlpineParts.Snow, false, _ => Vector3.Up);
                SnowScenery.AddFace(faces, a0, a2 + Vector3.Up * 0.3f, b2 + Vector3.Up * 0.3f, b0);
            }

            Show("Fences", st);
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
        private void Stadium(SurfaceTool glass, SmoothShape stand, List<Vector3> faces)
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
            AddFence(line, glass, faces);
            for (int row = 0; row < rows; row++)
            {
                float r0 = 33.0f - row * 1.9f, r1 = r0 - 1.9f, y0 = 0.6f + row * 1.15f, y1 = y0 + 1.15f;
                for (int k = 0; k < parts; k++)
                {
                    float f0 = k / (float)parts, f1 = (k + 1) / (float)parts;
                    bool aisle = k % 7 == 3;
                    Vector3 toward = P((f0 + f1) * 0.5f, 1.0f, 0.0f) - P((f0 + f1) * 0.5f, 0.0f, 0.0f);
                    Color step = aisle ? AlpineParts.Snow : AlpineParts.Timber(AlpineParts.Honey, 0.8f);
                    stand.Extra = new Vector2(1, 0); // swept clear for the crowd
                    stand.Quad(P(f0, r0, y0 - 1.15f), P(f1, r0, y0 - 1.15f), P(f1, r0, y0), P(f0, r0, y0), toward, row == 0 ? SmoothShape.Of(0.10f, 0.42f, 0.82f, SmoothShape.Paint) : step);
                    stand.Quad(P(f0, r0, y0), P(f1, r0, y0), P(f1, r1, y0), P(f0, r1, y0), Vector3.Up, aisle ? AlpineParts.Snow : AlpineParts.Timber(AlpineParts.Honey));
                    if (!aisle) stand.Bar(P(f0, r0 + 0.02f, y0 - 0.06f), P(f1, r0 + 0.02f, y0 - 0.06f), 0.10f, 0.12f, AlpineParts.Timber(AlpineParts.Brown));
                    for (int n = 0; n < 3 && !aisle; n++)
                    {
                        if (_random.Randf() < 0.16f) continue;
                        float f = Mathf.Lerp(f0, f1, (n + 0.5f + _random.RandfRange(-0.2f, 0.2f)) / 3.0f);
                        Vector3 out_ = CoastKit.Flat(P(f, 1.0f, 0.0f) - P(f, 0.0f, 0.0f));
                        Person(new Transform3D(new Basis(Vector3.Up.Cross(out_), Vector3.Up, out_), P(f, (r0 + r1) * 0.5f, y0)), Tint(), true);
                    }

                    if (row == rows - 1) foreach (Vector3 way in new[] { toward, -toward }) stand.Quad(P(f0, r1, -3.0f), P(f1, r1, -3.0f), P(f1, r1, y1 + 1.0f), P(f0, r1, y1 + 1.0f), way, AlpineParts.Timber(AlpineParts.Brown));
                }
            }

            for (int k = 0; k <= 10; k++) _crowd.Add("Flag", new Transform3D(Basis.Identity, P(k / 10.0f, 19.5f, 7.0f)), Tint());
            for (float r = 0.0f; r <= 40.0f; r += 8.0f)
            {
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Mathf.Tau / 12.0f;
                    _taken.Add((new Vector2(centre.X + Mathf.Cos(a) * r, centre.Z + Mathf.Sin(a) * r), 6.0f));
                }
            }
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

}
