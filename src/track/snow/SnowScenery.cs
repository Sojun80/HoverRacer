using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The winter mountain round a TrackPath with Snow set. This part is what you
    /// drive on and between: the snow beside the road, road edges, barriers, the ice
    /// runs, the cave and the signs. The land is in SnowTerrain, everything that
    /// stands on it in SnowProps, light and shaders in SnowLook.
    /// </summary>
    public static partial class SnowScenery
    {
        // The same colours mean the same things as on the other tracks.
        private static readonly Color White = new Color(0.95f, 0.96f, 0.98f);
        private static readonly Color EdgeColor = new Color(0.10f, 0.42f, 0.82f);
        private static readonly Color CornerColor = new Color(1.0f, 0.55f, 0.03f);
        private static readonly Color BrakeColor = new Color(0.90f, 0.08f, 0.07f);
        private static readonly Color AlternateColor = new Color(0.02f, 0.66f, 0.30f);
        private static readonly Color Timber = new Color(0.36f, 0.24f, 0.16f);
        private const float BarrierHeight = 2.8f, BarrierSolid = 1.2f;
        private const int Stretch = 60; // samples of road to a mesh

        /// <summary>The land of the snow track built last (for tools that check the ground).</summary>
        public static SnowTerrain CurrentLand { get; private set; }
        internal static ShaderMaterial Ground => _ground;

        public static void Build(Node3D root, TrackPath path, DetailSet surfaces)
        {
            var snow = new Node3D { Name = "Snow" };
            root.AddChild(snow);
            TrackPath[] roads = path.Branch != null ? new[] { path, path.Branch } : new[] { path };
            var land = new SnowTerrain(path, roads);
            CurrentLand = land;
            var bounds = new SnowBounds(path, roads, land);
            path.Crevasse = land.InCrevasse;
            path.OutOfBounds = bounds.Outside;
            path.Wander = bounds.Between;
            ShaderMaterial ground = LandMaterial();
            surfaces.Follow(ground);
            _ground = ground;
            foreach (TrackPath road in roads) OpenEdges(path, road);

            land.AddTo(snow, ground);
            var beside = new List<Transform3D>(); // the snowmen by the plow piles
            AddVerges(snow, roads, land, ground, beside);
            AddOpenGround(snow, roads, land);
            var props = new SnowProps(snow, path, roads, land);
            props.Place(surfaces);

            StandardMaterial3D painted = CoastKit.Paint(), lit = CoastKit.Glow();
            Material clear = CoastKit.Outdoors(1.0f, true);
            ShaderMaterial ice = IceMaterial(true), caveIce = IceMaterial(true, true);
            surfaces.Follow(ice);
            surfaces.Follow(caveIce);
            var solid = CoastKit.Begin();
            foreach (TrackPath road in roads)
            {
                for (int from = 0; from < road.Segments; from += Stretch)
                {
                    int to = Mathf.Min(from + Stretch, road.Segments);
                    SurfaceTool paint = CoastKit.Begin(), glow = CoastKit.Begin(), glass = CoastKit.Begin(), run = BeginIce();
                    AddEdges(path, road, from, to, paint);
                    AddBarriers(road, from, to, paint, glass, glow);
                    SurfaceTool caveRun = BeginIce();
                    for (int i = from; i < to; i++) AddRun(road, i, i + 1, InCave(path, road, i) ? caveRun : run, glow);
                    CoastKit.Show(snow, "Furniture", paint, painted);
                    CoastKit.Show(snow, "Lights", glow, lit);
                    CoastKit.Show(snow, "Glass", glass, clear);
                    CoastKit.Show(snow, "IceRun", run, ice);
                    CoastKit.Show(snow, "CaveRun", caveRun, caveIce);
                }
            }

            SnowDrifts.Add(snow, roads);
            AddBarrierBody(snow, roads);
            foreach (TrackPath road in roads) WallRamps.Add(snow, road, land, ground, BarrierHeight);
            AddPoles(snow, roads);
            AddCrevasseEdges(snow, path, land);
            if (path.Branch != null) AddCave(snow, path, land, solid, lit);
            AddSigns(snow, path, solid, lit);
            CornerArrows.Add(snow, path);
            CoastKit.Show(snow, "Boards", _boards, lit);
            snow.AddChild(new MeshInstance3D { Name = "Masts", Mesh = _masts.Done(), MaterialOverride = SnowProps.Crafted });
            CoastKit.Show(snow, "Structures", solid, painted, true);
            snow.AddChild(new Snowfall { Name = "Snowfall" });
            if (path.Snowfields.Snowmen != null) snow.AddChild(new Snowmen(path, beside, path.Snowfields.Snowmen));
        }

        private static float Wall(TrackPath path, int i, int side) { return side < 0 ? path.LeftWalls[path.Wrap(i)] : path.RightWalls[path.Wrap(i)]; }

        /// <summary>True where an alternate route is still entirely on the main road, so it has no surface of its own.</summary>
        private static bool Trimmed(TrackPath path, int i)
        {
            int j = path.Wrap(i + 1);
            return path.LeftEdge[i] + path.HalfWidth(i) < 0.05f && path.LeftEdge[j] + path.HalfWidth(j) < 0.05f;
        }

        private static bool InCave(TrackPath main, TrackPath path, int i) { return path != main && i >= main.Snowfields.CaveFrom && i < main.Snowfields.CaveTo; }

        // ---- Barriers -----------------------------------------------------

        private const int ForkKeep = 20; // samples of barrier kept where the routes part or meet

        /// <summary>
        /// The road is open by default: leave it and you're in the snow. Barriers stand only
        /// on the outside of the sharp hairpins, where the two routes part and meet, and
        /// leading into the cave.
        /// </summary>
        private static void OpenEdges(TrackPath main, TrackPath path)
        {
            for (int i = 0; i < path.Count; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    List<float> walls = side < 0 ? path.LeftWalls : path.RightWalls;
                    if (walls[i] < 0.0f) continue; // the other route joins here, or it is an ice run
                    if (path.BankBeside(i, side) != null) { walls[i] = 0.0f; continue; }
                    bool keep = false;
                    foreach (TrackCorner c in path.Corners) keep |= path.WallSharpTurns && c.Braking && side == -c.Direction && i >= c.From - 15 && i <= c.To + 10;
                    if (main.Branch != null)
                    {
                        int split = path == main ? main.SplitMain : main.SplitBranch, meet = path == main ? main.MeetMain : main.MeetBranch;
                        bool facing = side == (path == main ? 1 : -1);
                        keep |= facing && ((i >= split + (main.ForkSigns ? ForkSigns.BackAt : 0) && i < split + ForkKeep) || (!main.OpenMeet && i > meet - ForkKeep && i <= meet));
                        keep |= path != main && path.WallTunnelEntries && i >= split && i < main.Snowfields.CaveFrom; // into the cave
                        keep &= !(facing && main.ForkSigns && i < split + ForkSigns.BackAt); // the divider is the wall there: a barrier would lie in the very same place
                    }

                    walls[i] = keep ? BarrierHeight : 0.0f;
                }
            }
        }

        private static void AddBarriers(TrackPath path, int from, int to, SurfaceTool paint, SurfaceTool glass, SurfaceTool glow)
        {
            for (int i = from; i < to; i++)
            {
                int j = path.Wrap(i + 1);
                for (int side = -1; side <= 1; side += 2)
                {
                    float hi = Wall(path, i, side), hj = Wall(path, j, side);
                    if (hi <= 0.0f || hj <= 0.0f || Trimmed(path, i)) continue;
                    bool corner = path.Corners.Exists(c => c.Braking && side == -c.Direction && i >= c.From - 15 && i <= c.To + 10);
                    Color line = corner ? BrakeColor : EdgeColor;
                    float wi = path.HalfWidth(i), wj = path.HalfWidth(j);
                    Vector3 P(int k, float w, float outward, float up) => CoastKit.Beside(path, k, side * (w + outward), up);
                    Color block = (i / 2) % 2 == 0 ? line : White;
                    CoastKit.Quad(paint, P(i, wi, 0, -0.4f), P(i, wi, 0, BarrierSolid), P(j, wj, 0, BarrierSolid), P(j, wj, 0, -0.4f), block);
                    CoastKit.Quad(paint, P(i, wi, 0.5f, -2.5f), P(i, wi, 0.5f, BarrierSolid), P(j, wj, 0.5f, BarrierSolid), P(j, wj, 0.5f, -2.5f), White);
                    CoastKit.Quad(paint, P(i, wi, 0, BarrierSolid), P(i, wi, 0.5f, BarrierSolid), P(j, wj, 0.5f, BarrierSolid), P(j, wj, 0, BarrierSolid), White);
                    CoastKit.Fade(glass, P(i, wi, 0.2f, BarrierSolid), P(j, wj, 0.2f, BarrierSolid), P(i, wi, 0.2f, BarrierHeight), P(j, wj, 0.2f, BarrierHeight), new Color(line, 0.55f), new Color(0.8f, 0.95f, 1.0f, 0.10f));
                    if (corner && i % 5 == 0) AddArrow(path, i, side, path.Corners.Find(c => c.Braking && i >= c.From - 15 && i <= c.To + 10).Direction, 2.0f, glow);
                }
            }
        }

        /// <summary>A board with two chevrons on it, on the outside of a corner.</summary>
        private static void AddArrow(TrackPath path, int i, int side, int direction, float up, SurfaceTool glow)
        {
            Vector3 on = CoastKit.Beside(path, i, side * (path.HalfWidth(i) - 0.15f), up), rise = path.Ups[i], along = path.Tangents[i];
            Vector3 toward = -path.Rights[i] * side * 0.06f;
            const float w = 2.8f, h = 1.15f;
            CoastKit.Quad(glow, on - along * w - rise * h, on - along * w + rise * h, on + along * w + rise * h, on + along * w - rise * h, BrakeColor);
            for (int n = 0; n < 2; n++)
            {
                Vector3 tip = on + toward + along * (n * 2.3f + 0.1f), back = along * -1.1f, thick = along * -0.95f;
                foreach (float s in new[] { 1.0f, -1.0f }) CoastKit.Quad(glow, tip, tip + back + rise * s * (h - 0.2f), tip + back + thick + rise * s * (h - 0.2f), tip + thick, White);
            }
        }

        /// <summary>Below each barrier, solid down to the snow, so nothing slips in under it.</summary>
        private static void AddBarrierBody(Node3D snow, TrackPath[] roads)
        {
            var faces = new List<Vector3>();
            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Segments; i++)
                {
                    int j = road.Wrap(i + 1);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (Wall(road, i, side) <= 0.0f || Wall(road, j, side) <= 0.0f) continue;
                        Vector3 a = CoastKit.Beside(road, i, side * road.HalfWidth(i), 0.3f), b = CoastKit.Beside(road, j, side * road.HalfWidth(j), 0.3f);
                        AddFace(faces, a, b, b + Vector3.Down * 8.0f, a + Vector3.Down * 8.0f);
                    }
                }
            }

            AddBody(snow, "Skirts", faces, TrackBuilder.WallLayer, null, 0.05f);
        }

        // ---- Snow to drive on ---------------------------------------------

        private const float VergeMin = 16.0f, VergeMax = 30.0f;
        private const int Across = 6;

        /// <summary>
        /// Snow from the edge of the road (or the top of an ice run's wall) out to the land:
        /// nothing to drop off, and a way back on.
        /// </summary>
        private static void AddVerges(Node3D snow, TrackPath[] roads, SnowTerrain land, Material ground, List<Transform3D> snowmen)
        {
            var faces = new List<Vector3>();
            foreach (TrackPath path in roads)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var rows = new Vector3[path.Count][];
                    for (int k = 0; k < path.Count; k++) rows[k] = VergeRow(roads, path, k, side, land);
                    var banks = PlowSnow(roads[0], path, side, rows, snowmen);
                    for (int from = 0; from < path.Segments; from += Stretch)
                    {
                        SurfaceTool st = CoastKit.Begin();
                        for (int i = from; i < Mathf.Min(from + Stretch, path.Segments); i++)
                        {
                            int j = path.Wrap(i + 1);
                            if (rows[i] == null || rows[j] == null || (path.Gap[i] && path.Gap[j]) || Beyond(roads, path, i, side)) continue;
                            int start = 0;
                            if (banks.TryGetValue(i, out var bank))
                            {
                                AddBankStrip(st, faces, bank, i, land);
                                start = BankSpans;
                            }

                            for (int n = start; n < Across; n++)
                            {
                                Vector3 a = rows[i][n], b = rows[i][n + 1], c = rows[j][n + 1], d = rows[j][n];
                                AddFace(faces, a, b, c, d);
                                Vector3 Facing(Vector3[] row, int m) => (row[Mathf.Min(m + 1, Across)] - row[Mathf.Max(m - 1, 0)]).Cross(path.Tangents[i] * side).Normalized();
                                float lake = land.OnLake(b.X, b.Z);
                                foreach (var (p, row, m) in new[] { (a, rows[i], n), (b, rows[i], n + 1), (c, rows[j], n + 1), (a, rows[i], n), (c, rows[j], n + 1), (d, rows[j], n) })
                                {
                                    Vector3 up = Facing(row, m);
                                    st.SetNormal(up.Y < 0.0f ? -up : up);
                                    st.SetColor(new Color(lake, 0.0f, 0.0f));
                                    st.AddVertex(p);
                                }
                            }
                        }

                        CoastKit.Show(snow, "Verge", st, ground);
                    }
                }
            }

            AddBody(snow, "VergeBody", faces, TrackBuilder.RoadLayer, TrackBuilder.OffRoadGroup, 0.15f);
        }

        /// <summary>Between the two routes right where they part: the barriers' wedge closes that, no snow needed.</summary>
        private static bool Beyond(TrackPath[] roads, TrackPath path, int i, int side)
        {
            return Trimmed(path, i);
        }

        private static Vector3[] VergeRow(TrackPath[] roads, TrackPath path, int k, int side, SnowTerrain land)
        {
            SnowMarks marks = roads[0].Snowfields;
            bool run = path.HasTube(k);
            if (!run && Wall(path, k, side) != 0.0f)
            {
                // Under a barrier too, so the snow meets its foot; nothing where the other route joins.
                if (Wall(path, k, side) < 0.0f) return null;
            }

            if (path != roads[0] && k > marks.CaveFrom + 1 && k < marks.CaveTo - 1) return null; // in the cave the ice is all there is
            Vector3 right = CoastKit.Flat(path.Rights[k]) * side;
            Vector3 start;
            float top = 0.0f, flat = 0.0f;
            if (run)
            {
                float reach0 = path.Tubes[k].Reach(side);
                start = path.TubePoint(k, side * reach0);
                Vector2 lip = path.Tubes[k].At(side * reach0);
                top = lip.Y;
                // The wall leans back over the road past upright: the bank starts behind it.
                float wide = path.Tubes[k].HalfWidth(side);
                flat = wide - Mathf.Abs(lip.X) + 1.3f * Mathf.Clamp(top, 0.0f, 1.0f);
            }
            else
            {
                start = path.Points[k] + path.Rights[k] * side * path.HalfWidth(k) - path.Ups[k] * 0.05f;
            }

            float H(float d) { Vector3 q = start + right * d; return land.Height(q.X, q.Z); }
            float reach = VergeMin;
            float drop = start.Y - H(reach);
            if (path.BankBeside(k, side) is SideBank bank) reach = bank.Width; // banked up level with the road, and long enough to be gentle
            else if (drop > 3.0f) reach = Mathf.Min(VergeMax, Mathf.Max(VergeMin, drop * (run ? 0.9f : 1.3f)));
            reach = RoomFor(roads, path, k, start, right, reach, start.Y - drop);
            var row = new Vector3[Across + 1];
            row[0] = start;
            float footY = H(reach) + 0.12f;
            for (int n = 1; n <= Across; n++)
            {
                float d, y;
                if (n == 1)
                {
                    d = Mathf.Max(flat, run ? 0.4f : reach / Across);
                    y = Mathf.Lerp(start.Y, footY, run ? 0.0f : Mathf.SmoothStep(0.0f, 1.0f, 1.0f / Across));
                }
                else
                {
                    float first = Mathf.Max(flat, run ? 0.4f : reach / Across);
                    d = Mathf.Lerp(first, Mathf.Max(reach, first + 1.0f), (n - 1) / (float)(Across - 1));
                    y = Mathf.Lerp(start.Y, footY, Mathf.SmoothStep(0.0f, 1.0f, d / Mathf.Max(reach, first + 1.0f)));
                }

                Vector3 q = start + right * d;
                row[n] = new Vector3(q.X, Mathf.Max(y, land.Height(q.X, q.Z) + 0.12f), q.Z);
            }

            return row;
        }

        /// <summary>How far a bank may run out before it would lie on another piece of road.</summary>
        private static float RoomFor(TrackPath[] roads, TrackPath path, int k, Vector3 start, Vector3 right, float reach, float foot)
        {
            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Count; i += 2)
                {
                    if (road == path && Mathf.Abs(path.Wrap(i - k + path.Count / 2) - path.Count / 2) < 30) continue;
                    Vector3 q = road.Points[i];
                    if (q.Y < foot - 6.0f && q.Y < start.Y - 9.0f) continue;
                    if (road != path && road == roads[1 % roads.Length] && i >= roads[0].Snowfields.CaveFrom && i <= roads[0].Snowfields.CaveTo) continue;
                    if (Mathf.Abs(q.Y - start.Y) > 30.0f) continue;
                    var to = new Vector3(q.X - start.X, 0.0f, q.Z - start.Z);
                    float ahead = to.Dot(right);
                    if (ahead <= 0.0f || ahead > reach + road.HalfWidth(i) || (to - right * ahead).Length() > 3.0f) continue;
                    reach = Mathf.Min(reach, Mathf.Max(ahead - road.HalfWidth(i) - 0.5f, 0.6f));
                }
            }

            return reach;
        }

        private static void AddOpenGround(Node3D snow, TrackPath[] roads, SnowTerrain land)
        {
            // Road samples by 16 m square, to keep the ground out from under the road itself.
            var cells = new Dictionary<(int, int), List<(Vector3 p, float half)>>();
            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Count; i++)
                {
                    if (road.Gap[i]) continue;
                    var key = (Mathf.FloorToInt(road.Points[i].X / 16.0f), Mathf.FloorToInt(road.Points[i].Z / 16.0f));
                    if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<(Vector3, float)>();
                    list.Add((road.Points[i], road.HalfWidth(i)));
                }
            }

            bool ClearOfRoad(Vector3 c)
            {
                int cx = Mathf.FloorToInt(c.X / 16.0f), cz = Mathf.FloorToInt(c.Z / 16.0f);
                for (int x = cx - 2; x <= cx + 2; x++)
                {
                    for (int z = cz - 2; z <= cz + 2; z++)
                    {
                        if (!cells.TryGetValue((x, z), out var list)) continue;
                        foreach (var (p, half) in list)
                        {
                            if (new Vector2(c.X - p.X, c.Z - p.Z).Length() < half + 1.0f && c.Y > p.Y - 3.5f && c.Y < p.Y + 3.0f) return false;
                        }
                    }
                }

                return true;
            }

            AddBody(snow, "OpenGround", land.DrivableFaces(130.0f, ClearOfRoad), TrackBuilder.RoadLayer, TrackBuilder.OffRoadGroup, 0.15f);
        }

        internal static void AddFace(List<Vector3> faces, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            faces.Add(a); faces.Add(b); faces.Add(c);
            faces.Add(a); faces.Add(c); faces.Add(d);
        }

        internal static void AddBody(Node3D parent, string name, List<Vector3> faces, uint layer, string group, float friction)
        {
            if (faces.Count == 0) return;
            var body = new StaticBody3D { Name = name, CollisionLayer = layer, CollisionMask = 0, PhysicsMaterialOverride = new PhysicsMaterial { Friction = friction, Bounce = 0.0f } };
            if (group != null) body.AddToGroup(group);
            var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
            shape.SetFaces(faces.ToArray());
            body.AddChild(new CollisionShape3D { Shape = shape });
            parent.AddChild(body);
        }

        // ---- Road edges -----------------------------------------------------

        internal const float CurbHeight = 0.22f;

        internal static bool HasCurb(TrackPath main, TrackPath path, int i, int side)
        {
            // None beside the divider of a fork: two of them would run into each other at its nose.
            if (main.ForkSigns && main.Branch != null && side == (path == main ? 1 : -1))
            {
                int split = path == main ? main.SplitMain : main.SplitBranch;
                if (i >= split - 2 && i < split + ForkSigns.BackAt) return false;
            }

            int j = path.Wrap(i + 1);
            return !path.HasTube(i) && !path.HasTube(j) && !path.Gap[i] && !path.Gap[j] && !Trimmed(path, i)
                && Wall(path, i, side) >= 0 && Wall(path, j, side) >= 0;
        }

        private static void AddEdges(TrackPath main, TrackPath path, int from, int to, SurfaceTool paint)
        {
            Color plain = path == main ? EdgeColor : AlternateColor;
            for (int i = from; i < to; i++)
            {
                int j = path.Wrap(i + 1);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (!HasCurb(main, path, i, side)) continue;
                    // A broken strip along the edge: orange on the outside of a bend, blue elsewhere.
                    Color line = plain;
                    foreach (TrackCorner c in path.Corners)
                    {
                        if (i >= c.From - 15 && i <= c.To && side == -c.Direction) line = c.Braking ? BrakeColor : CornerColor;
                    }

                    // Roll the stripe over an elliptical crown. Both sides use outward
                    // normals so the paint catches the lanterns continuously around the bend.
                    Color stripe = (i / 2) % 2 == 0 ? line : White;
                    const int steps = 12;
                    void Vertex(int k, int n)
                    {
                        float angle = Mathf.Pi * Mathf.Min(n, steps) / steps;
                        float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                        Vector3 normal = path.Ups[k] * (0.5f * y) - path.Rights[k] * (side * CurbHeight * x);
                        paint.SetNormal(normal.Normalized());
                        paint.SetColor(stripe.Darkened(0.34f * (1 - y) * (1 - y)));
                        paint.AddVertex(CoastKit.Beside(path, k, side * (path.HalfWidth(k) - 0.5f - 0.5f * x), n > steps ? -0.06f : CurbHeight * y));
                    }
                    int first = side < 0 ? i : j, last = side < 0 ? j : i;
                    for (int n = 0; n <= steps; n++)
                    {
                        Vertex(first, n);
                        Vertex(first, n + 1);
                        Vertex(last, n + 1);
                        Vertex(first, n);
                        Vertex(last, n + 1);
                        Vertex(last, n);
                    }
                }
            }
        }

        /// <summary>Snow poles along both edges, as on a mountain road: thin, orange, nothing to hit.</summary>
        private static void AddPoles(Node3D snow, TrackPath[] roads)
        {
            var kit = new CraftedCrowd { Name = "Poles" };
            kit.Define("Pole", WinterThings.Pole(true), WinterThings.Pole(false), SnowProps.Crafted, 70.0f, 420.0f, 80.0f, false);
            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Segments; i += 8)
                {
                    if (road.HasTube(i) || road.Gap[i] || Trimmed(road, i)) continue;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (Wall(road, i, side) != 0.0f) continue;
                        kit.Add("Pole", new Transform3D(Basis.Identity, CoastKit.Beside(road, i, side * (road.HalfWidth(i) + 0.7f), 0.0f)), Colors.White);
                    }
                }
            }

            kit.Commit();
            snow.AddChild(kit);
        }

        /// <summary>Blue ice faces below both edges of the road at the jump, and red paint at the lip.</summary>
        private static void AddCrevasseEdges(Node3D snow, TrackPath path, SnowTerrain land)
        {
            SnowMarks s = path.Snowfields;
            SurfaceTool face = BeginIce();
            foreach (var (at, way) in new[] { (s.Lip, 1.0f), (s.Land, -1.0f) })
            {
                float half = path.HalfWidth(at) + 26.0f;
                Vector3 along = CoastKit.Flat(path.Tangents[at]) * way;
                for (int n = 0; n < 12; n++)
                {
                    Vector3 Edge(int k)
                    {
                        float x = Mathf.Lerp(-half, half, k / 12.0f), road = path.HalfWidth(at);
                        Vector3 p = path.Points[at] + path.Rights[at] * Mathf.Clamp(x, -road, road);
                        Vector3 q = p + CoastKit.Flat(path.Rights[at]) * (x - Mathf.Clamp(x, -road, road));
                        if (Mathf.Abs(x) > road) q.Y = Mathf.Lerp(q.Y, Mathf.Max(land.Height((q - along * 9.0f).X, (q - along * 9.0f).Z), q.Y - 4.0f), (Mathf.Abs(x) - road) / 26.0f);
                        return q;
                    }

                    Vector3 a = Edge(n), b = Edge(n + 1);
                    Vector3 Down(Vector3 p, int k, float deep) => p - along * (1.5f + 1.5f * ((k * 7) % 3)) * deep / 16.0f + Vector3.Down * deep;
                    IceQuad(face, a, b, Down(b, n + 1, 16.0f), Down(a, n, 16.0f), along, n * 5.0f, 0.0f, 0.6f);
                    IceQuad(face, Down(a, n, 16.0f), Down(b, n + 1, 16.0f), Down(b, n + 1, 52.0f), Down(a, n, 52.0f), along, n * 5.0f, 16.0f, 0.25f);
                }
            }

            ShaderMaterial ice = IceMaterial(true);
            CoastKit.Show(snow, "Crevasse", face, ice);
        }

        // ---- Signs ------------------------------------------------------------

        private static SmoothShape _masts; // what holds the boards up
        private static SurfaceTool _boards; // lit from inside, so they read in the shade too

        private static void AddSigns(Node3D snow, TrackPath path, SurfaceTool paint, Material lit)
        {
            _boards = CoastKit.Begin();
            _masts = new SmoothShape();
            AddGantry(snow, path, 3, 9.0f, EdgeColor, path.Name.ToUpperInvariant(), paint);
            foreach (int turnIn in path.BrakeBoards)
            {
                for (int n = 2; n >= 1; n--)
                {
                    int i = path.Wrap(turnIn - (int)(n * 50 / TrackPath.Step));
                    AddGantry(snow, path, i, 7.5f, BrakeColor, $"BRAKE  {n * 50}", paint);
                }
            }

            SnowMarks s = path.Snowfields;
            if (s.Land > s.Lip) AddGantry(snow, path, s.Lip - 42, 8.5f, BrakeColor, $"JUMP   {path.Ledges[0].ClearSpeed}+", paint);
            int into = FirstTube(path, s.Land), bowl = FirstTube(path, s.Stadium.From - 40);
            AddGantry(snow, path, into - 1, 9.0f, new Color(0.05f, 0.62f, 0.85f), "THE CHUTE", paint);
            AddGantry(snow, path, bowl - 1, 9.0f, new Color(0.05f, 0.62f, 0.85f), "THE BOWL", paint);
            if (path.Branch == null) return;
            AddGantry(snow, path, path.BranchFrom - 26, 8.5f, AlternateColor, "ALTERNATE ROUTE  >", paint);
            int at = path.Wrap(path.SplitMain - 16);
            float half = path.HalfWidth(at) + 0.8f, middle = half - path.Branch.HalfWidth(0) * 2.0f, right = half;
            // The alternate route already swings out here, so the post on that side stands beyond its far edge, not in its lane.
            for (int i = 0; i <= path.SplitBranch; i++)
            {
                Vector3 edge = path.Branch.Points[i] + path.Branch.Rights[i] * path.Branch.HalfWidth(i) - path.Points[at];
                if (Mathf.Abs(edge.Dot(path.Tangents[at])) < 2.0f) right = Mathf.Max(right, edge.Dot(path.Rights[at]) + 1.2f);
            }

            AddBoard(snow, path, at, -half, middle - 0.2f, 8.5f, EdgeColor, "FROZEN LAKE", paint);
            AddBoard(snow, path, at, middle + 0.2f, right, 8.5f, AlternateColor, "ICE CAVE", paint);
            AddPost(path, at, -half, 11.0f);
            AddPost(path, at, right, 11.0f);

            if (path.ForkSigns) ForkSigns.Add(snow, path, EdgeColor, AlternateColor);
            SurfaceTool glow = CoastKit.Begin();
            for (int end = path.ForkSigns ? 1 : 0; end < 2; end++)
            {
                if (end == 1 && path.OpenMeet) continue;
                (Vector3 tip, Vector3 main, Vector3 side, Vector3 up, float _) = path.Nose(end == 0);
                foreach (Vector3 to in new[] { main, side })
                {
                    for (int n = 0; n < 4; n++)
                    {
                        Vector3 a = tip.Lerp(to, n / 4.0f), b = tip.Lerp(to, (n + 1) / 4.0f);
                        CoastKit.Quad(glow, a, a + up * 2.4f, b + up * 2.4f, b, n % 2 == 0 ? (end == 0 ? BrakeColor : EdgeColor) : White);
                    }
                }

                CoastKit.Triangle(paint, tip + up * 2.4f, main + up * 2.4f, side + up * 2.4f, White, White, White);
            }

            CoastKit.Show(snow, "Wedges", glow, lit);
        }

        private static int FirstTube(TrackPath path, int from)
        {
            int i = from;
            while (i < path.Count - 1 && !path.HasTube(i)) i++;
            return i;
        }

        private static void AddGantry(Node3D snow, TrackPath path, int i, float height, Color color, string text, SurfaceTool paint)
        {
            i = path.Wrap(i);
            float half = path.HalfWidth(i) + 1.2f;
            AddPost(path, i, -half, height + 2.8f);
            AddPost(path, i, half, height + 2.8f);
            AddBoard(snow, path, i, -half, half, height, color, text, paint);
        }

        /// <summary>A lattice mast: four tubes with braces between them, on a concrete foot with snow round it.</summary>
        private static void AddPost(TrackPath path, int i, float x, float height)
        {
            Color steel = SmoothShape.Of(0.86f, 0.89f, 0.94f, SmoothShape.Metal);
            _masts.At = path.SpawnTransform(i, 0.0f) * new Transform3D(Basis.Identity, new Vector3(x, 0.0f, 0.0f));
            const float half = 0.24f;
            Vector3 Leg(int k, float y) => new Vector3(k is 0 or 3 ? -half : half, y, k < 2 ? -half : half);
            for (int k = 0; k < 4; k++)
            {
                _masts.Tube(Leg(k, -2.0f), Leg(k, height), 0.050f, 0.045f, 6, steel);
                int n = 0;
                for (float y = 0.3f; y + 0.8f <= height; y += 0.8f, n++)
                {
                    _masts.Tube(Leg(k, y), Leg((k + 1) % 4, y), 0.024f, 0.024f, 3, steel);
                    _masts.Tube(Leg(n % 2 == 0 ? k : (k + 1) % 4, y), Leg(n % 2 == 0 ? (k + 1) % 4 : k, y + 0.8f), 0.024f, 0.024f, 3, steel);
                }
            }

            _masts.Box(new Vector3(0, -0.9f, 0), new Vector3(0.72f, 2.3f, 0.72f), SmoothShape.Of(0.55f, 0.55f, 0.57f, SmoothShape.Plaster), 0.04f);
            _masts.Box(new Vector3(0, height + 0.05f, 0), new Vector3(0.66f, 0.12f, 0.66f), steel);
            _masts.Ball(new Vector3(0, height + 0.08f, 0), new Vector3(0.74f, 0.44f, 0.74f), 8, 3, AlpineParts.Snow, 0.0f, 1.0f);
        }

        private static void AddBoard(Node3D snow, TrackPath path, int i, float from, float to, float height, Color color, string text, SurfaceTool paint)
        {
            Transform3D t = path.SpawnTransform(i, 0.0f);
            float middle = (from + to) * 0.5f, size = Mathf.Min(1.75f, (to - from) * 1.25f / text.Length);
            AddBox(_boards, t * CoastKit.Box(new Vector3(middle, height + 1.4f, 0.0f), new Vector3(to - from, 2.8f, 0.5f)), color);
            // A steel frame round it and snow along the top.
            Color steel = SmoothShape.Of(0.86f, 0.89f, 0.94f, SmoothShape.Metal);
            float wide = to - from;
            _masts.At = t * new Transform3D(Basis.Identity, new Vector3(middle, height, 0.0f));
            foreach (float y in new[] { -0.04f, 2.84f }) _masts.Box(new Vector3(0, y, 0), new Vector3(wide + 0.2f, 0.16f, 0.72f), steel, 0.03f);
            for (int side = -1; side <= 1; side += 2) _masts.Box(new Vector3(side * (wide * 0.5f + 0.02f), 1.4f, 0), new Vector3(0.14f, 2.9f, 0.66f), steel, 0.03f);
            int heaps = Mathf.Max(1, Mathf.RoundToInt(wide / 2.6f));
            for (int k = 0; k < heaps; k++) _masts.Ball(new Vector3(((k + 0.5f) / heaps - 0.5f) * wide, 2.88f, 0), new Vector3(wide / heaps * 1.25f, 0.70f + 0.18f * (k * 7 % 3), 1.02f), 12, 3, AlpineParts.Snow, 0.0f, 1.0f);
            snow.AddChild(new Label3D
            {
                Text = text, FontSize = 128, PixelSize = size / 96.0f, OutlineSize = 0, Shaded = false, DoubleSided = false, Modulate = White,
                Transform = t * new Transform3D(Basis.Identity, new Vector3(middle, height + 1.4f, 0.3f)),
            });
        }

        /// <summary>A unit box, moved, turned and stretched by t.</summary>
        internal static void AddBox(SurfaceTool st, Transform3D t, Color color)
        {
            Vector3 P(float x, float y, float z) => t * new Vector3(x * 0.5f, y * 0.5f, z * 0.5f);
            CoastKit.Quad(st, P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1), color);
            CoastKit.Quad(st, P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), P(-1, -1, -1), color);
            CoastKit.Quad(st, P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1), color);
            CoastKit.Quad(st, P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), P(1, -1, -1), color);
            CoastKit.Quad(st, P(-1, 1, 1), P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), color);
            CoastKit.Quad(st, P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), color);
        }
    }
}
