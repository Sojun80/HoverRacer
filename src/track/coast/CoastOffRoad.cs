using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Off-road on a Coast track: the land is drivable (the craft treats it as
    /// off-road, slower and looser), buildings are solid, and the barriers come
    /// away wherever the ground beside the road is level with it and nothing
    /// stands there. They stay where you'd drop, splash or hit something.
    /// </summary>
    public static partial class CoastScenery
    {
        private const int JoinKeep = 40;           // barriers kept this far either side of a fork or join
        private const float Embankment = 14.0f;    // metres from the road edge down (or up) to the ground

        // Filled in by the town (CoastTown.AddLighthouse) and made solid here.
        private static readonly List<Transform3D> _rocks = new List<Transform3D>();

        private static Vector3? _lighthouse;

        // Where an open edge turns into a straight drop, for the OPEN EDGE signs.
        private static readonly List<(int at, int side)> _dropStarts = new List<(int, int)>();

        /// <summary>
        /// Where a barrier came away, a grassy (or sandy) slope from the road edge to
        /// the ground EmbankmentWidth out, so the craft can leave the road and come back
        /// on without dropping off a step or slipping under the road's edge.
        /// </summary>
        private static void AddEmbankments(Node3D coast, TrackPath path, CoastTerrain land, List<Plot> plots, DetailSet surfaces)
        {
            // Solid, drivable ground from the road edge right out to the fence, a building
            // or the land, wherever the side is open. It follows the land where that is
            // higher, and slopes down to it where the road is above it. Only the sea and
            // the bridge are left as real drops.
            SeaY = land.Sea;
            var st = CoastKit.Begin();
            var faces = new List<Vector3>();
            CoastPlace beach = Find(path, CoastKind.Beach);
            var grass = new Color(0.42f, 0.58f, 0.26f);
            var sand = new Color(0.92f, 0.82f, 0.62f);
            const int across = 6;
            for (int side = -1; side <= 1; side += 2)
            {
                // Each sample's row of points across the verge, or null where there is none.
                var rows = new Vector3[path.Count][];
                bool Open(int k) => Wall(path, k, side) == 0.0f && !HasApron(path, k, side);
                for (int k = 0; k < path.Count; k++)
                {
                    // One sample into a barrier or an apron too, so the ground meets it with no slit.
                    if (!Open(k) && !Open(path.Wrap(k - 1)) && !Open(path.Wrap(k + 1))) continue;
                    if (Wall(path, k, side) < 0.0f) continue; // merged with the other route
                    rows[k] = VergeRow(path, k, side, land, plots, across);
                }

                _verges.Add(new Verge { Road = path, Side = side, Rows = rows });
                Vector3[][] normals = VergeNormals(path, rows, across);

                int last = path.Open ? path.Count - 1 : path.Count;
                for (int i = 0; i < last; i++)
                {
                    int j = path.Wrap(i + 1);
                    if (rows[i] == null || rows[j] == null) continue;
                    bool sandy = beach != null && i >= beach.From && i <= beach.To;
                    st.SetColor(sandy ? sand : grass);
                    st.SetUV2(sandy ? Vector2.Right : Vector2.Zero);
                    void Corner(int k, int n)
                    {
                        st.SetNormal(normals[k][n]);
                        st.SetUV(new Vector2(new Vector2(rows[k][n].X - rows[k][0].X, rows[k][n].Z - rows[k][0].Z).Length(), 0.0f));
                        st.AddVertex(rows[k][n]);
                    }

                    for (int n = 0; n < across; n++)
                    {
                        Vector3 a = rows[i][n], b = rows[i][n + 1], c = rows[j][n + 1], d = rows[j][n];
                        Corner(i, n); Corner(i, n + 1); Corner(j, n + 1);
                        Corner(i, n); Corner(j, n + 1); Corner(j, n);
                        faces.AddRange(new[] { a, b, c, a, c, d });
                    }
                }
            }

            if (faces.Count == 0) return;
            ShaderMaterial bank = BankMaterial();
            surfaces.Follow(bank);
            CoastKit.Show(coast, "Embankments", st, bank);
            var body = new StaticBody3D { Name = "EmbankmentBody", CollisionLayer = TrackBuilder.RoadLayer, CollisionMask = 0 };
            body.AddToGroup(TrackBuilder.OffRoadGroup);
            var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
            shape.SetFaces(faces.ToArray());
            body.AddChild(new CollisionShape3D { Shape = shape });
            coast.AddChild(body);
        }

        /// <summary>Smooth normals over the verge, so light runs over it without a crease at every sample.</summary>
        private static Vector3[][] VergeNormals(TrackPath path, Vector3[][] rows, int across)
        {
            var normals = new Vector3[path.Count][];
            for (int i = 0; i < path.Count; i++) normals[i] = new Vector3[across + 1];
            int last = path.Open ? path.Count - 1 : path.Count;
            for (int i = 0; i < last; i++)
            {
                int j = path.Wrap(i + 1);
                if (rows[i] == null || rows[j] == null) continue;
                for (int n = 0; n < across; n++)
                {
                    Vector3 face = (rows[j][n + 1] - rows[i][n]).Cross(rows[i][n + 1] - rows[i][n]);
                    foreach (var (k, m) in new[] { (i, n), (i, n + 1), (j, n + 1), (j, n) }) normals[k][m] += face;
                }
            }

            foreach (Vector3[] row in normals)
            {
                for (int n = 0; n <= across; n++) row[n] = row[n].Normalized();
            }

            return normals;
        }

        private const float VergeMin = 16.0f;   // reaches past where the land's own triangles start
        private const float VergeMax = 30.0f;   // furthest a bank runs down to land well below the road

        /// <summary>The points across the verge at one sample, from the road edge out; null where the side is a real drop.</summary>
        private static Vector3[] VergeRow(TrackPath path, int k, int side, CoastTerrain land, List<Plot> plots, int across)
        {
            Vector3 p = path.Points[k];
            Vector3 right = CoastKit.Flat(path.Rights[k]) * side;
            float edge = path.HalfWidth(k);
            Vector3 Out(float d) => p + right * (edge + d);
            float H(float d) { Vector3 q = Out(d); return land.Height(q.X, q.Z); }

            // The sea right beside, or the bridge: a real drop.
            if (H(3.0f) < land.Sea + 0.5f || !land.OnGround(path, k) && path.Places.Exists(pl => pl.Kind == CoastKind.Bridge && k >= pl.From && k <= pl.To)) return null;

            float fence = _fences.TryGetValue(path, out var plan) ? plan[side < 0 ? 0 : 1, k] : -1.0f;
            float reach;
            if (fence > 0.0f)
            {
                reach = fence; // right up to the fence's foot
            }
            else
            {
                reach = Mathf.Min(BuildingReach(path, k, side, plots), VergeMin);
                float drop = p.Y - H(reach);
                if (reach >= VergeMin && drop > 3.0f) reach = Mathf.Min(VergeMax, Mathf.Max(VergeMin, drop * 1.3f));
                // Beside a tunnel mouth the land has the bore cut out of it: carry the ground further.
                bool mouth = path.Places.Exists(pl => (pl.Kind == CoastKind.Tunnel || pl.Kind == CoastKind.GlassTunnel) && ((k >= pl.From - 12 && k < pl.From) || (k > pl.To && k <= pl.To + 12)));
                if (reach >= VergeMin && mouth) reach = VergeMax;
                // Never out over the sea: stop at the shore.
                while (reach > 3.0f && H(reach) < land.Sea + 0.3f) reach -= 1.0f;
            }

            Vector3 roadEdge = p + path.Rights[k] * side * edge - path.Ups[k] * 0.05f;
            float footY = H(reach) + 0.12f;
            var row = new Vector3[across + 1];
            row[0] = roadEdge;
            for (int n = 1; n <= across; n++)
            {
                float t = n / (float)across, d = reach * t;
                float slope = Mathf.Lerp(roadEdge.Y, footY, Mathf.SmoothStep(0.0f, 1.0f, t));
                Vector3 q = Out(d);
                // Follow the land where it is higher than the slope (no slit under a hump).
                row[n] = new Vector3(q.X, Mathf.Max(slope, H(d) + 0.12f), q.Z);
            }

            return row;
        }

        /// <summary>How far out from the road edge before the ground meets a building (or VergeMin if none).</summary>
        private static float BuildingReach(TrackPath path, int k, int side, List<Plot> plots)
        {
            Vector3 p = path.Points[k];
            Vector3 right = CoastKit.Flat(path.Rights[k]) * side;
            float edge = path.HalfWidth(k);
            var near = plots.FindAll(pl => pl.DistanceTo(new Vector2(p.X, p.Z)) < edge + VergeMin + 4.0f);
            for (float d = 0.5f; d <= VergeMin; d += 0.5f)
            {
                Vector3 q = p + right * (edge + d);
                if (near.Exists(pl => pl.DistanceTo(new Vector2(q.X, q.Z)) < 0.3f)) return Mathf.Max(d, 1.0f); // into the building's solid box
            }

            return VergeMin;
        }

        /// <summary>How far out from the road edge the bank may run here before it would reach a building's barrier.</summary>
        private static float EmbankmentReach(TrackPath path, int k, int side, List<Plot> plots)
        {
            Vector3 p = path.Points[k];
            Vector3 right = CoastKit.Flat(path.Rights[k]) * side;
            float edge = path.HalfWidth(k);
            var near = new List<Plot>();
            foreach (Plot plot in plots)
            {
                if (plot.DistanceTo(new Vector2(p.X, p.Z)) < edge + Embankment + 4.0f) near.Add(plot);
            }

            for (float d = 1.0f; d <= Embankment; d += 0.5f)
            {
                Vector3 q = p + right * (edge + d);
                foreach (Plot plot in near)
                {
                    if (plot.DistanceTo(new Vector2(q.X, q.Z)) < RingSetback + 0.8f) return Mathf.Max(d - 0.5f, MinBank);
                }
            }

            return Embankment;
        }

        private const float MinBank = 1.5f;   // shortest bank, right in front of a building by the road

        private static bool Reachable(Vector3 foot, Vector3 edge)
        {
            return foot.Y > edge.Y - EmbankDrop && foot.Y < edge.Y + 3.0f && foot.Y > SeaY + 0.5f;
        }

        private const float EmbankDrop = 6.0f;   // deepest drop an embankment runs down to
        private static float SeaY;

        private static void OpenBarriers(TrackPath path, CoastTerrain land, List<Plot> plots, TrackPath main)
        {
            // Open is the default: a barrier stays only where leaving the road would
            // break the game. Falling off an edge or into the sea isn't a reason, since
            // being put back on the road is the price of that.
            var keep = new bool[2, path.Count];
            for (int i = 0; i < path.Count; i++)
            {
                for (int s = 0; s < 2; s++)
                {
                    int side = s == 0 ? -1 : 1;
                    float wall = side < 0 ? path.LeftWalls[i] : path.RightWalls[i];
                    if (wall <= 0.0f || HasApron(path, i, side))
                    {
                        continue; // already open, or merged with the other route
                    }

                    keep[s, i] = MustKeep(path, i, side, land, main);
                }
            }

            for (int s = 0; s < 2; s++)
            {
                // A barrier left too short to guide anything is just a snag: open it too.
                for (int i = 0; i < path.Count;)
                {
                    if (!keep[s, i]) { i++; continue; }
                    int start = i;
                    while (i < path.Count && keep[s, i]) i++;
                    if (i - start < MinKeep && !InTube(path, start)) for (int k = start; k < i; k++) keep[s, k] = false;
                }

                for (int i = 0; i < path.Count; i++)
                {
                    if (keep[s, i]) continue;
                    if (s == 0 && path.LeftWalls[i] > 0.0f) path.LeftWalls[i] = 0.0f;
                    if (s == 1 && path.RightWalls[i] > 0.0f) path.RightWalls[i] = 0.0f;
                }
            }

            // Open edges that drop away (no embankment down to the ground): sign where each
            // long one begins.
            SeaY = land.Sea;
            if (path != main) return;
            _dropStarts.Clear();
            for (int side = -1; side <= 1; side += 2)
            {
                var drop = new bool[path.Count];
                for (int i = 0; i < path.Count; i++)
                {
                    if (Wall(path, i, side) != 0.0f) continue;
                    Vector3 edge = path.Points[i] + path.Rights[i] * side * path.HalfWidth(i);
                    Vector3 q = path.Points[i] + CoastKit.Flat(path.Rights[i]) * side * (path.HalfWidth(i) + Embankment);
                    drop[i] = HasApron(path, i, side) ? false : !Reachable(new Vector3(q.X, land.Height(q.X, q.Z) + 0.15f, q.Z), edge);
                }

                int last = -1000;
                for (int i = 1; i < path.Count; i++)
                {
                    if (!drop[i] || drop[i - 1]) continue;
                    int run = 0;
                    while (i + run < path.Count && drop[i + run]) run++;
                    // Not right by the route boards at the fork, where it would just add clutter.
                    bool byFork = path.Branch != null && Mathf.Abs(i - 12 - (path.SplitMain - 22)) < 70;
                    if (run >= 30 && i - last > 120 && !byFork)
                    {
                        _dropStarts.Add((i, side));
                        last = i;
                    }
                }
            }
        }

        private static void AddDropSigns(Node3D coast, TrackPath path, SurfaceTool paint)
        {
            foreach (var (at, side) in _dropStarts)
            {
                // Just before the edge opens onto the drop, so it's in view as it starts.
                AddGantry(coast, path, path.Wrap(at - 12), 8.5f, BrakeColor, side < 0 ? "<  OPEN EDGE" : "OPEN EDGE  >", paint);
            }
        }

        private const int ForkKeep = 20;       // samples of barrier kept where the routes part or meet
        private const int MinKeep = 12;        // shortest barrier worth keeping (samples)
        private const int MouthKeep = 10;      // barrier kept this far outside a tunnel mouth, flush with it
        private const float OtherRoadReach = 10.0f;
        private const float LandOnDrop = 15.0f;

        /// <summary>Solid faces with no body of their own: what shuts the ways round the walls of the tunnel under the sea.</summary>
        private static readonly List<Vector3> _shut = new List<Vector3>();

        private static void Shut(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { _shut.AddRange(new[] { a, b, c, a, c, d }); }

        private static void AddShutBody(Node3D coast)
        {
            if (_shut.Count == 0) return;
            var body = new StaticBody3D { Name = "TunnelEnds", CollisionLayer = TrackBuilder.WallLayer, CollisionMask = 0, PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.05f, Bounce = 0.0f } };
            var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
            shape.SetFaces(_shut.ToArray());
            body.AddChild(new CollisionShape3D { Shape = shape });
            coast.AddChild(body);
        }

        /// <summary>True inside a tunnel (on the headland or under the sea).</summary>
        private static bool InTube(TrackPath path, int i)
        {
            return path.Places.Exists(p => (p.Kind == CoastKind.Tunnel || p.Kind == CoastKind.GlassTunnel) && i >= p.From && i <= p.To);
        }

        private static bool MustKeep(TrackPath path, int i, int side, CoastTerrain land, TrackPath main)
        {
            // Tunnels (the barrier is invisible there, flush with the tunnel wall) and the
            // approach to each mouth, so the edge meets the tunnel cleanly; buildings you
            // drive through.
            foreach (CoastPlace place in path.Places)
            {
                bool tube = place.Kind == CoastKind.Tunnel || place.Kind == CoastKind.GlassTunnel;
                // Into a tunnel: a short barrier so the edge meets the mouth without a snag.
                // Out of one: nothing, the road opens up as soon as you leave.
                if ((tube && i >= place.From - (path.WallTunnelEntries ? MouthKeep : 0) && i <= place.To) ||
                    ((place.Kind == CoastKind.Aquarium || place.Kind == CoastKind.GrandHotel) && i >= place.From && i <= place.To))
                {
                    return true;
                }
            }

            // Help on sharp turns: the outside of each braking corner.
            if (path.WallSharpTurns)
            {
                foreach (TrackCorner c in path.Corners)
                {
                    if (c.Braking && side == -c.Direction && i >= c.From - 15 && i <= c.To + 10) return true;
                }
            }

            // Where the two routes part or meet, the side facing the other one, for a short
            // way, so the wedge between them is a clean point and not a snag.
            if (main.Branch != null)
            {
                TrackPath other = path == main ? main.Branch : main;
                int split = path == main ? main.SplitMain : main.SplitBranch, meet = path == main ? main.MeetMain : main.MeetBranch;
                if ((i >= split && i < split + ForkKeep) || (i > meet - ForkKeep && i <= meet))
                {
                    Vector3 p0 = path.Points[i];
                    for (int k = 0; k < other.Count; k += 3)
                    {
                        Vector3 d = other.Points[k] - p0;
                        if (d.Length() < 60.0f && d.Dot(path.Rights[i]) * side > 0.0f) return true;
                    }
                }
            }

            // Another road a short drop below (not the one under the sea, which the water
            // covers): leaving here would land you on it. From higher up you're put back
            // before you land, so that's just a fall.
            Vector3 p = path.Points[i];
            float edge = path.HalfWidth(i);
            foreach (TrackPath road in path.Branch != null ? new[] { path, path.Branch } : new[] { path })
            {
                for (int k = 0; k < road.Count; k += 2)
                {
                    Vector3 o = road.Points[k];
                    if (o.Y < land.Sea) continue;
                    if (road == path && Mathf.Abs(path.Wrap(k - i + path.Count / 2) - path.Count / 2) < 80) continue; // this same stretch, climbing or falling
                    Vector3 d = o - p;
                    if (d.Y < -3.0f && d.Y > -LandOnDrop && d.Dot(path.Rights[i]) * side > 0.0f && new Vector2(d.X, d.Z).Length() < edge + OtherRoadReach + road.HalfWidth(k))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool NearFork(TrackPath path, int i)
        {
            if (path.Branch == null) return false;
            return (i > path.BranchFrom - JoinKeep && i < path.SplitMain + JoinKeep) || (i > path.MeetMain - JoinKeep && i < path.BranchTo + JoinKeep);
        }

        /// <summary>
        /// Under every barrier, a solid skirt from the road edge down, so a craft on the
        /// ground below the road can't slip in underneath it.
        /// </summary>
        private static void AddSkirts(Node3D coast, TrackPath[] roads)
        {
            var faces = new List<Vector3>();
            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Segments; i++)
                {
                    int j = road.Wrap(i + 1);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float wi = Wall(road, i, side), wj = Wall(road, j, side);
                        if (wi <= 0.0f || wj <= 0.0f) continue;
                        Vector3 a = road.Points[i] + road.Rights[i] * side * road.HalfWidth(i) + road.Ups[i] * 0.3f;
                        Vector3 b = road.Points[j] + road.Rights[j] * side * road.HalfWidth(j) + road.Ups[j] * 0.3f;
                        Vector3 c = b + Vector3.Down * 10.0f, d = a + Vector3.Down * 10.0f;
                        faces.AddRange(new[] { a, b, c, a, c, d });
                    }
                }
            }

            var body = new StaticBody3D { Name = "Skirts", CollisionLayer = TrackBuilder.WallLayer, CollisionMask = 0, PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.05f, Bounce = 0.0f } };
            var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
            shape.SetFaces(faces.ToArray());
            body.AddChild(new CollisionShape3D { Shape = shape });
            coast.AddChild(body);
        }

        /// <summary>Solid ground to drive on off the road, and solid buildings.</summary>
        private static void AddOffRoadGround(Node3D coast, TrackPath path, TrackPath[] roads, CoastTerrain land, List<Plot> plots, List<Vector3> trees, DetailSet surfaces)
        {
            // Road samples by 16 m cell, to keep the ground out from under and just beside the road.
            var cells = new Dictionary<(int, int), List<(Vector3 p, float half)>>();
            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Count; i++)
                {
                    var key = (Mathf.FloorToInt(road.Points[i].X / 16.0f), Mathf.FloorToInt(road.Points[i].Z / 16.0f));
                    if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<(Vector3, float)>();
                    list.Add((road.Points[i], road.HalfWidth(i)));
                }
            }

            bool AwayFromRoad(Vector3 c)
            {
                int cx = Mathf.FloorToInt(c.X / 16.0f), cz = Mathf.FloorToInt(c.Z / 16.0f);
                for (int x = cx - 2; x <= cx + 2; x++)
                {
                    for (int z = cz - 2; z <= cz + 2; z++)
                    {
                        if (!cells.TryGetValue((x, z), out var list)) continue;
                        foreach (var (p, half) in list)
                        {
                            // Right under or beside a road and near its height: leave it to the road (land well below an elevated road stays solid).
                            if (new Vector2(c.X - p.X, c.Z - p.Z).Length() < half + 2.0f && c.Y > p.Y - 2.5f && c.Y < p.Y + 3.0f) return false;
                        }
                    }
                }

                return true;
            }

            var faces = land.DrivableFaces(AwayFromRoad);
            if (faces.Count > 0)
            {
                var ground = new StaticBody3D { Name = "OffRoadGround", CollisionLayer = TrackBuilder.RoadLayer, CollisionMask = 0, PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.15f, Bounce = 0.0f } };
                ground.AddToGroup(TrackBuilder.OffRoadGroup);
                var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
                shape.SetFaces(faces.ToArray());
                ground.AddChild(new CollisionShape3D { Shape = shape });
                coast.AddChild(ground);
            }

            _fences.Clear();
            foreach (TrackPath road in roads) _fences[road] = PlanFence(road, roads, land, plots, trees);
            foreach (TrackPath road in roads) AddEmbankments(coast, road, land, plots, surfaces);
            AddSkirts(coast, roads);

            bool NearRoad(Vector3 c, float pad)
            {
                int cx = Mathf.FloorToInt(c.X / 16.0f), cz = Mathf.FloorToInt(c.Z / 16.0f);
                for (int x = cx - 2; x <= cx + 2; x++)
                {
                    for (int z = cz - 2; z <= cz + 2; z++)
                    {
                        if (!cells.TryGetValue((x, z), out var list)) continue;
                        foreach (var (p, half) in list)
                        {
                            if (new Vector2(c.X - p.X, c.Z - p.Z).Length() < half + pad && Mathf.Abs(c.Y - p.Y) < 8.0f) return true;
                        }
                    }
                }

                return false;
            }


            // Buildings: a solid box on each plot that keeps clear of every road, and a
            // low barrier round the ones near the road, set back from them, so the grass
            // in front stays open.
            var walls = new StaticBody3D { Name = "Buildings", CollisionLayer = TrackBuilder.WallLayer, CollisionMask = 0, PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.05f, Bounce = 0.0f } };
            foreach (Plot plot in plots)
            {
                bool onRoad = false;
                foreach (TrackPath road in roads)
                {
                    for (int i = 0; i < road.Count && !onRoad; i += 2)
                    {
                        // Only a building the road runs through (the hotel) goes without; one
                        // beside the road is solid even if it stands right at the edge.
                        onRoad = plot.DistanceTo(new Vector2(road.Points[i].X, road.Points[i].Z)) < 0.5f && Mathf.Abs(land.Height(plot.Centre.X, plot.Centre.Y) - road.Points[i].Y) < 12.0f;
                    }
                }

                if (onRoad) continue;
                if (_lighthouse.HasValue && plot.DistanceTo(new Vector2(_lighthouse.Value.X, _lighthouse.Value.Z)) < 0.01f &&
                    plot.Centre.DistanceTo(new Vector2(_lighthouse.Value.X, _lighthouse.Value.Z)) < 1.0f)
                {
                    continue; // the lighthouse and its rocks get their own shapes below
                }

                float foot = land.Height(plot.Centre.X, plot.Centre.Y) - 3.0f;
                var along = new Vector3(plot.Along.X, 0.0f, plot.Along.Y);
                var across = new Vector3(-plot.Along.Y, 0.0f, plot.Along.X);
                walls.AddChild(new CollisionShape3D
                {
                    Shape = new BoxShape3D { Size = new Vector3(plot.HalfLength * 2.0f, 30.0f, plot.HalfDepth * 2.0f) },
                    Transform = new Transform3D(new Basis(along, Vector3.Up, across), new Vector3(plot.Centre.X, foot + 15.0f, plot.Centre.Y)),
                });
            }

            // The lighthouse tower and the boulders round its foot: solid, with gaps
            // between them for a brave line across the corner.
            if (_lighthouse.HasValue)
            {
                Vector3 c = _lighthouse.Value;
                walls.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 7.5f, Height = 60.0f }, Position = c + Vector3.Up * 28.0f });
            }

            // The boulders in the other cuts too.
            {
                foreach (Transform3D rock in _rocks)
                {
                    var points = new List<Vector3>();
                    for (int ring2 = -2; ring2 <= 2; ring2++)
                    {
                        float y = ring2 / 2.0f * 0.5f, r = Mathf.Sqrt(Mathf.Max(0.25f - y * y, 0.0f)) * 0.9f;
                        for (int k = 0; k < 7; k++)
                        {
                            float a2 = Mathf.Tau * k / 7.0f;
                            points.Add(rock * new Vector3(Mathf.Cos(a2) * r, y, Mathf.Sin(a2) * r));
                        }
                    }

                    // Down to the ground under it, so nothing slips beneath.
                    points.Add(rock.Origin + Vector3.Down * 3.0f);
                    walls.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = points.ToArray() } });
                }
            }

            coast.AddChild(walls);
            foreach (TrackPath road in roads) AddFence(coast, road, land, _fences[road], NearRoad, surfaces);
        }

        private const float RingSetback = 2.0f;   // gap between a building and the fence in front of it

        // ---- The track fence ---------------------------------------------
        // Where the track runs past buildings (and the trees in front of them), one
        // continuous blue and white fence follows the line of the road, set back from
        // it and close to what it protects, with open grass or sand in between.

        private static readonly Dictionary<TrackPath, float[,]> _fences = new Dictionary<TrackPath, float[,]>();
        private const float FenceReach = 40.0f;    // buildings this far beyond the road edge get a fence
        private const float FenceMin = 3.0f;       // nearest the fence comes to the road edge
        private const float TreeRoom = 1.6f;       // gap kept in front of a tree trunk
        private const float FenceHeight = 2.6f;    // top of the clear panel above the higher of road edge and ground
        private const float FenceSolid = 1.2f;     // the solid blue and white part

        /// <summary>For each sample and side, how far out from the road edge the fence stands (-1 for none).</summary>
        private static float[,] PlanFence(TrackPath path, TrackPath[] roads, CoastTerrain land, List<Plot> plots, List<Vector3> trees)
        {
            var plan = new float[2, path.Count];
            Vector2? lighthouse = _lighthouse.HasValue ? new Vector2(_lighthouse.Value.X, _lighthouse.Value.Z) : (Vector2?)null;
            var guarded = new List<Plot>();
            foreach (Plot plot in plots)
            {
                if (lighthouse.HasValue && plot.Centre.DistanceTo(lighthouse.Value) < 1.0f) continue; // its corner stays open
                bool through = false;
                foreach (TrackPath road in roads)
                {
                    for (int i = 0; i < road.Count && !through; i += 2) through = plot.DistanceTo(new Vector2(road.Points[i].X, road.Points[i].Z)) < 0.5f;
                }

                if (!through) guarded.Add(plot);
            }

            for (int s = 0; s < 2; s++)
            {
                int side = s == 0 ? -1 : 1;
                var raw = new float[path.Count];
                for (int i = 0; i < path.Count; i++)
                {
                    raw[i] = -1.0f;
                    if (Wall(path, i, side) != 0.0f || HasApron(path, i, side)) continue;
                    Vector3 p = path.Points[i];
                    Vector3 right = CoastKit.Flat(path.Rights[i]) * side;
                    float edge = path.HalfWidth(i);
                    var p2 = new Vector2(p.X, p.Z);
                    var near = guarded.FindAll(pl => pl.DistanceTo(p2) < edge + FenceReach + 4.0f && Mathf.Abs(land.Height(pl.Centre.X, pl.Centre.Y) - p.Y) < 14.0f);
                    if (near.Count == 0) continue;
                    var nearTrees = trees.FindAll(t => new Vector2(t.X - p.X, t.Z - p.Z).Length() < edge + FenceReach + 4.0f && Mathf.Abs(t.Y - p.Y) < 14.0f);
                    for (float d = 0.5f; d <= FenceReach; d += 0.5f)
                    {
                        Vector3 q = p + right * (edge + d);
                        var q2 = new Vector2(q.X, q.Z);
                        bool hit = near.Exists(pl => pl.DistanceTo(q2) < RingSetback) || nearTrees.Exists(t => new Vector2(t.X - q.X, t.Z - q.Z).Length() < TreeRoom);
                        if (hit) { raw[i] = d; break; }
                    }
                }

                // Smooth: never further out than anything close along the road, then
                // eased, so the fence runs in a calm line rather than in and out of gaps.
                var near6 = new float[path.Count];
                for (int i = 0; i < path.Count; i++)
                {
                    float m = float.MaxValue;
                    for (int k = -6; k <= 6; k++)
                    {
                        float r = raw[path.Wrap(i + k)];
                        if (r > 0.0f) m = Mathf.Min(m, r);
                    }

                    near6[i] = m == float.MaxValue || Wall(path, i, side) != 0.0f ? -1.0f : m;
                }

                // Close short gaps, so it's one run past a row of buildings.
                for (int i = 0; i < path.Count;)
                {
                    if (near6[i] > 0.0f) { i++; continue; }
                    int a = i;
                    while (i < path.Count && near6[i] <= 0.0f) i++;
                    if (a > 0 && i < path.Count && i - a < 16)
                    {
                        bool walled = false;
                        for (int k = a; k < i; k++) walled |= Wall(path, k, side) != 0.0f;
                        if (!walled) for (int k = a; k < i; k++) near6[k] = Mathf.Lerp(near6[a - 1], near6[i], (k - a + 1) / (float)(i - a + 1));
                    }
                }

                for (int i = 0; i < path.Count; i++)
                {
                    if (near6[i] <= 0.0f) { plan[s, i] = -1.0f; continue; }
                    float sum = 0.0f; int n = 0;
                    for (int k = -3; k <= 3; k++)
                    {
                        float r = near6[path.Wrap(i + k)];
                        if (r > 0.0f) { sum += r; n++; }
                    }

                    plan[s, i] = Mathf.Max(sum / n - 0.5f, FenceMin);
                }

                // A run too short to read as a fence is left out.
                for (int i = 0; i < path.Count;)
                {
                    if (plan[s, i] <= 0.0f) { i++; continue; }
                    int a = i;
                    while (i < path.Count && plan[s, i] > 0.0f) i++;
                    if (i - a < 8) for (int k = a; k < i; k++) plan[s, k] = -1.0f;
                }
            }

            return plan;
        }

        private static void AddFence(Node3D coast, TrackPath path, CoastTerrain land, float[,] plan, System.Func<Vector3, float, bool> nearRoad, DetailSet surfaces)
        {
            // Like the track's other barriers: a solid blue and white wall with a clear
            // panel on top, so it stops you without hiding the road ahead in a bend. Its
            // top is always FenceHeight above the higher of the road edge and the ground.
            var st = CoastKit.Begin();
            var glass = CoastKit.Begin();
            var faces = new List<Vector3>();
            var blue = new Color(0.10f, 0.42f, 0.82f);
            var white = new Color(0.95f, 0.95f, 0.95f);
            for (int s = 0; s < 2; s++)
            {
                int side = s == 0 ? -1 : 1;
                (Vector3 foot, float baseY) At(int k)
                {
                    Vector3 q = path.Points[k] + CoastKit.Flat(path.Rights[k]) * side * (path.HalfWidth(k) + plan[s, k]);
                    float ground = land.Height(q.X, q.Z);
                    float roadEdge = (path.Points[k] + path.Rights[k] * side * path.HalfWidth(k)).Y;
                    return (new Vector3(q.X, ground - 0.8f, q.Z), Mathf.Max(ground, roadEdge));
                }

                int last = path.Open ? path.Count - 1 : path.Count;
                for (int i = 0; i < last; i++)
                {
                    int j = path.Wrap(i + 1);
                    if (plan[s, i] <= 0.0f || plan[s, j] <= 0.0f) continue;
                    var (fa, ba) = At(i);
                    var (fb, bb) = At(j);
                    if (fa.Y < land.Sea - 0.5f || fb.Y < land.Sea - 0.5f) continue;
                    var mid = new Vector3((fa.X + fb.X) * 0.5f, (ba + bb) * 0.5f, (fa.Z + fb.Z) * 0.5f);
                    if (nearRoad(mid, 1.0f) || nearRoad(new Vector3(fa.X, ba, fa.Z), 0.6f) || nearRoad(new Vector3(fb.X, bb, fb.Z), 0.6f)) continue; // never on a road
                    Vector3 acrossV = CoastKit.Flat(path.Rights[i]) * side * 0.25f;
                    Vector3 Lv(Vector3 f, float y) => new Vector3(f.X, y, f.Z);
                    Vector3 a0 = fa, b0 = fb, a1 = Lv(fa, ba + FenceSolid), b1 = Lv(fb, bb + FenceSolid), a2 = Lv(fa, ba + FenceHeight), b2 = Lv(fb, bb + FenceHeight);
                    Color col = (i / 2) % 2 == 0 ? blue : white;
                    CoastKit.Quad(st, a0 - acrossV, a1 - acrossV, b1 - acrossV, b0 - acrossV, col);
                    CoastKit.Quad(st, a0 + acrossV, a1 + acrossV, b1 + acrossV, b0 + acrossV, col);
                    CoastKit.Quad(st, a1 - acrossV, a1 + acrossV, b1 + acrossV, b1 - acrossV, white);
                    bool startCap = plan[s, path.Wrap(i - 1)] <= 0.0f, endCap = plan[s, path.Wrap(j + 1)] <= 0.0f;
                    if (startCap) CoastKit.Quad(st, a0 - acrossV, a1 - acrossV, a1 + acrossV, a0 + acrossV, white);
                    if (endCap) CoastKit.Quad(st, b0 - acrossV, b1 - acrossV, b1 + acrossV, b0 + acrossV, white);
                    // The clear panel: a coloured line along its foot, fading up.
                    CoastKit.Fade(glass, a1, b1, Lv(fa, ba + FenceSolid + 0.35f), Lv(fb, bb + FenceSolid + 0.35f), new Color(blue, 0.75f), new Color(blue, 0.3f));
                    CoastKit.Fade(glass, Lv(fa, ba + FenceSolid + 0.35f), Lv(fb, bb + FenceSolid + 0.35f), a2, b2, new Color(0.75f, 0.95f, 1.0f, 0.22f), new Color(0.8f, 0.97f, 1.0f, 0.10f));
                    CoastKit.Quad(st, a2 - acrossV * 0.3f, a2 + acrossV * 0.3f, b2 + acrossV * 0.3f, b2 - acrossV * 0.3f, white); // a thin rail along the top
                    Vector3 top = Vector3.Up * 0.3f;
                    faces.AddRange(new[] { a0, a2 + top, b2 + top, a0, b2 + top, b0 });
                }
            }

            if (faces.Count == 0) return;
            RoadSurface.Show(surfaces, coast, "TrackFence", st, CoastKit.Paint(), MasonryMaterial(), true);
            CoastKit.Show(coast, "TrackFenceGlass", glass, CoastKit.Outdoors(1.0f, true));
            var body = new StaticBody3D { Name = "TrackFenceBody", CollisionLayer = TrackBuilder.WallLayer, CollisionMask = 0, PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.05f, Bounce = 0.0f } };
            var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
            shape.SetFaces(faces.ToArray());
            body.AddChild(new CollisionShape3D { Shape = shape });
            coast.AddChild(body);
        }

    }
}
