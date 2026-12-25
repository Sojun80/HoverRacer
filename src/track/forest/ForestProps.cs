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
        private readonly List<Vector3> _solid = new List<Vector3>();
        private readonly CameraTrunks _trunks = new CameraTrunks { Name = "CameraTrunks" };
        private readonly CameraTrunks.Outline _giant = ForestTrees.Outline(GiantRadius, 75.0f, GiantRadius * Foot), _tree = ForestTrees.Outline(TreeRadius, 55.0f, TreeSolid), _maple = ForestTrees.Outline(0.28f, 15.0f, 1.0f);
        private readonly Dictionary<(int, int), List<(Vector2 at, float room)>> _taken = new Dictionary<(int, int), List<(Vector2, float)>>();

        public ForestProps(Node3D parent, TrackPath path, ForestTerrain land, List<List<Vector2>> bare)
        {
            _parent = parent;
            _path = path;
            _land = land;
            _bare = bare;
        }

        public void Place(DetailSet surfaces)
        {
            ShaderMaterial bark = ForestScenery.BarkMaterial(), far = ForestScenery.FarTreeMaterial();
            ShaderMaterial needles = ForestScenery.LeafMaterial(new Color(0.045f, 0.105f, 0.022f), false), light = ForestScenery.LeafMaterial(new Color(0.06f, 0.125f, 0.022f), false);
            ShaderMaterial maple = ForestScenery.LeafMaterial(new Color(0.42f, 0.25f, 0.025f), false), fern = ForestScenery.LeafMaterial(new Color(0.075f, 0.17f, 0.025f), true);
            surfaces.Follow(bark);
            void Tree(string name, float radius, float tall, float solid, float reach, float low, int seed, int round, int boughs, int sprays, float spray, int stubs, Material leaves, Color green)
            {
                List<ForestTrees.Bough> branches = ForestTrees.Boughs(boughs, radius, tall, reach, low, seed);
                _crowd.Tree(name, new[] { (ForestTrees.Trunk(radius, tall, solid, seed, round, branches, stubs), (Material)bark), (ForestTrees.Crown(branches, sprays, spray, seed), leaves) }, ForestTrees.Far(radius, tall, solid, reach, low, green, seed), far);
            }

            for (int k = 0; k < 2; k++) Tree("Giant" + k, GiantRadius, 75.0f, GiantRadius * Foot, 12.5f, 31.0f, k * 3 + 1, 44, 66, 5, 2.9f, 7, needles, new Color(0.034f, 0.075f, 0.018f));
            Tree("Tree", TreeRadius, 55.0f, TreeSolid, 6.8f, 17.0f, 2, 14, 44, 4, 1.9f, 4, light, new Color(0.045f, 0.09f, 0.018f));
            Tree("Maple", 0.28f, 15.0f, 1.0f, 5.4f, 4.2f, 5, 7, 26, 5, 0.95f, 0, maple, new Color(0.30f, 0.18f, 0.02f));
            _crowd.Small("Fern", Fern(), fern, 0.125f, 2.0f, 190.0f, true);
            _crowd.Small("Beam", Beam(), ForestScenery.BeamMaterial(), 0.125f, 0.625f, 420.0f, false);
            LoneGiants();
            Sawmill();
            Trees();
            Undergrowth();
            _crowd.Commit();
            _parent.AddChild(_crowd);
            SnowScenery.AddBody(_parent, "Solid", _solid, TrackBuilder.WallLayer, null, 0.05f);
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

        private bool Bare(Vector2 p) { return ForestTerrain.InPatch(_bare, p.X, p.Y); }

        private Vector2 Anywhere() { return _land.Min + new Vector2(_random.Randf(), _random.Randf()) * (_land.Max - _land.Min); }

        /// <summary>
        /// The solid part of a trunk, as flat faces like the fence's. Not a CylinderShape3D: the physics engine
        /// put a car's hit on one at the cylinder's far end, metres above or below the car, and that threw the car through the ground.
        /// </summary>
        internal static void Pillar(List<Vector3> faces, Vector3 at, float radius, float low = -3.0f, float high = 16.0f)
        {
            int round = radius < 1.0f ? 6 : 14;
            for (int k = 0; k < round; k++)
            {
                Vector3 a = at + new Vector3(Mathf.Cos(Mathf.Tau * k / round), 0.0f, Mathf.Sin(Mathf.Tau * k / round)) * radius;
                Vector3 b = at + new Vector3(Mathf.Cos(Mathf.Tau * (k + 1) / round), 0.0f, Mathf.Sin(Mathf.Tau * (k + 1) / round)) * radius;
                Vector3 down = Vector3.Up * low, up = Vector3.Up * high;
                SnowScenery.AddFace(faces, a + down, a + up, b + up, b + down);
                faces.Add(a + up); faces.Add(b + up); faces.Add(at + up);
            }
        }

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
                Pillar(_solid, at, giant.Radius * Foot);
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
                if (!small && into < 25.0f) Pillar(_solid, at, giant ? GiantRadius * Foot * size : TreeSolid * size);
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
