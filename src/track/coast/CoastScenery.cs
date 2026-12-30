using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The sunny island round a TrackPath with Coast set. This part draws the
    /// road's own furniture: kerbs, glass barriers, pavements, the bridge deck,
    /// tunnels and signs. The land and sea are in CoastTerrain, the town and
    /// everything that grows or floats in CoastTown, the light and the shaders
    /// in CoastLook.
    /// </summary>
    public static partial class CoastScenery
    {
        // The same colours mean the same things as on Midnight Skyway.
        private static readonly Color White = new Color(0.95f, 0.95f, 0.93f);
        private static readonly Color EdgeColor = new Color(0.05f, 0.55f, 0.78f);      // plain road edge
        private static readonly Color CornerColor = new Color(1.0f, 0.55f, 0.03f);     // corner coming: carry speed or drift
        private static readonly Color BrakeColor = new Color(0.90f, 0.08f, 0.07f);     // brake, or an edge with no barrier
        private static readonly Color AlternateColor = new Color(0.02f, 0.66f, 0.30f); // the alternate route
        private static readonly Color Stone = new Color(0.80f, 0.72f, 0.60f);
        private static readonly Color Paving = new Color(0.74f, 0.67f, 0.58f);
        private static readonly Color Concrete = new Color(0.86f, 0.87f, 0.86f);
        private const float KerbHeight = 0.9f;
        private const float Pavement = 6.0f;
        private const int Stretch = 100; // samples of road to a mesh

        /// <summary>The land of the coast track built last (for tools that check the ground).</summary>
        public static CoastTerrain CurrentLand { get; private set; }

        public static void Build(Node3D root, TrackPath path, DetailSet surfaces)
        {
            var coast = new Node3D { Name = "Coast" };
            root.AddChild(coast);
            TrackPath[] roads = path.Branch != null ? new[] { path, path.Branch } : new[] { path };
            var land = new CoastTerrain(path, roads);
            CurrentLand = land;
            ShaderMaterial ground = LandMaterial(path.WaterLevel);
            surfaces.Follow(ground);
            land.AddTo(coast, ground, SeaMaterial(land));
            // The town goes first so that, off-road, the barriers can be taken away
            // wherever nothing stands beside the road and the ground is level with it.
            _rocks.Clear();
            _verges.Clear();
            _shut.Clear();
            _lighthouse = null;
            var plots = BuildTown(coast, path, roads, land, out Town town);
            if (path.OffRoad)
            {
                foreach (TrackPath road in roads) OpenBarriers(road, land, plots, path);
                var trees = new List<Vector3>();
                foreach (string kind in new[] { "Palm", "Cone" })
                {
                    foreach (Transform3D t in town.Kit.Placed(kind)) trees.Add(t.Origin);
                }

                AddOffRoadGround(coast, path, roads, land, plots, trees, surfaces);
            }

            AddDetail(town); // after the barriers are settled: it keeps clear of wherever a car can get

            // The furniture goes in one mesh per stretch of road, so that only
            // the stretches in view are drawn. Only what stands up casts a shadow.
            StandardMaterial3D painted = CoastKit.Paint(), lit = CoastKit.Glow();
            Material clear = CoastKit.Outdoors(1.0f, true);
            ShaderMaterial masonry = MasonryMaterial(), kerbs = FineKerbMaterial(), linings = FineLiningMaterial();
            var solid = CoastKit.Begin();
            foreach (TrackPath road in roads)
            {
                for (int from = 0; from < road.Segments; from += Stretch)
                {
                    int to = Mathf.Min(from + Stretch, road.Segments);
                    SurfaceTool paint = CoastKit.Begin(), glow = CoastKit.Begin(), glass = CoastKit.Begin(), kerb = RoadSurface.BeginPanels(), lining = RoadSurface.BeginPanels();
                    AddEdges(path, road, from, to, road == path ? EdgeColor : AlternateColor, paint, kerb, glass);
                    AddDeck(road, from, to, roads, land, paint);
                    AddAprons(road, from, to, paint);
                    AddTubes(road, from, to, paint, glow, glass, lining);
                    AddArrows(road, from, to, glow);
                    RoadSurface.Show(surfaces, coast, "Furniture", paint, painted, masonry);
                    RoadSurface.Show(surfaces, coast, "Kerbs", kerb, lit, kerbs);
                    RoadSurface.Show(surfaces, coast, "TunnelLining", lining, lit, linings);
                    CoastKit.Show(coast, "RoadSigns", glow, lit);
                    CoastKit.Show(coast, "Glass", glass, clear);
                }

                AddPiers(road, roads, land, solid);
                AddFronts(coast, road, roads, solid);
            }

            AddShutBody(coast);
            AddDeckBody(coast);

            AddSigns(coast, path, solid, lit);
            RoadSurface.Show(surfaces, coast, "Structures", solid, painted, masonry, true);
            coast.AddChild(new CoastAir { Name = "Air", WaterLevel = path.WaterLevel });
        }

        private static CoastPlace Find(TrackPath road, CoastKind kind)
        {
            return road.Places.Find(p => p.Kind == kind);
        }

        /// <summary>True where an alternate route is still entirely on the main road, so it has no surface of its own.</summary>
        private static bool Trimmed(TrackPath path, int i)
        {
            int j = path.Wrap(i + 1);
            return path.LeftEdge[i] + path.HalfWidth(i) < 0.05f && path.LeftEdge[j] + path.HalfWidth(j) < 0.05f;
        }

        private static float Wall(TrackPath path, int i, int side) { return side < 0 ? path.LeftWalls[path.Wrap(i)] : path.RightWalls[path.Wrap(i)]; }

        // ---- Kerbs and barriers ------------------------------------------

        private static void AddEdges(TrackPath main, TrackPath path, int from, int to, Color edgeColor, SurfaceTool paint, SurfaceTool kerb, SurfaceTool glass)
        {
            for (int i = from; i < to; i++)
            {
                int j = path.Wrap(i + 1);
                for (int side = -1; side <= 1; side += 2)
                {
                    float hi = Wall(path, i, side), hj = Wall(path, j, side);
                    if (Mathf.Min(hi, hj) < 0.0f || Trimmed(path, i) || path.Gap[i] || path.Gap[j])
                    {
                        continue; // the other route joins on this side
                    }

                    bool open = hi + hj <= 0.0f, corner = false;
                    Color line = edgeColor;
                    foreach (TrackCorner c in path.Corners)
                    {
                        // The outside kerb changes colour through each corner.
                        if (i >= c.From - 15 && i <= c.To && side == -c.Direction)
                        {
                            line = c.Braking ? BrakeColor : CornerColor;
                            corner = true;
                        }
                    }

                    float wi = path.HalfWidth(i), wj = path.HalfWidth(j), along = i * TrackPath.Step;
                    Vector3 P(int k, float w, float inward, float up) => CoastKit.Beside(path, k, side * (w - inward), up);
                    if (main.OffRoad && InTube(path, i) && InTube(path, j))
                    {
                        // Inside a tunnel the wall is the barrier: just the painted line.
                        RoadSurface.Panel(kerb, P(i, wi, 0.75f, 0.03f), P(i, wi, 0.4f, 0.03f), P(j, wj, 0.4f, 0.03f), P(j, wj, 0.75f, 0.03f), White, along, 0.35f);
                        continue;
                    }

                    if (open)
                    {
                        // No barrier here: a wide, broken red strip.
                        RoadSurface.Panel(kerb, P(i, wi, 1.5f, 0.03f), P(i, wi, 0.0f, 0.03f), P(j, wj, 0.0f, 0.03f), P(j, wj, 1.5f, 0.03f), (i / 2) % 2 == 0 ? BrakeColor : White, along, 1.5f);
                        continue;
                    }

                    // A painted line, then a kerb in blocks of colour and white.
                    RoadSurface.Panel(kerb, P(i, wi, 0.75f, 0.03f), P(i, wi, 0.4f, 0.03f), P(j, wj, 0.4f, 0.03f), P(j, wj, 0.75f, 0.03f), White, along, 0.35f);
                    Color block = (i / (corner ? 2 : 4)) % 2 == 0 ? line : White;
                    RoadSurface.Panel(kerb, P(i, wi, 0.4f, 0.02f), P(i, wi, 0.0f, KerbHeight), P(j, wj, 0.0f, KerbHeight), P(j, wj, 0.4f, 0.02f), block * new Color(0.93f, 0.93f, 0.93f), along, KerbHeight);
                    CoastKit.Quad(paint, P(i, wi, 0.0f, KerbHeight), P(i, wi, -0.5f, KerbHeight), P(j, wj, -0.5f, KerbHeight), P(j, wj, 0.0f, KerbHeight), White);
                    CoastKit.Quad(paint, P(i, wi, -0.5f, KerbHeight), P(i, wi, -0.5f, -0.4f), P(j, wj, -0.5f, -0.4f), P(j, wj, -0.5f, KerbHeight), Stone);

                    // Clear glass above it, just visible, with a coloured line along the
                    // kerb. It rises from nothing where the two routes part or meet, so no
                    // pane ends in mid-air there.
                    float fi = GlassShare(main, path, side, i), fj = GlassShare(main, path, side, j);
                    if (fi + fj <= 0.0f) continue;
                    CoastKit.Fade(glass, P(i, wi, 0, KerbHeight), P(j, wj, 0, KerbHeight), P(i, wi, 0, KerbHeight + 0.5f * fi), P(j, wj, 0, KerbHeight + 0.5f * fj), new Color(line, 0.75f), new Color(line, 0.25f));
                    CoastKit.Fade(glass, P(i, wi, 0, KerbHeight + 0.5f * fi), P(j, wj, 0, KerbHeight + 0.5f * fj), P(i, wi, 0, KerbHeight + 2.3f * fi), P(j, wj, 0, KerbHeight + 2.3f * fj), new Color(0.75f, 0.95f, 1.0f, 0.16f), new Color(0.8f, 0.97f, 1.0f, 0.0f));
                }
            }
        }

        /// <summary>How much of the glass stands at sample i: none where the wall between the two routes begins or ends, all of it 24 m further on.</summary>
        private static float GlassShare(TrackPath main, TrackPath path, int side, int i)
        {
            if (main.Branch == null || side != (path == main ? 1 : -1))
            {
                return 1.0f;
            }

            int from = path == main ? main.SplitMain : main.SplitBranch, to = path == main ? main.MeetMain : main.MeetBranch;
            return i < from || i > to ? 1.0f : Mathf.SmoothStep(0.0f, 1.0f, Mathf.Min(i - from, to - i) / 12.0f);
        }

        /// <summary>Pavement and retaining walls where the road is on land; a slab on slim piers where it is over water.</summary>
        private const float DeckEdge = 1.7f;  // the solid concrete strip beyond the kerb where the bridge is open
        private static readonly List<Vector3> _deckFaces = new List<Vector3>();

        /// <summary>The open bridge edges as one body: concrete counts as off the road.</summary>
        private static void AddDeckBody(Node3D coast)
        {
            if (_deckFaces.Count == 0) return;
            var body = new StaticBody3D { Name = "DeckEdgeBody", CollisionLayer = TrackBuilder.RoadLayer, CollisionMask = 0 };
            body.AddToGroup(TrackBuilder.OffRoadGroup);
            var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
            shape.SetFaces(_deckFaces.ToArray());
            body.AddChild(new CollisionShape3D { Shape = shape });
            coast.AddChild(body);
            _deckFaces.Clear();
        }

        /// <summary>No embankment at this sample: off the ground, or the sea right beside.</summary>
        private static bool NeedsStrip(TrackPath path, int k, int side, CoastTerrain land)
        {
            if (!land.OnGround(path, k)) return true;
            Vector3 off = CoastKit.Beside(path, k, side * (path.HalfWidth(k) + 3.0f), 0.0f);
            return land.Height(off.X, off.Z) < land.Sea + 0.5f;
        }

        private static void AddDeck(TrackPath path, int from, int to, TrackPath[] roads, CoastTerrain land, SurfaceTool paint)
        {
            for (int i = from; i < to; i++)
            {
                int j = path.Wrap(i + 1);
                if (Trimmed(path, i) || path.Gap[i] || path.Gap[j])
                {
                    continue;
                }

                bool ground = land.OnGround(path, i);
                for (int side = -1; side <= 1; side += 2)
                {
                    float hi = Wall(path, i, side), hj = Wall(path, j, side);
                    if (Mathf.Min(hi, hj) < 0.0f || HasApron(path, i, side))
                    {
                        continue;
                    }

                    // Ground with the sea right beside (the marina quay) gets no embankment, so it
                    // gets the same solid edge strip as the bridge.
                    // The embankment needs ground with no sea right beside at both ends of a
                    // piece; anywhere it doesn't run (the bridge, the marina quay, and the one
                    // piece where either begins) gets the solid edge strip instead.
                    bool seaside = NeedsStrip(path, i, side, land) || NeedsStrip(path, j, side, land);
                    if (roads[0].OffRoad && ground && !seaside && hi == 0.0f && hj == 0.0f)
                    {
                        continue; // an embankment runs down to the ground here instead (CoastOffRoad)
                    }

                    // With no barrier on it, a deck edge a car can reach is flush with the
                    // road and solid: it reads as something you can drive on, so it is.
                    bool reachable = roads[0].OffRoad && (!ground || seaside) && hi == 0.0f && hj == 0.0f;
                    float a = path.HalfWidth(i) + (reachable ? 0.0f : 0.5f), b = path.HalfWidth(j) + (reachable ? 0.0f : 0.5f);
                    float out_ = reachable ? DeckEdge : (ground ? PavementRoom(path, roads, i, side) : 1.2f), outJ = reachable ? DeckEdge : (ground ? PavementRoom(path, roads, j, side) : 1.2f);
                    float deep = ground ? 16.0f : 2.6f, top = reachable ? -0.02f : -0.35f;
                    Vector3 a0 = CoastKit.Beside(path, i, side * a, top), b0 = CoastKit.Beside(path, j, side * b, top);
                    Vector3 a1 = CoastKit.Beside(path, i, side * (a + out_), top), b1 = CoastKit.Beside(path, j, side * (b + outJ), top);
                    CoastKit.Quad(paint, a0, a1, b1, b0, ground ? ((i / 3) % 2 == 0 ? Paving : Paving * new Color(0.94f, 0.94f, 0.94f)) : Concrete);
                    if (reachable)
                    {
                        // Collision reaches a little under the road edge, so there is no seam to slip through.
                        Vector3 u0 = CoastKit.Beside(path, i, side * (a - 0.6f), top), u1 = CoastKit.Beside(path, j, side * (b - 0.6f), top);
                        _deckFaces.AddRange(new[] { u0, a1, b1, u0, b1, u1 });
                    }
                    CoastKit.Quad(paint, a1, a1 + Vector3.Down * deep, b1 + Vector3.Down * deep, b1, ground ? Stone : Concrete);
                    if (!ground)
                    {
                        // Underside of the bridge.
                        Vector3 c0 = CoastKit.Beside(path, i, 0.0f, -3.4f), c1 = CoastKit.Beside(path, j, 0.0f, -3.4f);
                        CoastKit.Quad(paint, a1 + Vector3.Down * deep, c0, c1, b1 + Vector3.Down * deep, Concrete * new Color(0.8f, 0.82f, 0.86f));
                    }
                }
            }
        }

        private static void AddPiers(TrackPath path, TrackPath[] roads, CoastTerrain land, SurfaceTool paint)
        {
            CoastPlace bridge = Find(path, CoastKind.Bridge);
            for (int i = bridge != null ? bridge.From + 6 : int.MaxValue; bridge != null && i < bridge.To; i += 22)
            {
                // Twin-legged piers with a crossbeam under the deck.
                float half = path.HalfWidth(i) * 0.62f, top = path.Points[i].Y - 3.0f, foot = Mathf.Min(land.Height(path.Points[i].X, path.Points[i].Z), path.WaterLevel) - 2.0f;
                bool blocked = path.Ledges.Exists(l => i > l.Lip - 9 && i < l.Land + 9); // the drawbridge stands on its towers
                for (int side = -1; side <= 1; side += 2)
                {
                    blocked |= OnRoad(roads, path, CoastKit.Beside(path, i, side * half, 0.0f), 3.0f, foot, top);
                }

                if (blocked)
                {
                    continue;
                }

                Vector3 along = path.Tangents[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 p = path.Points[i] + CoastKit.Flat(path.Rights[i]) * side * half;
                    AddBox(paint, CoastKit.Standing(new Vector3(p.X, foot, p.Z), along, 2.2f, top - foot, 3.0f), Concrete);
                    AddBox(paint, CoastKit.Standing(new Vector3(p.X, path.WaterLevel - 1.0f, p.Z), along, 4.2f, 2.2f, 5.4f), Stone);
                }

                AddBox(paint, CoastKit.Standing(new Vector3(path.Points[i].X, top - 1.8f, path.Points[i].Z), along, half * 2.0f + 4.0f, 1.8f, 2.6f), Concrete);
            }
        }

        private static bool HasApron(TrackPath path, int i, int side)
        {
            return path.Aprons.Exists(a => a.Side == side && i >= a.From && i < a.To);
        }

        /// <summary>How wide the pavement can be here before it would reach another road.</summary>
        private static float PavementRoom(TrackPath path, TrackPath[] roads, int i, int side)
        {
            for (float w = Pavement; w > 0.6f; w -= 0.9f)
            {
                Vector3 p = CoastKit.Beside(path, i, side * (path.HalfWidth(i) + 0.5f + w), 0.0f);
                if (!OnRoad(roads, path, p, 0.9f, p.Y - 16.0f, p.Y + 6.0f, i))
                {
                    return w;
                }
            }

            return 0.6f;
        }

        /// <summary>
        /// True if a point (with some room round it) is over or under a piece of
        /// road between the two heights. Samples of `own` near `at` don't count.
        /// </summary>
        private static bool OnRoad(TrackPath[] roads, TrackPath own, Vector3 p, float room, float low, float high, int at = -1000)
        {
            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Count; i += 2)
                {
                    if (road == own && at > -1000 && Mathf.Min(Mathf.Abs(i - at), road.Count - Mathf.Abs(i - at)) < 24)
                    {
                        continue;
                    }

                    Vector3 q = road.Points[i];
                    if (road == own && at == -1000 && Mathf.Abs(q.Y - high) < 6.0f)
                    {
                        continue; // the deck this pier holds up
                    }

                    if (q.Y + 11.0f > low && q.Y - 1.5f < high && new Vector2(q.X - p.X, q.Z - p.Z).Length() < road.HalfWidth(i) + room)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void AddAprons(TrackPath path, int from, int to, SurfaceTool paint)
        {
            CoastPlace beach = Find(path, CoastKind.Beach);
            foreach (TrackApron a in path.Aprons)
            {
                bool sand = beach != null && a.From >= beach.From;
                for (int i = Mathf.Max(a.From, from); i < Mathf.Min(a.To, to); i++)
                {
                    Vector3 p0 = TrackBuilder.ApronPoint(path, a, i, 0.0f), p1 = TrackBuilder.ApronPoint(path, a, i, a.Width);
                    Vector3 q0 = TrackBuilder.ApronPoint(path, a, i + 1, 0.0f), q1 = TrackBuilder.ApronPoint(path, a, i + 1, a.Width);
                    Color color = sand ? SandColor : ((i / 2) % 2 == 0 ? Paving : Paving * new Color(0.93f, 0.93f, 0.93f));
                    CoastKit.Quad(paint, p0, p1, q1, q0, color);
                    // A lip down to the ground, and a red line where it ends.
                    CoastKit.Quad(paint, p1, p1 + Vector3.Down * (sand ? 3.0f : 16.0f), q1 + Vector3.Down * (sand ? 3.0f : 16.0f), q1, sand ? SandColor : Stone);
                    if (!sand)
                    {
                        Vector3 r0 = TrackBuilder.ApronPoint(path, a, i, a.Width - 0.7f) + Vector3.Up * 0.03f, r1 = TrackBuilder.ApronPoint(path, a, i + 1, a.Width - 0.7f) + Vector3.Up * 0.03f;
                        CoastKit.Quad(paint, r0, p1 + Vector3.Up * 0.03f, q1 + Vector3.Up * 0.03f, r1, i % 2 == 0 ? BrakeColor : White);
                    }
                }
            }
        }

        // ---- Tunnels -----------------------------------------------------

        /// <summary>
        /// The inside of every tunnel: solid tiles with light strips under
        /// ground, ribs and clear glass on the sea bed, and a stone front at
        /// each mouth.
        /// </summary>
        private static void AddTubes(TrackPath path, int from, int to, SurfaceTool paint, SurfaceTool glow, SurfaceTool glass, SurfaceTool lining)
        {
            foreach (CoastPlace place in path.Places)
            {
                bool clear = place.Kind == CoastKind.GlassTunnel;
                if (place.Kind != CoastKind.Tunnel && !clear)
                {
                    continue;
                }

                for (int i = Mathf.Max(place.From, from); i < Mathf.Min(place.To, to); i++)
                {
                    Vector3[] a = Profile(path, i), b = Profile(path, i + 1);
                    bool rib = (i - place.From) % 5 == 0;
                    for (int k = 0; k < a.Length - 1; k++)
                    {
                        if (!clear)
                        {
                            // Pale tiles with a blue band, and a line of lamps along the roof.
                            bool lamp = k == a.Length / 2 - 1 || k == a.Length / 2;
                            Color tile = k == 1 || k == a.Length - 3 ? new Color(0.08f, 0.38f, 0.52f) : new Color(0.50f, 0.54f, 0.55f) * ((i / 2) % 2 == 0 ? Colors.White : new Color(0.9f, 0.9f, 0.9f));
                            if (lamp && i % 4 < 2) tile = new Color(1.0f, 0.97f, 0.88f);
                            RoadSurface.Panel(lining, a[k], a[k + 1], b[k + 1], b[k], tile, i * TrackPath.Step, a[k].DistanceTo(a[k + 1]));
                            continue;
                        }

                        if (rib)
                        {
                            Vector3 along = path.Tangents[i] * 0.55f, inA = (path.Points[i] + path.Ups[i] * 3.0f - a[k]).Normalized() * 0.5f, inB = (path.Points[i] + path.Ups[i] * 3.0f - a[k + 1]).Normalized() * 0.5f;
                            CoastKit.Quad(paint, a[k] + inA, a[k + 1] + inB, a[k + 1] + inB + along, a[k] + inA + along, White);
                            CoastKit.Quad(paint, a[k] + inA, a[k + 1] + inB, a[k + 1], a[k], Concrete);
                        }

                        float shine = k == a.Length - 4 || k == 2 ? 0.17f : 0.05f;
                        CoastKit.Quad(glass, a[k], a[k + 1], b[k + 1], b[k], new Color(0.65f, 0.95f, 1.0f, shine));
                    }

                    if (clear)
                    {
                        // Lights along both rails, so the way it bends is easy to see.
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector3 l0 = CoastKit.Beside(path, i, side * (path.HalfWidth(i) + 0.75f), 1.35f), l1 = CoastKit.Beside(path, i + 1, side * (path.HalfWidth(i + 1) + 0.75f), 1.35f);
                            CoastKit.Quad(glow, l0, l0 + Vector3.Up * 0.35f, l1 + Vector3.Up * 0.35f, l1, i % 10 < 7 ? new Color(0.35f, 1.0f, 0.70f) : White);
                        }
                    }
                }

            }
        }

        private static void AddFronts(Node3D coast, TrackPath path, TrackPath[] roads, SurfaceTool paint)
        {
            foreach (CoastPlace place in path.Places)
            {
                if (place.Kind != CoastKind.Tunnel) continue;
                if (!Continues(path, place, true)) AddFront(coast, path, roads, place.From, true, place.Name, paint);
                if (!Continues(path, place, false)) AddFront(coast, path, roads, place.To, false, "", paint);
            }
        }

        private static bool Continues(TrackPath path, CoastPlace place, bool before)
        {
            int edge = before ? place.From : place.To;
            return path.Places.Exists(p => p != place && (p.Kind == CoastKind.Aquarium || p.Kind == CoastKind.Tunnel) && (before ? p.To : p.From) == edge);
        }

        /// <summary>The curve of a tunnel's walls and roof at sample i, from the left foot over to the right.</summary>
        private static Vector3[] Profile(TrackPath path, int i)
        {
            // The walls rise straight from the road's edge: the tunnel is the barrier.
            float half = path.HalfWidth(i) + 0.05f;
            const float shoulder = 3.6f;
            float rise = CoastTerrain.Ceiling - shoulder;
            var points = new Vector3[13];
            points[0] = CoastKit.Beside(path, i, -half, -0.4f);
            points[12] = CoastKit.Beside(path, i, half, -0.4f);
            for (int k = 0; k <= 10; k++)
            {
                float angle = Mathf.Pi * (1.0f - k / 10.0f);
                points[k + 1] = CoastKit.Beside(path, i, Mathf.Cos(angle) * half, shoulder + Mathf.Sin(angle) * rise);
            }

            return points;
        }

        /// <summary>A stone wall round a tunnel mouth, wide and tall enough to meet the hillside.</summary>
        private static void AddFront(Node3D coast, TrackPath path, TrackPath[] roads, int i, bool entry, string name, SurfaceTool paint)
        {
            Vector3 along = CoastKit.Flat(path.Tangents[i]) * (entry ? -1.0f : 1.0f), across = CoastKit.Flat(path.Rights[i]);
            Vector3 centre = path.Points[i];
            Vector3[] arch = Profile(path, i);
            float half = path.HalfWidth(i) + 2.0f, top = CoastTerrain.Ceiling + 5.5f;
            Color stone = centre.Y < path.WaterLevel - 6.0f ? new Color(0.16f, 0.36f, 0.38f) : Stone; // mossy under the sea
            var reach = new float[2];
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1.0f : 1.0f;
                reach[s] = half + 1.0f;
                while (reach[s] < half + 17.0f && !OnRoad(roads, path, centre + across * side * (reach[s] + 1.0f), 1.5f, centre.Y - 4.0f, centre.Y + top, i)) reach[s] += 1.0f;
            }

            Vector3 Outer(int k)
            {
                // The outline of the wall, matched point for point to the arch.
                float side = Mathf.Lerp(-1.0f, 1.0f, k / 12.0f), wide = side < 0.0f ? reach[0] : reach[1];
                float up = k == 0 || k == 12 ? -5.0f : (k == 1 || k == 11 ? top - 2.0f : top);
                float x = k <= 1 ? -reach[0] : (k >= 11 ? reach[1] : side * wide);
                return centre + across * x + Vector3.Up * up;
            }

            for (int k = 0; path != roads[0] && k < 12; k++) Shut(arch[k], arch[k + 1], Outer(k + 1), Outer(k)); // the way under the sea: no slipping in beside its mouth

            for (int face = 0; face < 2; face++)
            {
                Vector3 shift = along * (face == 0 ? 1.6f : -1.0f);
                for (int k = 0; k < 12; k++)
                {
                    CoastKit.Quad(paint, arch[k] + shift, arch[k + 1] + shift, Outer(k + 1) + shift, Outer(k) + shift, stone);
                }
            }

            for (int k = 0; k < 12; k++)
            {
                // The thickness of the wall, and a white rim round the opening.
                CoastKit.Quad(paint, Outer(k) + along * 1.6f, Outer(k + 1) + along * 1.6f, Outer(k + 1) - along, Outer(k) - along, stone * new Color(0.92f, 0.92f, 0.92f));
                Vector3 middle = centre + Vector3.Up * 3.0f;
                Vector3 r0 = arch[k] + (arch[k] - middle).Normalized() * 1.1f, r1 = arch[k + 1] + (arch[k + 1] - middle).Normalized() * 1.1f;
                CoastKit.Quad(paint, arch[k] + along * 1.9f, arch[k + 1] + along * 1.9f, r1 + along * 1.9f, r0 + along * 1.9f, White);
                CoastKit.Quad(paint, arch[k] + along * 1.9f, arch[k + 1] + along * 1.9f, arch[k + 1] - along, arch[k] - along, White);
            }

            if (name != "")
            {
                AddText(coast, name, centre + along * 2.2f + Vector3.Up * (CoastTerrain.Ceiling + 3.4f), along, 2.4f, new Color(0.12f, 0.24f, 0.34f));
            }
        }

        // ---- Signs -------------------------------------------------------

        private static void AddText(Node3D coast, string text, Vector3 at, Vector3 facing, float height, Color color, string node = "Sign")
        {
            facing = CoastKit.Flat(facing);
            coast.AddChild(new Label3D
            {
                Name = node, Text = text, FontSize = 128, PixelSize = height / 96.0f, OutlineSize = 0, Shaded = false, Modulate = color, DoubleSided = false,
                Transform = new Transform3D(new Basis(Vector3.Up.Cross(facing), Vector3.Up, facing), at),
            });
        }

        /// <summary>Chevron boards on the outside of each corner, pointing the way it goes.</summary>
        private static void AddArrows(TrackPath path, int from, int to, SurfaceTool glow)
        {
            foreach (TrackCorner c in path.Corners)
            {
                int spacing = c.Braking ? 5 : 11, side = -c.Direction;
                for (int i = c.From - 2; i <= c.To - 4; i += spacing)
                {
                    int k = path.Wrap(i);
                    if (k < from || k >= to || Wall(path, k, side) <= 0.0f)
                    {
                        continue;
                    }

                    float inset = path.OffRoad && InTube(path, k) ? -0.02f : 0.15f;   // flat on a tunnel wall
                    Vector3 on = CoastKit.Beside(path, k, side * (path.HalfWidth(k) - inset), 2.7f), up = path.Ups[k], along = path.Tangents[k];
                    Vector3 toward = -path.Rights[k] * side * 0.05f;
                    float w = c.Braking ? 2.8f : 3.4f;
                    const float h = 1.25f;
                    CoastKit.Quad(glow, on - along * w - up * h, on - along * w + up * h, on + along * w + up * h, on + along * w - up * h, c.Braking ? BrakeColor : CornerColor);
                    for (int n = 0; n < 2; n++)
                    {
                        // Two white chevrons, along the way you're driving.
                        Vector3 tip = on + toward + along * (n * 2.3f + 0.6f - (c.Braking ? 0.5f : 0.3f)), back = along * -1.1f, thick = along * -0.95f;
                        foreach (float s in new[] { 1.0f, -1.0f })
                        {
                            CoastKit.Quad(glow, tip, tip + back + up * s * (h - 0.25f), tip + back + thick + up * s * (h - 0.25f), tip + thick, White);
                        }
                    }
                }
            }
        }

        private static void AddSigns(Node3D coast, TrackPath path, SurfaceTool paint, Material lit)
        {
            SurfaceTool glow = CoastKit.Begin();
            AddGantry(coast, path, 3, 9.0f, new Color(0.96f, 0.42f, 0.36f), path.Name.ToUpperInvariant(), paint);
            foreach (TrackLedge ledge in path.Ledges)
            {
                // Before the ramp, well clear of where you fly.
                AddGantry(coast, path, path.Wrap(ledge.Lip - 38), 9.0f, CornerColor, $"DRAWBRIDGE UP  {ledge.ClearSpeed}+", paint);
            }

            foreach (int turnIn in path.BrakeBoards)
            {
                for (int n = 3; n >= 1; n--)
                {
                    int i = path.Wrap(turnIn - (int)(n * 50 / TrackPath.Step));
                    if (Mathf.Min(Wall(path, i, -1), Wall(path, i, 1)) < 0.0f || Mathf.Min(Wall(path, i + 12, 1), Wall(path, i - 12, 1)) < 0.0f)
                    {
                        continue; // its post would stand in the other route
                    }

                    AddGantry(coast, path, i, 7.5f, BrakeColor, $"BRAKE  {n * 50}", paint);
                }
            }

            if (path.OffRoad)
            {
                AddDropSigns(coast, path, paint);
            }
            else
            {
                for (int i = 0; i < path.Count; i++)
                {
                    if (path.LeftWalls[i] > 0.0f && path.LeftWalls[path.Wrap(i + 1)] == 0.0f)
                    {
                        AddGantry(coast, path, path.Wrap(i - 40), 8.5f, BrakeColor, "<  OPEN EDGE", paint);
                    }
                }
            }

            if (path.Branch == null)
            {
                return;
            }

            AddGantry(coast, path, path.Wrap(path.BranchFrom - 105), 8.5f, AlternateColor, "ALTERNATE ROUTE  >", paint);
            int at = path.Wrap(path.SplitMain - 22);
            float half = path.HalfWidth(at) + 0.8f, middle = half - path.Branch.HalfWidth(0) * 2.0f;
            AddBoard(coast, path, at, -half, middle - 0.2f, 8.5f, EdgeColor, "BRIDGE", paint);
            AddBoard(coast, path, at, middle + 0.2f, half, 8.5f, AlternateColor, "UNDER SEA", paint);
            for (int side = -1; side <= 1; side += 2)
            {
                AddPost(path, at, side * half, 11.0f, side < 0 ? EdgeColor : AlternateColor, paint);
            }

            // The wedge where the two routes part and meet: striped, so it is the first thing you see.
            for (int end = 0; end < 2; end++)
            {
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

            CoastKit.Show(coast, "Wedges", glow, lit);
        }

        /// <summary>A gate over the road with words on it, facing the driver.</summary>
        private static void AddGantry(Node3D coast, TrackPath path, int i, float height, Color color, string text, SurfaceTool paint)
        {
            float half = path.HalfWidth(i) + 0.8f;
            AddPost(path, i, -half, height + 2.8f, White, paint);
            AddPost(path, i, half, height + 2.8f, White, paint);
            AddBoard(coast, path, i, -half, half, height, color, text, paint);
        }

        private static void AddPost(TrackPath path, int i, float x, float height, Color color, SurfaceTool paint)
        {
            AddBox(paint, path.SpawnTransform(i, 0.0f) * CoastKit.Box(new Vector3(x, height * 0.5f, 0.0f), new Vector3(0.6f, height, 0.6f)), color);
        }

        private static void AddBoard(Node3D coast, TrackPath path, int i, float from, float to, float height, Color color, string text, SurfaceTool paint)
        {
            Transform3D t = path.SpawnTransform(i, 0.0f);
            float middle = (from + to) * 0.5f, size = Mathf.Min(1.75f, (to - from) * 1.25f / text.Length);
            AddBox(paint, t * CoastKit.Box(new Vector3(middle, height + 1.4f, 0.0f), new Vector3(to - from, 2.8f, 0.5f)), color);
            AddBox(paint, t * CoastKit.Box(new Vector3(middle, height - 0.1f, 0.0f), new Vector3(to - from, 0.25f, 0.7f)), White);
            AddBox(paint, t * CoastKit.Box(new Vector3(middle, height + 2.9f, 0.0f), new Vector3(to - from, 0.25f, 0.7f)), White);
            coast.AddChild(new Label3D
            {
                Name = "Board", Text = text, FontSize = 128, PixelSize = size / 96.0f, OutlineSize = 0, Shaded = false, Modulate = Colors.White, DoubleSided = false,
                Transform = t * new Transform3D(Basis.Identity, new Vector3(middle, height + 1.4f, 0.3f)),
            });
        }

        private static readonly Vector3[] Corners =
        {
            new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f),
            new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f),
        };

        private static void AddBox(SurfaceTool st, Transform3D t, Color color)
        {
            foreach (var f in new[] { (0, 1, 2, 3), (5, 4, 7, 6), (4, 0, 3, 7), (1, 5, 6, 2), (3, 2, 6, 7), (4, 5, 1, 0) })
            {
                CoastKit.Quad(st, t * Corners[f.Item1], t * Corners[f.Item2], t * Corners[f.Item3], t * Corners[f.Item4], color);
            }
        }
    }
}
