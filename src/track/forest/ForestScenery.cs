using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Builds everything round a Forest track: the ground beside the road, the few barriers,
    /// the timber fence in front of the trees, the hollow log, the High Walk's stilts, the
    /// creek, the gully and the signs. ForestProps adds the trees and the sawmill.
    /// </summary>
    public static partial class ForestScenery
    {
        private const float BarrierSolid = 1.3f, BarrierHeight = 2.4f;
        private const int Stretch = 60;      // samples of road per mesh
        private const int ForkKeep = 20;     // samples of barrier kept where the routes part or meet
        private const int MeetKeep = 7;      // the same on the creek road where they meet: a slanted fence leads in to it (AddFunnels)
        private const int LogLead = 14;      // samples of barrier leading into the log
        private const int LogLeadRight = 6;  // fewer on the right, to keep the cut across the bend before it open
        private const float LogInner = 10.2f, LogOuter = 11.4f, LogUp = 4.6f, LogWall = 9.0f;

        internal static readonly Color Timber = new Color(0.46f, 0.31f, 0.20f), Dark = new Color(0.27f, 0.17f, 0.11f), Pale = new Color(0.66f, 0.50f, 0.34f);
        private static readonly Color White = new Color(0.94f, 0.92f, 0.86f), BrakeColor = new Color(0.96f, 0.42f, 0.08f), CornerColor = new Color(0.98f, 0.74f, 0.12f);
        private static readonly Color MainColor = new Color(0.12f, 0.32f, 0.20f), WalkColor = new Color(0.05f, 0.72f, 0.36f);

        public static void Build(Node3D root, TrackPath path, DetailSet surfaces)
        {
            var forest = new Node3D { Name = "Forest" };
            root.AddChild(forest);
            TrackPath[] roads = path.Branch != null ? new[] { path, path.Branch } : new[] { path };
            var land = new ForestTerrain(path, roads);
            ShaderMaterial ground = LandMaterial();
            surfaces.Follow(ground);
            foreach (TrackPath road in roads) OpenEdges(path, road);

            land.AddTo(forest, ground);
            AddVerges(forest, path, roads, land, ground);
            AddOpenGround(forest, path, roads, land);

            StandardMaterial3D paint = CoastKit.Paint(), lit = CoastKit.Glow();
            var fences = land.Edges();
            AddFences(forest, fences.Fences, land, paint);
            path.OutOfPlay = new ForestFenceLine(land, fences.Fences, fences.Small).Behind;
            foreach (TrackPath road in roads)
            {
                for (int from = 0; from < road.Segments; from += Stretch)
                {
                    int to = Mathf.Min(from + Stretch, road.Segments);
                    SurfaceTool wood = CoastKit.Begin(), glow = CoastKit.Begin();
                    AddBarriers(road, from, to, wood, glow);
                    AddEdgePosts(path, road, from, to, wood, glow);
                    CoastKit.Show(forest, "Barriers", wood, paint, true);
                    CoastKit.Show(forest, "Markers", glow, lit);
                }
            }

            AddSkirts(forest, roads);
            AddFunnels(forest, path, land, paint);
            AddLog(forest, path, land, paint, surfaces);
            AddWater(forest, path, roads, land, surfaces);
            AddGully(forest, path, land, paint);
            if (path.Branch != null) AddDeck(forest, path, land, paint);
            AddSigns(forest, path, paint, lit);
            new ForestProps(forest, path, land, fences.Small).Place(surfaces);
        }

        private static float Wall(TrackPath path, int i, int side) { return side < 0 ? path.LeftWalls[path.Wrap(i)] : path.RightWalls[path.Wrap(i)]; }

        /// <summary>True where an alternate route is still entirely on the main road, so it has no surface of its own.</summary>
        private static bool Trimmed(TrackPath path, int i)
        {
            int j = path.Wrap(i + 1);
            return path.LeftEdge[i] + path.HalfWidth(i) < 0.05f && path.LeftEdge[j] + path.HalfWidth(j) < 0.05f;
        }

        // ---- Barriers -------------------------------------------------------

        /// <summary>
        /// The road is open by default. Barriers stand only on the outside of the braking
        /// corners, where the two routes part and meet, and leading into the log.
        /// </summary>
        private static void OpenEdges(TrackPath main, TrackPath path)
        {
            for (int i = 0; i < path.Count; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    List<float> walls = side < 0 ? path.LeftWalls : path.RightWalls;
                    if (walls[i] < 0.0f) continue; // the other route joins here
                    bool keep = Braking(path, i, side) != null;
                    keep |= path == main && i >= main.Woods.LogFrom - (side < 0 ? LogLead : LogLeadRight) && i <= main.Woods.LogFrom + 1;
                    if (main.Branch != null)
                    {
                        int split = path == main ? main.SplitMain : main.SplitBranch, meet = path == main ? main.MeetMain : main.MeetBranch;
                        keep |= side == (path == main ? 1 : -1) && ((i >= split && i < split + ForkKeep) || (i > meet - (path == main ? MeetKeep : ForkKeep) && i <= meet));
                    }

                    walls[i] = keep ? BarrierHeight : 0.0f;
                }
            }
        }

        /// <summary>The braking corner whose outside this is, if any.</summary>
        private static TrackCorner? Braking(TrackPath path, int i, int side)
        {
            foreach (TrackCorner c in path.Corners)
            {
                if (c.Braking && side == -c.Direction && i >= c.From - 15 && i <= c.To + 10) return c;
            }

            return null;
        }

        /// <summary>Timber barriers: planks with a painted cap, and an open rail on top.</summary>
        private static void AddBarriers(TrackPath path, int from, int to, SurfaceTool wood, SurfaceTool glow)
        {
            for (int i = from; i < to; i++)
            {
                int j = path.Wrap(i + 1);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (Wall(path, i, side) <= 0.0f || Wall(path, j, side) <= 0.0f || Trimmed(path, i)) continue;
                    TrackCorner? corner = Braking(path, i, side);
                    float wi = path.HalfWidth(i), wj = path.HalfWidth(j), shade = 0.85f + 0.25f * ((i * 7) % 5) / 4.0f;
                    Vector3 P(int k, float w, float outward, float up) => CoastKit.Beside(path, k, side * (w + outward), up);
                    void Plank(float low, float high, float thick, Color color)
                    {
                        CoastKit.Quad(wood, P(i, wi, 0, low), P(i, wi, 0, high), P(j, wj, 0, high), P(j, wj, 0, low), color);
                        CoastKit.Quad(wood, P(i, wi, thick, low), P(i, wi, thick, high), P(j, wj, thick, high), P(j, wj, thick, low), color);
                        CoastKit.Quad(wood, P(i, wi, 0, high), P(i, wi, thick, high), P(j, wj, thick, high), P(j, wj, 0, high), color);
                    }

                    Color line = corner != null ? BrakeColor : (path.FallPutsBack ? WalkColor : CornerColor);
                    Plank(-2.0f, 0.62f, 0.4f, Timber * new Color(shade, shade, shade));
                    Plank(0.66f, BarrierSolid, 0.4f, (i / 2) % 2 == 0 ? line : White);
                    Plank(BarrierHeight - 0.3f, BarrierHeight, 0.25f, Timber);
                    if (i % 2 == 0)
                    {
                        Vector3 along = path.Tangents[i] * 0.15f;
                        CoastKit.Quad(wood, P(i, wi, 0.1f, 0) - along, P(i, wi, 0.1f, BarrierHeight) - along, P(i, wi, 0.1f, BarrierHeight) + along, P(i, wi, 0.1f, 0) + along, Dark);
                    }

                    if (corner != null && i % 5 == 0) AddArrow(CoastKit.Beside(path, i, side * (wi - 0.12f), 1.9f), path, i, side, corner.Value.Direction, 1.0f, BrakeColor, glow);
                }
            }
        }

        /// <summary>A board with two chevrons on it, on the outside of a corner.</summary>
        private static void AddArrow(Vector3 on, TrackPath path, int i, int side, int direction, float size, Color color, SurfaceTool glow)
        {
            Vector3 rise = path.Ups[i] * size, along = path.Tangents[i] * size, toward = -path.Rights[i] * side * 0.06f;
            const float w = 2.6f, h = 1.0f;
            CoastKit.Quad(glow, on - along * w - rise * h, on - along * w + rise * h, on + along * w + rise * h, on + along * w - rise * h, color);
            for (int n = 0; n < 2; n++)
            {
                Vector3 tip = on + toward + along * (n * 2.1f + 0.1f), back = along * -1.0f, thick = along * -0.9f;
                foreach (float s in new[] { 1.0f, -1.0f }) CoastKit.Quad(glow, tip, tip + back + rise * s * (h - 0.2f), tip + back + thick + rise * s * (h - 0.2f), tip + thick, White);
            }
        }

        /// <summary>
        /// Along open edges: thin marker posts, nothing to hit. Yellow with an arrow now and
        /// then on the outside of a slide; green on the High Walk.
        /// </summary>
        private static void AddEdgePosts(TrackPath main, TrackPath path, int from, int to, SurfaceTool wood, SurfaceTool glow)
        {
            for (int i = from; i < to; i++)
            {
                if (path.Gap[i] || Trimmed(path, i)) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    if (Wall(path, i, side) != 0.0f || (path == main && i >= main.Woods.LogFrom && i <= main.Woods.LogTo)) continue;
                    TrackCorner? slide = null;
                    foreach (TrackCorner c in path.Corners)
                    {
                        if (side == -c.Direction && i >= c.From - 8 && i <= c.To) slide = c;
                    }

                    if (i % (slide != null ? 5 : 8) != 0) continue;
                    Color color = path != main ? WalkColor : (slide != null ? CornerColor : White);
                    float out_ = path != main ? -0.2f : 0.7f;
                    Transform3D t = path.SpawnTransform(i, 0.0f);
                    float x = side * (path.HalfWidth(i) + out_);
                    SnowScenery.AddBox(wood, t * CoastKit.Box(new Vector3(x, 0.2f, 0.0f), new Vector3(0.2f, 1.7f, 0.2f)), Dark);
                    SnowScenery.AddBox(glow, t * CoastKit.Box(new Vector3(x, 1.15f, 0.0f), new Vector3(0.26f, 0.35f, 0.26f)), color);
                    if (slide != null && i % 15 == 0) AddArrow(CoastKit.Beside(path, i, side * (path.HalfWidth(i) + out_), 2.0f), path, i, side, slide.Value.Direction, 0.7f, new Color(0.80f, 0.42f, 0.05f), glow);
                }
            }
        }

        /// <summary>Below each barrier, solid down to the ground, so nothing slips in under it.</summary>
        private static void AddSkirts(Node3D forest, TrackPath[] roads)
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
                        SnowScenery.AddFace(faces, a, b, b + Vector3.Down * 6.0f, a + Vector3.Down * 6.0f);
                    }
                }
            }

            SnowScenery.AddBody(forest, "Skirts", faces, TrackBuilder.WallLayer, null, 0.05f);
        }

        /// <summary>
        /// Slanted fences where a car beside the road would run into a corner with no way on: either side of the
        /// hollow log, and where the High Walk comes down to the creek road. They lead it back onto the road instead.
        /// </summary>
        private static void AddFunnels(Node3D forest, TrackPath path, ForestTerrain land, Material paint)
        {
            var faces = new List<Vector3>();
            SurfaceTool st = CoastKit.Begin();
            ForestMarks w = path.Woods;
            Vector2 Edge(TrackPath road, int i, int side, float past)
            {
                Vector3 p = CoastKit.Beside(road, i, side * (road.HalfWidth(i) + past), 0.0f);
                return new Vector2(p.X, p.Z);
            }

            void Funnel(Vector2 from, Vector2 to)
            {
                int pieces = Mathf.Max(1, Mathf.RoundToInt(from.DistanceTo(to) / 3.0f));
                for (int n = 0; n < pieces; n++) FencePiece(st, faces, land, from.Lerp(to, n / (float)pieces), from.Lerp(to, (n + 1.0f) / pieces), n, BarrierHeight);
            }

            if (w.LogTo > w.LogFrom)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    // Back from the start of the barrier, at a slant, to the fence in front of the trees.
                    int start = w.LogFrom - (side < 0 ? LogLead : LogLeadRight);
                    Vector2 to = Edge(path, start, side, 0.1f), along = new Vector2(path.Tangents[start].X, path.Tangents[start].Z).Normalized();
                    Vector2 back = -along.Rotated(Mathf.DegToRad(side < 0 ? 38.0f : -45.0f));
                    float reach = 6.0f;
                    while (reach < 60.0f && to + back * reach is var p && land.IntoForest(p.X, p.Y) < 0.5f) reach += 0.5f;
                    Funnel(to + back * reach, to);
                }
            }

            if (path.Branch != null)
            {
                // From where the High Walk's sides are boarded down to the ground.
                TrackPath walk = path.Branch;
                int boarded = w.WalkTo;
                while (boarded > w.WalkFrom && Edge(walk, boarded - 1, -1, 0.0f) is var p && CoastKit.Beside(walk, boarded - 1, -walk.HalfWidth(boarded - 1), 0.0f).Y - land.Height(p.X, p.Y) < 4.5f) boarded--;
                Funnel(Edge(walk, boarded, -1, 0.0f), Edge(path, path.MeetMain - MeetKeep + 1, 1, 0.1f));
            }

            CoastKit.Show(forest, "Funnels", st, paint);
            SnowScenery.AddBody(forest, "FunnelBody", faces, TrackBuilder.WallLayer, null, 0.05f);
        }

        /// <summary>
        /// The one fence, along the edge of the clearing in front of the trees and the sawmill.
        /// Its top is always above both the ground and the road it stands beside.
        /// </summary>
        private static void AddFences(Node3D forest, List<List<Vector2>> loops, ForestTerrain land, Material paint)
        {
            var faces = new List<Vector3>();
            foreach (List<Vector2> loop in loops)
            {
                for (int from = 0; from < loop.Count; from += 24)
                {
                    SurfaceTool st = CoastKit.Begin();
                    for (int i = from; i < Mathf.Min(from + 24, loop.Count); i++)
                    {
                        Vector2 a = loop[i], b = loop[(i + 1) % loop.Count];
                        if (!Fenced(land, a, b)) continue;
                        FencePiece(st, faces, land, a, b, i);
                    }

                    CoastKit.Show(forest, "Fence", st, paint);
                }
            }

            SnowScenery.AddBody(forest, "FenceBody", faces, TrackBuilder.WallLayer, null, 0.05f);
        }

        /// <summary>False down in the gully, where the line of the fence has no fence on it.</summary>
        internal static bool Fenced(ForestTerrain land, Vector2 a, Vector2 b)
        {
            return land.Height(a.X, a.Y) >= land.RoadHeight(a.X, a.Y) - 9.0f && land.Height(b.X, b.Y) >= land.RoadHeight(b.X, b.Y) - 9.0f;
        }

        internal static void FencePiece(SurfaceTool st, List<Vector3> faces, ForestTerrain land, Vector2 a, Vector2 b, int n, float overRoad = 1.4f)
        {
            float Top(Vector2 p) { float g = land.Height(p.X, p.Y); return Mathf.Clamp(land.RoadHeight(p.X, p.Y) + overRoad + 1.2f, g + 3.5f, g + 7.7f); }
            float ga = land.Height(a.X, a.Y), gb = land.Height(b.X, b.Y), ta = Top(a), tb = Top(b);
            Vector3 A(float y) => new Vector3(a.X, y, a.Y);
            Vector3 B(float y) => new Vector3(b.X, y, b.Y);
            SnowScenery.AddFace(faces, A(ga - 3.0f), A(ta), B(tb), B(gb - 3.0f));
            Vector3 back = (B(0) - A(0)).Cross(Vector3.Up).Normalized();
            float shade = 0.85f + 0.3f * ((n * 7) % 5) / 4.0f;
            Color wood = Timber * new Color(shade, shade, shade);
            int rails = Mathf.Max(3, Mathf.RoundToInt((Mathf.Max(ta - ga, tb - gb)) / 0.75f));
            for (int k = 0; k < rails; k++)
            {
                float f = (k + 1.0f) / rails, ya = Mathf.Lerp(ga, ta, f), yb = Mathf.Lerp(gb, tb, f);
                CoastKit.Quad(st, A(ya - 0.34f), A(ya), B(yb), B(yb - 0.34f), k == rails - 1 ? Pale : wood);
                CoastKit.Quad(st, A(ya), A(ya) + back * 0.14f, B(yb) + back * 0.14f, B(yb), Pale);
            }

            SnowScenery.AddBox(st, CoastKit.Standing(A(ga - 1.0f) + back * 0.22f, B(0) - A(0), 0.3f, ta - ga + 1.25f, 0.3f), Dark);
        }

        // ---- Ground beside the road -------------------------------------------

        private const float VergeReach = 10.0f;
        private const int Across = 5;

        /// <summary>Ground from the edge of the road out to the land: nothing to drop off, and a way back on.</summary>
        private static void AddVerges(Node3D forest, TrackPath main, TrackPath[] roads, ForestTerrain land, Material ground)
        {
            var faces = new List<Vector3>();
            foreach (TrackPath path in roads)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var rows = new Vector3[path.Count][];
                    for (int k = 0; k < path.Count; k++)
                    {
                        // One sample on past where the other route takes over, so the two banks overlap.
                        bool ours = Wall(path, k, side) >= 0.0f || (k > 0 && Wall(path, k - 1, side) >= 0.0f) || (k < path.Count - 1 && Wall(path, k + 1, side) >= 0.0f);
                        if (ours && !ForestTerrain.OnDeck(main, path, k)) rows[k] = VergeRow(roads, path, k, side, land, EndOfDeck(main, path, k));
                    }

                    for (int from = 0; from < path.Segments; from += Stretch)
                    {
                        SurfaceTool st = CoastKit.Begin();
                        for (int i = from; i < Mathf.Min(from + Stretch, path.Segments); i++)
                        {
                            int j = path.Wrap(i + 1);
                            if (rows[i] == null || rows[j] == null || path.Gap[i] || path.Gap[j] || Trimmed(path, i)) continue;
                            for (int n = 0; n < Across; n++)
                            {
                                Vector3 a = rows[i][n], b = rows[i][n + 1], c = rows[j][n + 1], d = rows[j][n];
                                SnowScenery.AddFace(faces, a, b, c, d);
                                Vector3 Facing(Vector3[] row, int m) => (row[Mathf.Min(m + 1, Across)] - row[Mathf.Max(m - 1, 0)]).Cross(path.Tangents[i] * side).Normalized();
                                foreach (var (p, row, m) in new[] { (a, rows[i], n), (b, rows[i], n + 1), (c, rows[j], n + 1), (a, rows[i], n), (c, rows[j], n + 1), (d, rows[j], n) })
                                {
                                    Vector3 up = Facing(row, m);
                                    st.SetNormal(up.Y < 0.0f ? -up : up);
                                    st.SetColor(land.Tint(p.X, p.Z));
                                    st.AddVertex(p);
                                }
                            }
                        }

                        CoastKit.Show(forest, "Verge", st, ground);
                    }
                }
            }

            SnowScenery.AddBody(forest, "VergeBody", faces, TrackBuilder.RoadLayer, TrackBuilder.OffRoadGroup, 0.15f);
        }

        /// <summary>
        /// How much of a bank there is: it grows out of the ground over the first few samples past an end of the High Walk's deck.
        /// With its full width from the start, its open end let cars in under it, and under the road.
        /// </summary>
        private static float EndOfDeck(TrackPath main, TrackPath path, int k)
        {
            if (path == main || main.Branch == null) return 1.0f;
            int past = k > main.Woods.WalkTo ? k - main.Woods.WalkTo : main.Woods.WalkFrom - k;
            return Mathf.Clamp(past / 9.0f, 0.08f, 1.0f);
        }

        private static Vector3[] VergeRow(TrackPath[] roads, TrackPath path, int k, int side, ForestTerrain land, float share = 1.0f)
        {
            Vector3 right = CoastKit.Flat(path.Rights[k]) * side, start = path.Points[k] + path.Rights[k] * side * path.HalfWidth(k) - path.Ups[k] * 0.05f;
            float reach = RoomFor(roads, path, k, start, right, VergeReach * share), foot = land.Height(start + right * reach) + 0.12f;
            var row = new Vector3[Across + 1];
            row[0] = start;
            for (int n = 1; n <= Across; n++)
            {
                float f = n / (float)Across;
                Vector3 q = start + right * reach * f;
                row[n] = new Vector3(q.X, Mathf.Max(Mathf.Lerp(start.Y, foot, Mathf.SmoothStep(0.0f, 1.0f, f)), land.Height(q) + 0.12f), q.Z);
            }

            return row;
        }

        /// <summary>How far a bank may run out before it would lie on another piece of road.</summary>
        private static float RoomFor(TrackPath[] roads, TrackPath path, int k, Vector3 start, Vector3 right, float reach)
        {
            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Count; i += 2)
                {
                    if (road == path && Mathf.Abs(path.Wrap(i - k + path.Count / 2) - path.Count / 2) < 30) continue;
                    Vector3 q = road.Points[i];
                    if (Mathf.Abs(q.Y - start.Y) > 5.0f) continue;
                    var to = new Vector3(q.X - start.X, 0.0f, q.Z - start.Z);
                    float ahead = to.Dot(right);
                    if (ahead <= 0.0f || ahead > reach + road.HalfWidth(i) || (to - right * ahead).Length() > 3.0f) continue;
                    reach = Mathf.Min(reach, Mathf.Max(ahead - road.HalfWidth(i) - 0.5f, 0.6f));
                }
            }

            return reach;
        }

        private static void AddOpenGround(Node3D forest, TrackPath main, TrackPath[] roads, ForestTerrain land)
        {
            // Road samples by 16 m square, to keep the ground out from under the road itself.
            var cells = new Dictionary<(int, int), List<(Vector3 p, float half)>>();
            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Count; i++)
                {
                    if (road.Gap[i] || ForestTerrain.OnDeck(main, road, i)) continue;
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
                            if (new Vector2(c.X - p.X, c.Z - p.Z).Length() < half + 1.0f && c.Y > p.Y - 3.5f) return false;
                        }
                    }
                }

                return true;
            }

            SnowScenery.AddBody(forest, "OpenGround", land.DrivableFaces(70.0f, ClearOfRoad), TrackBuilder.RoadLayer, TrackBuilder.OffRoadGroup, 0.15f);
        }

        // ---- The hollow log -------------------------------------------------

        /// <summary>A fallen giant the road runs through. Its inside is the tunnel's wall; its outside is solid too.</summary>
        private static void AddLog(Node3D forest, TrackPath path, ForestTerrain land, Material paint, DetailSet surfaces)
        {
            ForestMarks w = path.Woods;
            if (w.LogTo <= w.LogFrom) return;
            const int round = 36;
            int rings = (w.LogTo - w.LogFrom) / 2;
            var ragged = new FastNoiseLite { Seed = 8, Frequency = 0.9f };
            Vector3 On(int ring, int k, float radius, bool torn)
            {
                float t = Mathf.Tau * k / round, f = ring / (float)rings;
                float jag = !torn ? 0.0f : (ring == 0 ? -1.0f : (ring == rings ? 1.0f : 0.0f)) * (2.0f + 3.0f * ragged.GetNoise2D(k % round * 0.9f, f * 9.0f));
                float s = Mathf.Lerp(w.LogFrom, w.LogTo, f) * TrackPath.Step + jag;
                int i = Mathf.FloorToInt(s / TrackPath.Step);
                float r = radius * (torn ? 1.0f + 0.035f * Mathf.Sin(t * 9.0f) + 0.025f * Mathf.Sin(t * 5.0f + f * 3.0f) : 1.0f);
                return path.Points[i] + path.Tangents[i] * (s - i * TrackPath.Step) + path.Rights[i] * Mathf.Cos(t) * r + Vector3.Up * (Mathf.Sin(t) * r + LogUp);
            }

            ShaderMaterial bark = BarkMaterial(true);
            surfaces.Follow(bark);
            foreach (var (radius, shade, inside) in new[] { (LogOuter, 1.2f, false), (LogInner, 0.62f, true) })
            {
                var st = CoastKit.Begin();
                for (int ring = 0; ring < rings; ring++)
                {
                    for (int k = 0; k < round; k++)
                    {
                        foreach (var (a, b) in new[] { (0, 0), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1) })
                        {
                            float t = Mathf.Tau * (k + b) / round;
                            int i = Mathf.RoundToInt(Mathf.Lerp(w.LogFrom, w.LogTo, (ring + a) / (float)rings));
                            Vector3 n = path.Rights[i] * Mathf.Cos(t) + Vector3.Up * Mathf.Sin(t);
                            st.SetNormal(inside ? -n : n);
                            st.SetUV(new Vector2((k + b) / (float)round * 20.0f, (ring + a) * 4.0f));
                            st.SetColor(new Color(shade, shade, shade));
                            st.AddVertex(On(ring + a, k + b, radius, true));
                        }
                    }
                }

                st.GenerateTangents();
                CoastKit.Show(forest, "Log", st, bark, true);
            }

            // The torn ends: splintered heartwood across the gap between the two shells, on the same ragged
            // edge as both, so each mouth reads as one thick piece of broken wood rather than a tube in a tube.
            var heart = CoastKit.Begin();
            var splinter = new FastNoiseLite { Seed = 21, Frequency = 1.7f };
            foreach (int end in new[] { 0, rings })
            {
                int at = end == 0 ? w.LogFrom : w.LogTo;
                Vector3 axis = path.Tangents[Mathf.Min(at, path.Count - 1)] * (end == 0 ? -1.0f : 1.0f);
                Vector3 Mid(int k) => On(end, k, (LogInner + LogOuter) * 0.5f, true) + axis * (0.15f + 0.75f * Mathf.Abs(splinter.GetNoise2D(k % round * 1.3f, end)));
                for (int k = 0; k < round; k++)
                {
                    float tone = 0.9f + 0.1f * splinter.GetNoise2D(k * 2.1f, end + 40.0f);
                    Color pale = new Color(0.86f * tone, 0.7f * tone, 0.5f * tone), dark = new Color(0.66f * tone, 0.5f * tone, 0.34f * tone);
                    Vector3 i0 = On(end, k, LogInner, true), i1 = On(end, k + 1, LogInner, true), o0 = On(end, k, LogOuter, true), o1 = On(end, k + 1, LogOuter, true), m0 = Mid(k), m1 = Mid(k + 1);
                    foreach (var (a, b, c, ca, cb, cc) in new[] { (i0, m0, m1, dark, pale, pale), (i0, m1, i1, dark, pale, dark), (m0, o0, o1, pale, dark, dark), (m0, o1, m1, pale, dark, pale) })
                    {
                        // Faces out of the log, whichever way round the points came.
                        bool flip = (c - a).Cross(b - a).Dot(axis) < 0.0f;
                        CoastKit.Triangle(heart, a, flip ? c : b, flip ? b : c, ca, flip ? cc : cb, flip ? cb : cc);
                    }
                }
            }

            CoastKit.Show(forest, "LogEnds", heart, paint, true);

            var faces = new List<Vector3>();
            for (int ring = 0; ring < rings; ring++)
            {
                for (int k = 0; k < round; k++)
                {
                    SnowScenery.AddFace(faces, On(ring, k, LogOuter, false), On(ring + 1, k, LogOuter, false), On(ring + 1, k + 1, LogOuter, false), On(ring, k + 1, LogOuter, false));
                    if (k < round / 2) SnowScenery.AddFace(faces, On(ring, k, LogInner, false), On(ring + 1, k, LogInner, false), On(ring + 1, k + 1, LogInner, false), On(ring, k + 1, LogInner, false));
                    if (ring > 0) continue;
                    foreach (int end in new[] { 0, rings }) SnowScenery.AddFace(faces, On(end, k, LogInner, false), On(end, k, LogOuter, false), On(end, k + 1, LogOuter, false), On(end, k + 1, LogInner, false));
                }

                // Upright beside the road, so a car slides along it instead of riding up the curve.
                int from = Mathf.RoundToInt(Mathf.Lerp(w.LogFrom, w.LogTo, ring / (float)rings)), to = Mathf.RoundToInt(Mathf.Lerp(w.LogFrom, w.LogTo, (ring + 1.0f) / rings));
                foreach (float x in new[] { -LogWall, LogWall }) SnowScenery.AddFace(faces, CoastKit.Beside(path, from, x, -2.0f), CoastKit.Beside(path, from, x, LogUp + 1.0f), CoastKit.Beside(path, to, x, LogUp + 1.0f), CoastKit.Beside(path, to, x, -2.0f));
            }

            // Nothing slants out beside the barriers that lead in: a fence there made a closed wedge with the
            // barrier and the log's end, and a car that hopped the barrier couldn't get out. Beside the log
            // it's open ground, so a car off the road there bumps the log's end and steers round it.
            SnowScenery.AddBody(forest, "LogBody", faces, TrackBuilder.WallLayer, null, 0.05f);
        }

        // ---- Water ------------------------------------------------------------

        /// <summary>The creek, which changes sides of the road at each ford, and the mill pond. Both are slippery, like the puddles.</summary>
        private static void AddWater(Node3D forest, TrackPath path, TrackPath[] roads, ForestTerrain land, DetailSet surfaces)
        {
            ForestMarks w = path.Woods;
            var faces = new List<Vector3>();
            SurfaceTool creek = CoastKit.Begin();
            const float half = 3.0f, beside = 13.0f;
            // Metres right of the centre line: left of the road, then right of it, then left again.
            float Off(int i)
            {
                float f = Mathf.SmoothStep(w.Creek.Ford1 - 12, w.Creek.Ford1 + 12, i) - Mathf.SmoothStep(w.Creek.Ford2 - 12, w.Creek.Ford2 + 12, i);
                return Mathf.Lerp(-1.0f, 1.0f, f) * (path.HalfWidth(i) + beside + 1.6f * Mathf.Sin(i * 0.11f));
            }

            Vector3 At(int i, float across)
            {
                Vector3 side = CoastKit.Flat(path.Rights[i]), p = path.Points[i] + side * (Off(i) + across * half);
                int s = across * half + Off(i) < 0.0f ? -1 : 1;
                float past = Mathf.Abs(Off(i) + across * half) - path.HalfWidth(i), y = land.Height(p) + 0.2f;
                if (past < VergeReach) // crossing the verge
                {
                    Vector3[] row = VergeRow(roads, path, i, s, land);
                    float f = Mathf.Clamp(past / VergeReach, 0.0f, 0.999f) * Across;
                    y = Mathf.Max(y, Mathf.Lerp(row[(int)f].Y, row[(int)f + 1].Y, f - (int)f) + 0.1f);
                }

                return new Vector3(p.X, y, p.Z);
            }

            for (int i = w.Creek.From; i < w.Creek.To; i++)
            {
                if (Mathf.Abs(Off(i)) < path.HalfWidth(i) + half || Mathf.Abs(Off(i + 1)) < path.HalfWidth(i + 1) + half) continue; // on the road the ford takes over
                for (int n = 0; n < 4; n++)
                {
                    float a = n / 2.0f - 1.0f, b = (n + 1) / 2.0f - 1.0f;
                    CoastKit.Quad(creek, At(i, a), At(i, b), At(i + 1, b), At(i + 1, a), Colors.White);
                    SnowScenery.AddFace(faces, At(i, a), At(i, b), At(i + 1, b), At(i + 1, a));
                }
            }

            SurfaceTool pond = CoastKit.Begin();
            const int round = 40;
            for (int k = 0; k < round; k++)
            {
                Vector3 Rim(int n) => land.Pond + new Vector3(Mathf.Cos(Mathf.Tau * n / round), 0.0f, Mathf.Sin(Mathf.Tau * n / round)) * (ForestTerrain.PondReach + 4.0f);
                CoastKit.Triangle(pond, land.Pond, Rim(k), Rim(k + 1), Colors.White, Colors.White, Colors.White);
                faces.Add(land.Pond); faces.Add(Rim(k)); faces.Add(Rim(k + 1));
            }

            ShaderMaterial running = WaterMaterial(1.0f, 0.35f), still = WaterMaterial(0.15f, 0.25f);
            surfaces.Follow(running);
            surfaces.Follow(still);
            CoastKit.Show(forest, "Creek", creek, running);
            CoastKit.Show(forest, "Pond", pond, still);
            SnowScenery.AddBody(forest, "WaterBody", faces, TrackBuilder.RoadLayer, TrackBuilder.WaterGroup, 0.15f);
        }

        // ---- The gully ----------------------------------------------------------

        /// <summary>Earth faces below both ends of the road at the jump, with timbers holding up the edge.</summary>
        private static void AddGully(Node3D forest, TrackPath path, ForestTerrain land, Material paint)
        {
            ForestMarks w = path.Woods;
            SurfaceTool st = CoastKit.Begin();
            var rough = new FastNoiseLite { Seed = 4, Frequency = 0.15f };
            foreach (var (at, way) in new[] { (w.Lip, 1.0f), (w.Land, -1.0f) })
            {
                Vector3 along = CoastKit.Flat(path.Tangents[at]) * way, right = CoastKit.Flat(path.Rights[at]);
                float road = path.HalfWidth(at), half = road + 14.0f;
                Vector3 P(int n, int deep)
                {
                    float x = Mathf.Lerp(-half, half, n / 16.0f);
                    Vector3 p = path.Points[at] + path.Rights[at] * Mathf.Clamp(x, -road, road) + right * (x - Mathf.Clamp(x, -road, road));
                    if (Mathf.Abs(x) > road) p.Y = Mathf.Lerp(p.Y - 0.1f, land.Height(p - along * 8.0f), Mathf.Min((Mathf.Abs(x) - road) / 8.0f, 1.0f));
                    float bulge = deep == 0 ? 0.0f : 1.2f + 1.6f * rough.GetNoise2D(x * 2.0f, deep * 5.0f + at);
                    return p + Vector3.Down * (deep * 5.0f + 0.05f) - along * (deep * 0.7f + bulge);
                }

                for (int n = 0; n < 16; n++)
                {
                    for (int d = 0; d < 7; d++)
                    {
                        float shade = 0.7f + 0.5f * rough.GetNoise2D(n * 9.0f, d * 9.0f);
                        CoastKit.Quad(st, P(n, d), P(n + 1, d), P(n + 1, d + 1), P(n, d + 1), new Color(0.34f, 0.22f, 0.14f) * new Color(shade, shade, shade));
                    }
                }

                // A painted timber along the edge, orange where the road ends.
                Transform3D t = path.SpawnTransform(at, 0.0f);
                for (int n = 0; n < 10; n++) SnowScenery.AddBox(st, t * CoastKit.Box(new Vector3((n - 4.5f) * road * 0.2f, -0.32f, -way * 0.15f), new Vector3(road * 0.2f, 0.5f, 0.5f)), n % 2 == 0 ? BrakeColor : White);
            }

            CoastKit.Show(forest, "Gully", st, paint);
        }

        // ---- The High Walk --------------------------------------------------------

        /// <summary>
        /// Beams, stilts and bracing under the wooden road (its planks are the road's own
        /// surface). Close to the ground its sides are boarded up, so nothing gets stuck under it.
        /// </summary>
        private static void AddDeck(Node3D forest, TrackPath path, ForestTerrain land, Material paint)
        {
            TrackPath walk = path.Branch;
            ForestMarks w = path.Woods;
            Color dark = Shape.Of(Dark, 1.0f), wood = Shape.Of(Timber, 1.0f);
            var faces = new List<Vector3>();
            var posts = new List<Vector3>();
            for (int from = w.WalkFrom; from < w.WalkTo; from += Stretch)
            {
                var st = new Shape();
                for (int i = from; i < Mathf.Min(from + Stretch, w.WalkTo); i++)
                {
                    Vector3 p = walk.Points[i], r = walk.Rights[i], u = walk.Ups[i], q = walk.Points[i + 1];
                    float half = walk.HalfWidth(i), left = Mathf.Min(walk.LeftEdge[i], half);
                    if (left + half < 1.0f) continue;
                    foreach (var (a, b) in new[] { (-left, -Mathf.Min(walk.LeftEdge[i + 1], half)), (half, half) }) st.Bar(p + r * a - u * 0.45f, q + walk.Rights[i + 1] * b - walk.Ups[i + 1] * 0.45f, 0.6f, dark);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 a = p + r * side * (side < 0 ? left : half), b = q + walk.Rights[i + 1] * side * (side < 0 ? Mathf.Min(walk.LeftEdge[i + 1], half) : half);
                        if (a.Y - land.Height(a) > 5.0f || (side < 0 && walk.LeftWalls[i] < 0.0f)) continue;
                        Vector3 low = Vector3.Down * 7.0f, skin = Vector3.Down * 0.12f;
                        st.Quad(a + skin, b + skin, b + low, a + low, wood);
                        SnowScenery.AddFace(faces, a + skin, b + skin, b + low, a + low);
                    }

                    if (i % 7 != 0) continue;
                    st.Bar(p - r * left - u * 0.9f, p + r * half - u * 0.9f, 0.6f, dark);
                    if (left < half - 0.5f) continue;
                    var feet = new Vector3[2];
                    bool stands = true;
                    for (int s = 0; s < 2; s++)
                    {
                        Vector3 f = p + CoastKit.Flat(r) * (s * 2 - 1) * (half + 0.8f);
                        feet[s] = new Vector3(f.X, land.Height(f), f.Z);
                        stands &= land.FromRoad(f.X, f.Z) > 6.0f && p.Y - feet[s].Y > 1.5f;
                    }

                    if (!stands) continue; // over the creek road
                    for (int s = 0; s < 2; s++)
                    {
                        Vector3 top = p + r * (s * 2 - 1) * (half - 0.6f) - u * 0.7f;
                        st.Tube(feet[s] + Vector3.Down, top, 0.5f, 0.38f, 7, dark);
                        if (top.Y - feet[s].Y > 12.0f)
                        {
                            Vector3 other = p - r * (s * 2 - 1) * (half - 0.6f) - u * 1.2f;
                            st.Bar(feet[s].Lerp(top, 0.45f), other, 0.3f, dark);
                        }

                        if (land.FromRoad(feet[s].X, feet[s].Z) < 60.0f) ForestProps.Pillar(posts, feet[s], 0.55f, -1.0f, 7.0f);
                    }
                }

                forest.AddChild(new MeshInstance3D { Name = "Deck", Mesh = st.Done(), MaterialOverride = paint });
            }

            SnowScenery.AddBody(forest, "Stilts", posts, TrackBuilder.WallLayer, null, 0.05f);
            SnowScenery.AddBody(forest, "DeckSides", faces, TrackBuilder.WallLayer, null, 0.05f);
        }

        // ---- Signs --------------------------------------------------------------

        private static void AddSigns(Node3D forest, TrackPath path, Material painted, Material lit)
        {
            SurfaceTool wood = CoastKit.Begin(), boards = CoastKit.Begin();
            void Post(int i, float x, float height) => SnowScenery.AddBox(wood, path.SpawnTransform(i, 0.0f) * CoastKit.Box(new Vector3(x, height * 0.5f - 1.0f, 0.0f), new Vector3(0.8f, height + 2.0f, 0.8f)), Dark);
            void Board(int i, float from, float to, float height, Color color, string text)
            {
                Transform3D t = path.SpawnTransform(i, 0.0f);
                float middle = (from + to) * 0.5f, size = Mathf.Min(1.75f, (to - from) * 1.25f / text.Length);
                SnowScenery.AddBox(boards, t * CoastKit.Box(new Vector3(middle, height + 1.4f, 0.0f), new Vector3(to - from, 2.4f, 0.5f)), color);
                SnowScenery.AddBox(wood, t * CoastKit.Box(new Vector3(middle, height + 2.85f, 0.0f), new Vector3(to - from + 0.6f, 0.5f, 0.8f)), Timber);
                SnowScenery.AddBox(wood, t * CoastKit.Box(new Vector3(middle, height - 0.05f, 0.0f), new Vector3(to - from + 0.6f, 0.5f, 0.8f)), Timber);
                forest.AddChild(new Label3D
                {
                    Text = text, FontSize = 128, PixelSize = size / 96.0f, OutlineSize = 0, Shaded = false, DoubleSided = false, Modulate = White,
                    Transform = t * new Transform3D(Basis.Identity, new Vector3(middle, height + 1.4f, 0.3f)),
                });
            }

            void Gantry(int i, float height, Color color, string text)
            {
                i = path.Wrap(i);
                float half = path.HalfWidth(i) + 1.4f;
                Post(i, -half, height + 3.2f);
                Post(i, half, height + 3.2f);
                Board(i, -half, half, height, color, text);
            }

            ForestMarks w = path.Woods;
            Gantry(3, 9.0f, MainColor, path.Name.ToUpperInvariant());
            foreach (int turnIn in path.BrakeBoards)
            {
                for (int n = 2; n >= 1; n--) Gantry(turnIn - (int)(n * 50 / TrackPath.Step), 7.5f, BrakeColor, $"BRAKE  {n * 50}");
            }

            if (w.Land > w.Lip) Gantry(w.Lip - 42, 8.5f, BrakeColor, $"JUMP   {path.Ledges[0].ClearSpeed}+");
            if (path.Branch != null)
            {
                Gantry(path.BranchFrom - 26, 8.5f, WalkColor * new Color(0.6f, 0.6f, 0.6f), "ALTERNATE ROUTE  >");
                int at = path.Wrap(path.SplitMain - 16);
                float half = path.HalfWidth(at) + 0.8f, middle = half - path.Branch.HalfWidth(0) * 2.0f;
                Board(at, -half, middle - 0.2f, 8.5f, MainColor, "CREEK ROAD");
                Board(at, middle + 0.2f, half, 8.5f, WalkColor * new Color(0.6f, 0.6f, 0.6f), "HIGH WALK");
                Post(at, -half, 11.7f);
                Post(at, half, 11.7f);
                for (int end = 0; end < 2; end++)
                {
                    (Vector3 tip, Vector3 main, Vector3 side, Vector3 up, float _) = path.Nose(end == 0);
                    foreach (Vector3 to in new[] { main, side })
                    {
                        for (int n = 0; n < 4; n++)
                        {
                            Vector3 a = tip.Lerp(to, n / 4.0f), b = tip.Lerp(to, (n + 1) / 4.0f);
                            CoastKit.Quad(boards, a, a + up * BarrierHeight, b + up * BarrierHeight, b, n % 2 == 0 ? (end == 0 ? BrakeColor : MainColor) : White);
                        }
                    }

                    CoastKit.Triangle(wood, tip + up * BarrierHeight, main + up * BarrierHeight, side + up * BarrierHeight, Timber, Timber, Timber);
                }
            }

            CoastKit.Show(forest, "Signs", wood, painted, true);
            CoastKit.Show(forest, "Boards", boards, lit);
        }
    }
}
