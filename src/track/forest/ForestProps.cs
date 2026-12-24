using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// What stands in the forest: giant redwoods, smaller trees, ferns, sunbeams, the lone
    /// giants in the corner cuts and the sawmill. Everything but the lone giants and the ferns
    /// is behind the fence.
    /// </summary>
    public class ForestProps
    {
        private const float GiantRadius = 3.1f, Foot = 1.7f; // Foot: how much wider a giant's solid part is than its radius
        private const float TreeRadius = 1.1f, TreeSolid = 1.6f;
        private const float Bin = 24.0f;

        private readonly Node3D _parent;
        private readonly TrackPath _path;
        private readonly ForestTerrain _land;
        private readonly List<List<Vector2>> _bare; // patches with no fence round them, where nothing grows
        private readonly ForestCrowd _crowd = new ForestCrowd { Name = "Trees" };
        private readonly RandomNumberGenerator _random = new RandomNumberGenerator { Seed = 5 };
        private readonly StaticBody3D _solid;
        private readonly CameraTrunks _trunks = new CameraTrunks { Name = "CameraTrunks" };
        private readonly CameraTrunks.Outline _giant = Outline(GiantRadius, 75.0f, GiantRadius * Foot), _tree = Outline(TreeRadius, 55.0f, TreeSolid), _maple = Outline(0.28f, 15.0f, 1.0f);
        private readonly Dictionary<(int, int), List<(Vector2 at, float room)>> _taken = new Dictionary<(int, int), List<(Vector2, float)>>();

        public ForestProps(Node3D parent, TrackPath path, ForestTerrain land, List<List<Vector2>> bare)
        {
            _parent = parent;
            _path = path;
            _land = land;
            _bare = bare;
            _solid = new StaticBody3D { Name = "Solid", CollisionLayer = TrackBuilder.WallLayer, CollisionMask = 0, PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.05f, Bounce = 0.0f } };
        }

        public void Place(DetailSet surfaces)
        {
            ShaderMaterial bark = ForestScenery.BarkMaterial(), far = ForestScenery.FarTreeMaterial();
            ShaderMaterial needles = ForestScenery.LeafMaterial(new Color(0.045f, 0.105f, 0.022f), false), light = ForestScenery.LeafMaterial(new Color(0.06f, 0.125f, 0.022f), false);
            ShaderMaterial maple = ForestScenery.LeafMaterial(new Color(0.42f, 0.25f, 0.025f), false), fern = ForestScenery.LeafMaterial(new Color(0.075f, 0.17f, 0.025f), true);
            surfaces.Follow(bark);
            for (int k = 0; k < 2; k++) _crowd.Tree("Giant" + k, new[] { (Trunk(GiantRadius, 75.0f, GiantRadius * Foot, k * 3 + 1, 22), (Material)bark), (Crown(230, 13.0f, 34.0f, 76.0f, k + 4, 3.3f), needles) }, FarTree(GiantRadius, 75.0f, 11.5f, 32.0f, new Color(0.034f, 0.075f, 0.018f), k), far);
            _crowd.Tree("Tree", new[] { (Trunk(TreeRadius, 55.0f, TreeSolid, 2, 12), (Material)bark), (Crown(110, 6.5f, 20.0f, 56.0f, 7, 2.2f), light) }, FarTree(1.1f, 55.0f, 6.0f, 18.0f, new Color(0.045f, 0.09f, 0.018f), 3), far);
            _crowd.Tree("Maple", new[] { (Trunk(0.28f, 15.0f, 1.0f, 5, 6), (Material)bark), (Crown(100, 5.5f, 5.0f, 15.0f, 9, 1.05f), maple) }, FarTree(0.28f, 15.0f, 4.6f, 4.0f, new Color(0.30f, 0.18f, 0.02f), 5), far);
            _crowd.Small("Fern", Fern(), fern, 0.125f, 2.0f, 190.0f, true);
            _crowd.Small("Beam", Beam(), ForestScenery.BeamMaterial(), 0.125f, 0.625f, 420.0f, false);
            LoneGiants();
            Sawmill();
            Trees();
            Undergrowth();
            _crowd.Commit();
            _parent.AddChild(_crowd);
            _parent.AddChild(_solid);
            _parent.AddChild(_trunks);
        }

        private Vector3 Ground(Vector2 p) { return new Vector3(p.X, _land.Height(p.X, p.Y), p.Y); }

        private void Take(Vector2 p, float room)
        {
            var key = (Mathf.FloorToInt(p.X / Bin), Mathf.FloorToInt(p.Y / Bin));
            if (!_taken.TryGetValue(key, out var list)) _taken[key] = list = new List<(Vector2, float)>();
            list.Add((p, room));
        }

        private bool Free(Vector2 p, float room)
        {
            int x = Mathf.FloorToInt(p.X / Bin), z = Mathf.FloorToInt(p.Y / Bin);
            for (int i = x - 1; i <= x + 1; i++)
            {
                for (int k = z - 1; k <= z + 1; k++)
                {
                    if (!_taken.TryGetValue((i, k), out var list)) continue;
                    foreach (var t in list) if (t.at.DistanceTo(p) < t.room + room) return false;
                }
            }

            return true;
        }

        /// <summary>True where a tree this wide would grow into the High Walk.</summary>
        private bool NearDeck(Vector2 p, float room)
        {
            TrackPath walk = _path.Branch;
            if (walk == null) return false;
            for (int i = 0; i < walk.Count; i += 3)
            {
                if (p.DistanceSquaredTo(new Vector2(walk.Points[i].X, walk.Points[i].Z)) < (walk.HalfWidth(i) + room) * (walk.HalfWidth(i) + room)) return true;
            }

            return false;
        }

        private bool Bare(Vector2 p)
        {
            foreach (List<Vector2> patch in _bare)
            {
                if (p.DistanceTo(patch[0]) < 90.0f && Geometry2D.IsPointInPolygon(p, patch.ToArray())) return true;
            }

            return false;
        }

        private Vector2 Anywhere() { return _land.Min + new Vector2(_random.Randf(), _random.Randf()) * (_land.Max - _land.Min); }

        private void Pillar(Vector3 at, float radius) { _solid.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = radius, Height = 14.0f }, Position = at + Vector3.Up * 5.0f }); }

        // ---- Trees ----------------------------------------------------------------

        /// <summary>The giants in the corner cuts: see GiantsInCuts and FenceGiants in ForestMarks.</summary>
        private void LoneGiants()
        {
            if (!_path.Woods.GiantsInCuts) return;
            var faces = new List<Vector3>();
            SurfaceTool st = CoastKit.Begin();
            foreach (ForestGiant giant in _path.Woods.Giants)
            {
                Vector3 at = ForestTerrain.GiantAt(_path, giant);
                at.Y = _land.Height(at);
                float size = giant.Radius / GiantRadius;
                var stands = new Transform3D(Basis.Identity.Rotated(Vector3.Up, _random.Randf() * Mathf.Tau).Scaled(Vector3.One * size), at);
                _crowd.Add("Giant0", stands, Colors.White);
                _trunks.Add(stands, _giant);
                Pillar(at, giant.Radius * Foot);
                Take(new Vector2(at.X, at.Z), 12.0f);
                if (!_path.Woods.FenceGiants) continue;
                const int round = 14;
                Vector2 Ring(int k) => new Vector2(at.X, at.Z) + Vector2.FromAngle(Mathf.Tau * k / round) * (giant.Radius * Foot + 2.5f);
                for (int k = 0; k < round; k++) ForestScenery.FencePiece(st, faces, _land, Ring(k), Ring(k + 1), k);
            }

            CoastKit.Show(_parent, "GiantFences", st, CoastKit.Paint());
            SnowScenery.AddBody(_parent, "GiantFenceBody", faces, TrackBuilder.WallLayer, null, 0.05f);
        }

        private void Trees()
        {
            for (int n = 0; n < 70000; n++)
            {
                Vector2 p = Anywhere();
                bool giant = n < 12000, small = n >= 45000; // the biggest first
                float road = _land.FromRoad(p.X, p.Y), into = _land.IntoForest(p.X, p.Y);
                if (road > 190.0f || into < (giant ? 7.5f : (small ? 2.5f : 4.0f))) continue;
                if (small ? into > 22.0f || _random.Randf() < 0.72f : !giant && _random.Randf() < 0.55f) continue;
                if (!Free(p, giant ? 5.5f : (small ? 2.0f : 2.5f)) || NearDeck(p, giant ? 13.5f : (small ? 6.0f : 8.5f)) || Bare(p)) continue;
                Vector3 at = Ground(p);
                if (at.Y < _land.RoadHeight(p.X, p.Y) - 14.0f) continue; // down in the gully
                float size = _random.RandfRange(0.8f, 1.25f), shade = _random.RandfRange(0.75f, 1.15f);
                Basis turn = Basis.Identity.Rotated(Vector3.Up, _random.Randf() * Mathf.Tau).Scaled(new Vector3(size, size * _random.RandfRange(0.9f, 1.1f), size));
                _crowd.Add(giant ? "Giant" + n % 2 : (small ? "Maple" : "Tree"), new Transform3D(turn, at), new Color(shade, shade, shade));
                Take(p, giant ? 6.0f : (small ? 2.0f : 3.0f));
                if (into < 25.0f) _trunks.Add(new Transform3D(turn, at), giant ? _giant : (small ? _maple : _tree));
                if (!small && into < 25.0f) Pillar(at, giant ? GiantRadius * Foot * size : TreeSolid * size);
            }
        }

        private void Undergrowth()
        {
            for (int n = 0; n < 90000; n++)
            {
                Vector2 p = Anywhere();
                float road = _land.FromRoad(p.X, p.Y);
                if (road < 2.2f || road > 48.0f || p.DistanceTo(new Vector2(_land.Pond.X, _land.Pond.Z)) < ForestTerrain.PondReach + 5.0f) continue;
                if (road < 12.0f && _random.Randf() < 0.45f) continue;
                Vector3 at = Ground(p);
                // Beside the road the verge lies a little above the land.
                float size = _random.RandfRange(0.7f, 1.5f), shade = _random.RandfRange(0.7f, 1.2f);
                _crowd.Add("Fern", new Transform3D(Basis.Identity.Rotated(Vector3.Up, _random.Randf() * Mathf.Tau).Scaled(Vector3.One * size), at + Vector3.Up * (road < 8.0f ? 0.35f : 0.0f)), new Color(shade, shade, shade));
            }

            for (int i = 0; i < _path.Count; i += 9)
            {
                if (i > _path.Woods.LogFrom - 25 && i < _path.Woods.LogTo + 25) continue; // none inside the log
                float side = (_random.Randf() < 0.5f ? -1.0f : 1.0f) * (_path.HalfWidth(i) + _random.RandfRange(-4.0f, 13.0f));
                _crowd.Add("Beam", new Transform3D(Basis.Identity.Scaled(new Vector3(_random.RandfRange(3.0f, 8.0f), 1.0f, 1.0f)), CoastKit.Beside(_path, i, side, -1.0f)), Colors.White);
            }
        }

        private static float[] Heights(float tall) => new[] { -3.0f, 0.0f, 1.0f, 2.5f, 5.0f, 9.0f, 18.0f, tall * 0.55f, tall };
        private static float Round(float radius, float tall, float y) => radius * (1.0f - 0.72f * y / tall) * (1.0f + 0.95f * Mathf.Exp(-y / (radius * 0.75f)));
        private static float Fluting(float y) => 0.13f * (0.35f + Mathf.Exp(-y / 9.0f));

        /// <summary>Draws the widest roots in, so none reaches past the part a car bumps into.</summary>
        private static float Within(float solid, float r)
        {
            float from = solid * 0.7f, room = solid - from;
            return r <= from ? r : from + room * (1.0f - Mathf.Exp(-(r - from) / room));
        }

        /// <summary>How far a trunk's bark reaches at most, for the camera to keep out of.</summary>
        private static CameraTrunks.Outline Outline(float radius, float tall, float solid)
        {
            float[] heights = Heights(tall);
            return new CameraTrunks.Outline(heights, System.Array.ConvertAll(heights, h => Within(solid, Round(radius, tall, Mathf.Max(h, 0.0f)) * (1.0f + 1.6f * Fluting(Mathf.Max(h, 0.0f))))));
        }

        /// <summary>A fluted trunk that flares out at its foot, with the bark's own coordinates.</summary>
        private static Mesh Trunk(float radius, float tall, float solid, int seed, int round)
        {
            float[] heights = Heights(tall);
            Vector3 P(int j, int k)
            {
                float y = Mathf.Max(heights[j], 0.0f), t = Mathf.Tau * (k % round) / round;
                float r = Within(solid, Round(radius, tall, y) * (1.0f + Fluting(y) * (Mathf.Sin(t * 7.0f + seed) + 0.6f * Mathf.Sin(t * 11.0f + seed * 2.1f))));
                return new Vector3(Mathf.Cos(t) * r, heights[j], Mathf.Sin(t) * r);
            }

            var st = CoastKit.Begin();
            for (int j = 0; j < heights.Length - 1; j++)
            {
                for (int k = 0; k < round; k++)
                {
                    foreach (var (a, b) in new[] { (0, 0), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1) })
                    {
                        Vector3 n = (P(j + a, k + b + 1) - P(j + a, k + b + round - 1)).Cross(P(Mathf.Min(j + a + 1, heights.Length - 1), k + b) - P(Mathf.Max(j + a - 1, 0), k + b)).Normalized();
                        Vector3 p = P(j + a, k + b);
                        st.SetNormal(n.Dot(new Vector3(p.X, 0.0f, p.Z)) < 0.0f ? -n : n);
                        st.SetUV(new Vector2((k + b) / (float)round * Mathf.Round(radius * 5.0f + 1.0f), heights[j + a]));
                        st.SetColor(Colors.White);
                        st.AddVertex(p);
                    }
                }
            }

            st.GenerateTangents();
            return st.Commit();
        }

        /// <summary>Sprays of needles round the upper part of a trunk, each a flat card.</summary>
        private static Mesh Crown(int count, float reach, float low, float high, int seed, float size)
        {
            var random = new RandomNumberGenerator { Seed = (ulong)seed };
            var st = CoastKit.Begin();
            for (int i = 0; i < count; i++)
            {
                float f = random.Randf(), t = random.Randf() * Mathf.Tau, d = reach * (1.0f - 0.75f * f) * Mathf.Sqrt(random.Randf()), s = size * random.RandfRange(0.7f, 1.3f);
                var c = new Vector3(Mathf.Cos(t) * d, Mathf.Lerp(low, high, f) - d * 0.35f, Mathf.Sin(t) * d);
                Vector3 o = new Vector3(Mathf.Cos(t), -0.35f, Mathf.Sin(t)).Normalized(), x = o.Cross(Vector3.Up).Normalized().Rotated(o, random.RandfRange(-0.6f, 0.6f)) * 0.7f;
                Vector3 normal = (Vector3.Up * 1.2f + new Vector3(Mathf.Cos(t), 0.0f, Mathf.Sin(t))).Normalized();
                float shade = random.RandfRange(0.75f, 1.1f);
                foreach (var (u, v) in new[] { (0, 0), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1) })
                {
                    st.SetNormal(normal);
                    st.SetUV(new Vector2(u, v));
                    st.SetColor(new Color(shade, shade, shade));
                    st.AddVertex(c + o * s * (v * 2 - 1) + x * s * (u * 2 - 1));
                }
            }

            return st.Commit();
        }

        /// <summary>The simple version: a plain trunk and drooping tiers of needles. Slightly slimmer, so its shadow stays off the full one.</summary>
        private static Mesh FarTree(float radius, float tall, float reach, float low, Color green, int seed)
        {
            var random = new RandomNumberGenerator { Seed = (ulong)seed + 30 };
            var st = CoastKit.Begin();
            var bark = new Color(0.16f, 0.06f, 0.028f, 0.0f);
            const int round = 6, tiers = 7;
            (float y, float r)[] rings = { (-3.0f, 1.6f), (1.0f, 1.45f), (6.0f, 0.95f), (tall * 0.5f, 0.6f), (tall * 0.96f, 0.2f) };
            for (int j = 0; j < rings.Length - 1; j++)
            {
                for (int k = 0; k < round; k++)
                {
                    foreach (var (a, b) in new[] { (0, 0), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1) })
                    {
                        float t = Mathf.Tau * (k + b) / round;
                        var n = new Vector3(Mathf.Cos(t), 0.0f, Mathf.Sin(t));
                        st.SetNormal(n);
                        st.SetColor(bark);
                        st.AddVertex(n * radius * rings[j + a].r * 0.92f + Vector3.Up * rings[j + a].y);
                    }
                }
            }

            for (int tier = 0; tier < tiers; tier++)
            {
                float f = tier / (float)tiers, y = Mathf.Lerp(low, tall, f), step = (tall - low) / tiers, r = reach * (1.0f - 0.75f * f);
                Vector3 Rim(int k)
                {
                    float t = Mathf.Tau * k / 9.0f + tier;
                    return new Vector3(Mathf.Cos(t) * r, y - r * 0.35f, Mathf.Sin(t) * r) * new Vector3(k % 2 == 0 ? 1.0f : 0.55f, 1.0f, k % 2 == 0 ? 1.0f : 0.55f);
                }

                for (int k = 0; k < 9; k++)
                {
                    float shade = random.RandfRange(0.7f, 1.2f);
                    foreach (Vector3 p in new[] { new Vector3(0.0f, y + step * 1.25f, 0.0f), Rim(k), Rim(k == 8 ? 0 : k + 1) })
                    {
                        st.SetNormal((Vector3.Up * 1.2f + new Vector3(p.X, 0.0f, p.Z).Normalized()).Normalized());
                        st.SetColor(new Color(green.R * shade, green.G * shade, green.B * shade, 1.0f));
                        st.AddVertex(p);
                    }
                }
            }

            return st.Commit();
        }

        private static Mesh Fern()
        {
            var st = CoastKit.Begin();
            float[] wide = { 0.10f, 0.34f, 0.28f, 0.02f };
            for (int k = 0; k < 8; k++)
            {
                float t = Mathf.Tau * k / 8.0f + (k % 2) * 0.2f;
                var o = new Vector3(Mathf.Cos(t), 0.0f, Mathf.Sin(t));
                Vector3 x = o.Cross(Vector3.Up);
                Vector3[] line = { Vector3.Zero, o * 0.55f + Vector3.Up * 0.75f, o * 1.2f + Vector3.Up * 0.85f, o * 1.75f + Vector3.Up * 0.45f };
                for (int j = 0; j < 3; j++)
                {
                    foreach (var (a, b) in new[] { (0, -1), (1, -1), (1, 1), (0, -1), (1, 1), (0, 1) })
                    {
                        float shade = 0.6f + 0.2f * (j + a);
                        st.SetNormal((Vector3.Up + o * 0.4f).Normalized());
                        st.SetUV(new Vector2(b * 0.5f + 0.5f, (j + a) / 3.0f));
                        st.SetColor(new Color(shade, shade, shade));
                        st.AddVertex(line[j + a] + x * wide[j + a] * b);
                    }
                }
            }

            return st.Commit();
        }

        /// <summary>A strip 1 m wide and 62 m long that its shader stands up toward the sun.</summary>
        private static Mesh Beam()
        {
            var st = CoastKit.Begin();
            foreach (var (u, v) in new[] { (0, 0), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1) })
            {
                st.SetNormal(Vector3.Up);
                st.SetUV(new Vector2(u, v));
                st.AddVertex(new Vector3(u - 0.5f, v * 62.0f, 0.0f));
            }

            ArrayMesh mesh = st.Commit();
            mesh.CustomAabb = new Aabb(new Vector3(-10.0f, -5.0f, -50.0f), new Vector3(20.0f, 70.0f, 100.0f)); // wherever the shader puts it
            return mesh;
        }

        // ---- The sawmill ------------------------------------------------------------

        /// <summary>Sheds, stacks of planks and piles of trunks behind the fence along the start straight.</summary>
        private void Sawmill()
        {
            var shape = new Shape();
            Color wall = Shape.Of(new Color(0.50f, 0.24f, 0.16f), 1.0f), roof = Shape.Of(new Color(0.30f, 0.31f, 0.32f), 1.0f), dark = Shape.Of(ForestScenery.Dark, 1.0f), pale = Shape.Of(new Color(0.78f, 0.60f, 0.40f), 1.0f), bark = Shape.Of(new Color(0.42f, 0.22f, 0.14f), 1.0f);
            var (from, to) = _path.Woods.Mill;
            int n = _path.Wrap(to - from), step = 0;
            for (int k = 6; k < n - 6; k += 13, step++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int i = _path.Wrap(from + k), kind = (step + (side > 0 ? 2 : 0)) % 4;
                    Vector3 right = CoastKit.Flat(_path.Rights[i]) * side, along = CoastKit.Flat(_path.Tangents[i]);
                    float reach = kind == 0 ? 9.0f : 6.0f, off = _path.HalfWidth(i) + 12.0f;
                    while (off < 70.0f && _land.IntoForest((_path.Points[i] + right * off).X, (_path.Points[i] + right * off).Z) < 2.5f + reach) off += 1.0f;
                    Vector3 at = _path.Points[i] + right * off;
                    at.Y = _land.Height(at);
                    if (!Free(new Vector2(at.X, at.Z), reach + 1.0f)) continue;
                    Take(new Vector2(at.X, at.Z), 14.0f);
                    // x along the road, z away from it.
                    shape.At = new Transform3D(new Basis(along, Vector3.Up, along.Cross(Vector3.Up)), at);
                    if (kind == 0) Shed(shape, 22.0f, 9.0f, 15.0f, wall, roof, dark);
                    else if (kind == 1) Pile(shape, bark, pale);
                    else if (kind == 2) Planks(shape, pale, dark);
                    else Shed(shape, 11.0f, 5.0f, 8.0f, Shape.Of(ForestScenery.Timber, 1.0f), roof, dark);
                }
            }

            shape.At = Transform3D.Identity;
            _parent.AddChild(new MeshInstance3D { Name = "Sawmill", Mesh = shape.Done(), MaterialOverride = CoastKit.Paint() });
        }

        private static void Shed(Shape s, float wide, float high, float deep, Color wall, Color roof, Color dark)
        {
            s.Box(new Vector3(0.0f, high * 0.5f - 3.0f, 0.0f), new Vector3(wide, high + 6.0f, deep), wall);
            foreach (float z in new[] { -1.0f, 1.0f })
            {
                s.Box(new Vector3(0.0f, high * 0.36f, z * deep * 0.5f), new Vector3(wide * 0.4f, high * 0.72f, 0.3f), dark); // doors, front and back
                Vector3 eave = new Vector3(0.0f, high - 0.6f, z * (deep * 0.5f + 1.2f)), ridge = new Vector3(0.0f, high + deep * 0.33f, 0.0f), end = Vector3.Right * (wide * 0.5f + 1.0f);
                s.Quad(eave - end, eave + end, ridge + end, ridge - end, roof);
            }

            foreach (float x in new[] { -0.5f, 0.5f }) s.Tri(new Vector3(x * wide, high, -deep * 0.5f), new Vector3(x * wide, high, deep * 0.5f), new Vector3(x * wide, high + deep * 0.33f, 0.0f), wall);
        }

        /// <summary>Trunks waiting to be sawn, stacked like pipes.</summary>
        private static void Pile(Shape s, Color bark, Color cut)
        {
            const float r = 1.1f;
            for (int row = 0; row < 4; row++)
            {
                for (int k = 0; k < 5 - row; k++)
                {
                    var c = new Vector3(0.0f, r * 0.6f + row * r * 1.72f, (k - (4 - row) * 0.5f) * r * 2.0f);
                    s.Tube(c + Vector3.Left * 7.5f, c + Vector3.Right * 7.5f, r, r * 0.92f, 9, bark);
                    foreach (float x in new[] { -7.5f, 7.5f }) s.Tube(c + Vector3.Right * x, c + Vector3.Right * x * 1.004f, r, 0.0f, 9, cut);
                }
            }
        }

        private static void Planks(Shape s, Color pale, Color dark)
        {
            for (int k = 0; k < 3; k++)
            {
                float x = (k - 1) * 5.2f, high = 2.2f + k % 2 * 1.4f;
                s.Box(new Vector3(x, -0.6f, 0.0f), new Vector3(4.2f, 1.8f, 5.0f), dark);
                for (float y = 0.4f; y < high; y += 0.55f) s.Box(new Vector3(x, y, 0.0f), new Vector3(4.6f, 0.42f, 6.0f), pale);
            }
        }
    }
}
