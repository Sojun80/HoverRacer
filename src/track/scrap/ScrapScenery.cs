using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Builds everything round a Scrap track (Rustfall Waste City): the ground and its paved short cuts, steel bowls,
    /// rails, bridges and the flood. ScrapMachines adds the heavy equipment, ScrapProps the heaps of scrap,
    /// and TurnSigns the signs.
    /// </summary>
    public static partial class ScrapScenery
    {
        private const float VergeReach = 9.0f;
        private const int Across = 4, Stretch = 60;

        internal static readonly Color Rust = new Color(0.42f, 0.20f, 0.10f), Steel = new Color(0.34f, 0.37f, 0.40f), Dark = new Color(0.12f, 0.13f, 0.15f), Yellow = new Color(0.93f, 0.62f, 0.08f), Teal = new Color(0.13f, 0.36f, 0.38f);

        public static void Build(Node3D root, TrackPath path, DetailSet surfaces)
        {
            var city = new Node3D { Name = "ScrapCity" };
            root.AddChild(city);
            TrackPath[] roads = path.Branch != null ? new[] { path, path.Branch } : new[] { path };
            path.OpenJunctions = true;
            var land = new ScrapTerrain(path, roads);
            Material ground = LandMaterial();
            land.AddTo(city, ground);
            AddVerges(city, land, ground);
            SnowScenery.AddBody(city, "OpenGround", land.DrivableFaces(p => ClearOfRoad(land, p)), TrackBuilder.RoadLayer, TrackBuilder.OffRoadGroup, 0.15f);
            AddCuts(city, land);

            StandardMaterial3D paint = CoastKit.Paint(0.7f), lit = CoastKit.Glow();
            Material plate = PlateMaterial();
            foreach (TrackPath road in roads)
            {
                for (int from = 0; from < road.Segments; from += Stretch)
                {
                    SurfaceTool steel = CoastKit.Begin(), glow = CoastKit.Begin(), bowl = CoastKit.Begin();
                    for (int i = from; i < Mathf.Min(from + Stretch, road.Segments); i++)
                    {
                        AddRails(road, i, steel, glow);
                        AddBowl(road, i, land, bowl, steel, glow);
                        AddDeck(road, i, land, steel);
                        AddLip(road, i, steel, glow);
                        AddPosts(road, i, steel, glow);
                    }

                    CoastKit.Show(city, "Rails", steel, paint, true);
                    CoastKit.Show(city, "RailLights", glow, lit);
                    CoastKit.Show(city, "Bowl", bowl, plate, true);
                }
            }

            AddSkirts(city, roads, land);
            AddFlood(city, land);
            var machines = new ScrapMachines(city, path, land);
            machines.Place(paint, lit);
            var signs = new List<(Vector2 at, float room)>();
            AddSigns(city, path, land, machines.Taken, signs, paint, lit);
            new ScrapProps(city, path, land, machines.Taken, signs).Place(paint, lit);
            city.AddChild(new ScrapRain(roads) { Name = "Rain" });
            _cellsOf = null;
            _cells = null;
        }

        private static float Wall(TrackPath path, int i, int side) { i = path.Wrap(i); return side < 0 ? path.LeftWalls[i] : path.RightWalls[i]; }

        /// <summary>True where an alternate route is still entirely on the main road, so it has no surface of its own.</summary>
        private static bool Trimmed(TrackPath path, int i)
        {
            int j = path.Wrap(i + 1);
            return path.LeftEdge[i] + path.HalfWidth(i) < 0.05f && path.LeftEdge[j] + path.HalfWidth(j) < 0.05f;
        }

        // ---- Ground beside the road -------------------------------------------

        /// <summary>Ground from the edge of every road and short cut down to the land: nothing to drop off, and a way back on.</summary>
        private static void AddVerges(Node3D city, ScrapTerrain land, Material ground)
        {
            var faces = new List<Vector3>();
            foreach (ScrapTerrain.Strip s in land.Strips)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var rows = new Vector3[s.Count][];
                    for (int k = 0; k < s.Count; k++) rows[k] = VergeRow(land, s, k, side);
                    bool loop = s.Road != null && !s.Road.Open;
                    for (int from = 0; from < s.Count; from += Stretch)
                    {
                        SurfaceTool st = CoastKit.Begin();
                        for (int i = from; i < Mathf.Min(from + Stretch, loop ? s.Count : s.Count - 1); i++)
                        {
                            int j = (i + 1) % s.Count;
                            if (rows[i] == null || rows[j] == null) continue;
                            Vector3 along = s.Points[j] - s.Points[i];
                            for (int n = 0; n < Across; n++)
                            {
                                Vector3 a = rows[i][n], b = rows[i][n + 1], c = rows[j][n + 1], d = rows[j][n];
                                SnowScenery.AddFace(faces, a, b, c, d);
                                Vector3 up = (b - a).Cross(along * side).Normalized();
                                if (up.Y < 0.0f) up = -up;
                                foreach (Vector3 p in new[] { a, b, c, a, c, d })
                                {
                                    st.SetNormal(up);
                                    st.SetColor(land.Tint(p));
                                    st.AddVertex(p);
                                }
                            }
                        }

                        CoastKit.Show(city, "Verge", st, ground);
                    }
                }
            }

            SnowScenery.AddBody(city, "VergeBody", faces, TrackBuilder.RoadLayer, TrackBuilder.OffRoadGroup, 0.15f);
        }

        /// <summary>One line of ground out from an edge, or null where there is no ground of its own there.</summary>
        private static Vector3[] VergeRow(ScrapTerrain land, ScrapTerrain.Strip s, int k, int side)
        {
            if (s.Clear[k]) return null;
            Vector3 right = CoastKit.Flat(s.Rights[k]) * side, start = s.Points[k] + s.Rights[k] * side * s.Half[k];
            if (s.Road != null)
            {
                if (s.Road.HasTube(k))
                {
                    TubeSlice slice = s.Road.Tubes[k];
                    if (slice.Curl(side) > 0.75f) return null; // a wall: the ground ends at its foot
                    start = s.Road.TubePoint(k, side * slice.Reach(side));
                }
                // One sample on past where the other route takes over, so the two banks overlap.
                else if (Wall(s.Road, k, side) < 0.0f && Wall(s.Road, k - 1, side) < 0.0f && Wall(s.Road, k + 1, side) < 0.0f) return null;
                start -= s.Road.Ups[k] * 0.05f;
            }
            else if (OnRoad(land, start)) return null;
            else start += Vector3.Down * 0.04f;

            float reach = VergeReach;
            foreach (ScrapTerrain.Strip other in land.Strips)
            {
                if (other.Road == null) continue; // a short cut lies on top of the bank
                for (int i = 0; i < other.Count; i += 2)
                {
                    if (other == s && Mathf.Abs((i - k + s.Count + s.Count / 2) % s.Count - s.Count / 2) < 30) continue;
                    Vector3 q = other.Points[i];
                    if (Mathf.Abs(q.Y - start.Y) > 5.0f) continue;
                    var to = new Vector3(q.X - start.X, 0.0f, q.Z - start.Z);
                    float ahead = to.Dot(right);
                    if (ahead <= 0.0f || ahead > reach + other.Half[i] || (to - right * ahead).Length() > 3.0f) continue;
                    reach = Mathf.Min(reach, Mathf.Max(ahead - other.Half[i] - 0.5f, 0.6f));
                }
            }

            float foot = land.Height(start + right * reach) + 0.12f;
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

        private static bool OnRoad(ScrapTerrain land, Vector3 p)
        {
            foreach (ScrapTerrain.Strip s in land.Strips)
            {
                if (s.Road == null) continue;
                for (int i = 0; i < s.Count; i++)
                {
                    Vector3 off = p - s.Points[i];
                    if (Mathf.Abs(off.Y) < 5.0f && Mathf.Abs(off.Dot(s.Road.Tangents[i])) <= TrackPath.Step && Mathf.Abs(off.Dot(s.Rights[i])) < s.Half[i]) return true;
                }
            }

            return false;
        }

        private static Dictionary<(int, int), List<(Vector3 p, float half)>> _cells;
        private static ScrapTerrain _cellsOf;

        /// <summary>False for ground that would stick up into a road.</summary>
        private static bool ClearOfRoad(ScrapTerrain land, Vector3 c)
        {
            if (_cellsOf != land)
            {
                _cellsOf = land;
                _cells = new Dictionary<(int, int), List<(Vector3, float)>>();
                foreach (ScrapTerrain.Strip s in land.Strips)
                {
                    for (int i = 0; i < s.Count; i++)
                    {
                        if (s.Clear[i]) continue;
                        var key = (Mathf.FloorToInt(s.Points[i].X / 20.0f), Mathf.FloorToInt(s.Points[i].Z / 20.0f));
                        if (!_cells.TryGetValue(key, out var list)) _cells[key] = list = new List<(Vector3, float)>();
                        list.Add((s.Points[i], s.Half[i]));
                    }
                }
            }

            int cx = Mathf.FloorToInt(c.X / 20.0f), cz = Mathf.FloorToInt(c.Z / 20.0f);
            for (int x = cx - 2; x <= cx + 2; x++)
            {
                for (int z = cz - 2; z <= cz + 2; z++)
                {
                    if (!_cells.TryGetValue((x, z), out var list)) continue;
                    foreach (var (p, half) in list) if (new Vector2(c.X - p.X, c.Z - p.Z).Length() < half + 0.5f && c.Y > p.Y - 3.5f) return false;
                }
            }

            return true;
        }

        /// <summary>The paved short cuts: steel plates laid over the ground, as quick as the road.</summary>
        private static void AddCuts(Node3D city, ScrapTerrain land)
        {
            var faces = new List<Vector3>();
            SurfaceTool st = CoastKit.Begin();
            foreach (ScrapTerrain.Strip s in land.Strips)
            {
                if (s.Cut == null) continue;
                for (int i = 0; i < s.Count - 1; i++)
                {
                    Vector3 l0 = s.Points[i] - s.Rights[i] * s.Half[i], r0 = s.Points[i] + s.Rights[i] * s.Half[i], l1 = s.Points[i + 1] - s.Rights[i + 1] * s.Half[i + 1], r1 = s.Points[i + 1] + s.Rights[i + 1] * s.Half[i + 1];
                    SnowScenery.AddFace(faces, l0, r0, r1, l1);
                    float v0 = i * TrackPath.Step, v1 = v0 + TrackPath.Step, h = s.Half[i];
                    Vector3 up = (r0 - l0).Cross(l1 - l0).Normalized();
                    if (up.Y < 0.0f) up = -up;
                    foreach (var (p, u, v) in new[] { (l0, -h, v0), (r1, h, v1), (r0, h, v0), (l0, -h, v0), (l1, -h, v1), (r1, h, v1) })
                    {
                        st.SetNormal(up);
                        st.SetUV(new Vector2(u, v));
                        st.SetUV2(new Vector2(h, 0.0f));
                        st.AddVertex(p);
                    }
                }
            }

            CoastKit.Show(city, "ShortCuts", st, CutMaterial());
            SnowScenery.AddBody(city, "ShortCutBody", faces, TrackBuilder.RoadLayer, TrackBuilder.TrackGroup, 0.15f);
        }

        // ---- Rails, bowls and bridges -------------------------------------------

        /// <summary>A steel guard rail, wherever the track file says there is a wall.</summary>
        private static void AddRails(TrackPath path, int i, SurfaceTool steel, SurfaceTool glow)
        {
            int j = path.Wrap(i + 1);
            for (int side = -1; side <= 1; side += 2)
            {
                float hi = Wall(path, i, side), hj = Wall(path, j, side);
                if (hi <= 0.0f || hj <= 0.0f || path.Gap[i] || path.Gap[j] || Trimmed(path, i)) continue;
                if (hi > 5.0f) continue; // inside a hall: its machine draws the walls
                float wi = path.HalfWidth(i), wj = path.HalfWidth(j);
                Vector3 P(int k, float w, float out_, float up) => CoastKit.Beside(path, k, side * (w + out_), up);
                void Beam(float low, float high, float thick, Color color)
                {
                    CoastKit.Quad(steel, P(i, wi, 0, low), P(i, wi, 0, high), P(j, wj, 0, high), P(j, wj, 0, low), color);
                    CoastKit.Quad(steel, P(i, wi, 0, high), P(i, wi, thick, high), P(j, wj, thick, high), P(j, wj, 0, high), color);
                    CoastKit.Quad(steel, P(i, wi, thick, low), P(i, wi, thick, high), P(j, wj, thick, high), P(j, wj, thick, low), color * new Color(0.7f, 0.7f, 0.7f));
                }

                bool stripe = (i / 2) % 2 == 0;
                Beam(-0.4f, hi * 0.42f, 0.5f, Steel * new Color(0.8f, 0.8f, 0.8f));
                Beam(hi * 0.50f, hi * 0.78f, 0.3f, stripe ? Yellow : Dark);
                Beam(hi * 0.9f, hi, 0.3f, Rust);
                if (i % 3 == 0) SnowScenery.AddBox(steel, path.SpawnTransform(i, 0.0f) * CoastKit.Box(new Vector3(side * (wi + 0.35f), hi * 0.5f, 0.0f), new Vector3(0.35f, hi, 0.35f)), Dark);
                if (i % 12 == 0) SnowScenery.AddBox(glow, path.SpawnTransform(i, 0.0f) * CoastKit.Box(new Vector3(side * (wi + 0.35f), hi + 0.15f, 0.0f), new Vector3(0.4f, 0.3f, 0.4f)), new Color(1.0f, 0.45f, 0.12f));
            }
        }

        /// <summary>A bowl of riveted steel plates, like a tank cut open, with a lit rail along its top and ribs down its back.</summary>
        private static void AddBowl(TrackPath path, int i, ScrapTerrain land, SurfaceTool plates, SurfaceTool steel, SurfaceTool glow)
        {
            int j = path.Wrap(i + 1);
            if (!path.HasTube(i) && !path.HasTube(j)) return;
            TubeSlice a = path.Tubes[i], b = path.Tubes[j];
            float along = i * TrackPath.Step;
            for (int k = 0; k < TubeSlice.Strips; k++)
            {
                float a0 = a.Cut(k), a1 = a.Cut(k + 1), b0 = b.Cut(k), b1 = b.Cut(k + 1);
                if (a1 - a0 + b1 - b0 < 0.02f) continue;
                void Corner(int s, TubeSlice slice, float across, float at)
                {
                    plates.SetNormal(path.TubeUp(s, across));
                    plates.SetUV(new Vector2(across, at));
                    plates.SetUV2(new Vector2(slice.Floor, Mathf.Max(Mathf.Abs(across) - slice.Floor, 0.0f)));
                    plates.AddVertex(path.TubePoint(s, across));
                }

                Corner(i, a, a0, along); Corner(j, b, b1, along + TrackPath.Step); Corner(i, a, a1, along);
                Corner(i, a, a0, along); Corner(j, b, b0, along + TrackPath.Step); Corner(j, b, b1, along + TrackPath.Step);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                if (a.Curl(side) < 0.3f || b.Curl(side) < 0.3f) continue;
                Vector3 p = path.TubePoint(i, side * a.Reach(side)), q = path.TubePoint(j, side * b.Reach(side));
                Vector3 oa = CoastKit.Flat(path.Rights[i]) * side, ob = CoastKit.Flat(path.Rights[j]) * side, up = Vector3.Up * 0.45f;
                Color stripe = (i / 3) % 2 == 0 ? new Color(1.0f, 0.55f, 0.08f) : new Color(0.98f, 0.93f, 0.82f);
                CoastKit.Quad(glow, p, p + up, q + up, q, stripe);
                CoastKit.Quad(glow, p + up, p + up + oa * 0.5f, q + up + ob * 0.5f, q + up, stripe);
                if (i % 5 != 0) continue;
                // A rib from the ground up the back of the wall, and a strut to hold it.
                Vector3 back = p + oa * (2.6f + 9.0f * Mathf.Max(1.0f - Mathf.Cos(Mathf.Max(a.Curl(side) - 1.57f, 0.0f)), 0.0f));
                var foot = new Vector3(back.X, land.Height(back) - 1.0f, back.Z);
                Beam(steel, foot + oa * 3.5f, p + oa * 0.3f, 0.55f, Rust);
                Vector3 last = path.TubePoint(i, side * a.Floor, -0.5f);
                for (int n = 1; n <= 5; n++)
                {
                    Vector3 next = path.TubePoint(i, side * Mathf.Lerp(a.Floor, a.Reach(side), n / 5.0f), -0.4f);
                    Beam(steel, last, next, 0.6f, Steel);
                    last = next;
                }
            }
        }

        /// <summary>A square beam from one point to another.</summary>
        internal static void Beam(SurfaceTool st, Vector3 a, Vector3 b, float thick, Color color)
        {
            Vector3 along = b - a, side = along.Cross(Mathf.Abs(along.Normalized().Y) > 0.95f ? Vector3.Right : Vector3.Up).Normalized(), up = side.Cross(along).Normalized();
            SnowScenery.AddBox(st, new Transform3D(new Basis(side * thick, up * thick, along), (a + b) * 0.5f), color);
        }

        /// <summary>The underside of a bridge, and trestles down to the ground wherever that isn't on a road below.</summary>
        private static void AddDeck(TrackPath path, int i, ScrapTerrain land, SurfaceTool steel)
        {
            if (!path.OnBridge(i)) return;
            int j = path.Wrap(i + 1);
            const float deep = 1.6f;
            Vector3 l0 = CoastKit.Beside(path, i, -path.HalfWidth(i) - 0.5f, -0.1f), r0 = CoastKit.Beside(path, i, path.HalfWidth(i) + 0.5f, -0.1f), l1 = CoastKit.Beside(path, j, -path.HalfWidth(j) - 0.5f, -0.1f), r1 = CoastKit.Beside(path, j, path.HalfWidth(j) + 0.5f, -0.1f);
            Vector3 d = Vector3.Down * deep;
            CoastKit.Quad(steel, l0, l0 + d, l1 + d, l1, Rust);
            CoastKit.Quad(steel, r0, r0 + d, r1 + d, r1, Rust);
            CoastKit.Quad(steel, l0 + d, r0 + d, r1 + d, l1 + d, Dark);
            if (i % 9 != 0) return;
            foreach (Vector3 top in new[] { l0 + d, r0 + d })
            {
                var foot = new Vector3(top.X, land.Height(top) - 1.0f, top.Z);
                if (top.Y - foot.Y < 3.0f || Near(land, foot, 5.0f)) continue;
                Beam(steel, foot, top, 1.3f, Rust);
            }
        }

        /// <summary>True if a spot is on a road or short cut on the ground, or less than `room` metres from one.</summary>
        internal static bool Near(ScrapTerrain land, Vector3 p, float room)
        {
            foreach (ScrapTerrain.Strip s in land.Strips)
            {
                for (int i = 0; i < s.Count; i++)
                {
                    if (s.Clear[i]) continue;
                    float x = s.Points[i].X - p.X, z = s.Points[i].Z - p.Z, reach = s.Half[i] + room;
                    if (x * x + z * z < reach * reach && Mathf.Abs(s.Points[i].Y - p.Y) < 14.0f) return true;
                }
            }

            return false;
        }

        /// <summary>The broken ends of the road at a jump: a striped edge to aim for, and the thickness of the road.</summary>
        private static void AddLip(TrackPath path, int i, SurfaceTool steel, SurfaceTool glow)
        {
            foreach (TrackLedge l in path.Ledges)
            {
                if (i != l.Lip && i != l.Land) continue;
                float h = path.HalfWidth(i);
                Vector3 back = path.Tangents[i] * (i == l.Lip ? -1.6f : 1.6f);
                for (int n = 0; n < 12; n++)
                {
                    float a = Mathf.Lerp(-h, h, n / 12.0f), b = Mathf.Lerp(-h, h, (n + 1) / 12.0f);
                    Vector3 p = CoastKit.Beside(path, i, a, 0.03f), q = CoastKit.Beside(path, i, b, 0.03f);
                    CoastKit.Quad(glow, p, p + back, q + back, q, n % 2 == 0 ? new Color(1.0f, 0.62f, 0.05f) : Dark);
                    CoastKit.Quad(steel, p, p + Vector3.Down * 2.2f, q + Vector3.Down * 2.2f, q, Rust);
                    if (n % 3 == 0) Beam(steel, p + Vector3.Down * 0.7f, p + Vector3.Down * 1.3f - back * 0.9f, 0.25f, Dark); // bent bars sticking out
                }
            }
        }

        /// <summary>Along open edges: thin lamps to see the edge by, nothing to hit. Amber on the main road, hot orange on the furnace road.</summary>
        private static void AddPosts(TrackPath path, int i, SurfaceTool steel, SurfaceTool glow)
        {
            if (i % 9 != 0 || path.Gap[i] || path.HasTube(i) || Trimmed(path, i)) return;
            for (int side = -1; side <= 1; side += 2)
            {
                if (Wall(path, i, side) != 0.0f) continue;
                Transform3D t = path.SpawnTransform(i, 0.0f);
                float x = side * (path.HalfWidth(i) + 0.4f);
                SnowScenery.AddBox(steel, t * CoastKit.Box(new Vector3(x, 0.1f, 0.0f), new Vector3(0.18f, 1.2f, 0.18f)), Dark);
                SnowScenery.AddBox(glow, t * CoastKit.Box(new Vector3(x, 0.82f, 0.0f), new Vector3(0.24f, 0.28f, 0.24f)), path.Open ? new Color(1.0f, 0.32f, 0.08f) : new Color(1.0f, 0.78f, 0.35f));
            }
        }

        /// <summary>Solid from each rail and bowl wall down to the ground, so nothing slips in under it.</summary>
        private static void AddSkirts(Node3D city, TrackPath[] roads, ScrapTerrain land)
        {
            var faces = new List<Vector3>();
            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Segments; i++)
                {
                    int j = road.Wrap(i + 1);
                    if (road.OnBridge(i)) continue;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (road.HasTube(i) && road.HasTube(j))
                        {
                            if (road.Tubes[i].Curl(side) < 0.6f || road.Tubes[j].Curl(side) < 0.6f) continue;
                            Vector3 Foot(int k) => road.Points[k] + CoastKit.Flat(road.Rights[k]) * side * (road.HalfWidth(k) + 0.6f);
                            Vector3 a = Foot(i), b = Foot(j);
                            SnowScenery.AddFace(faces, new Vector3(a.X, land.Height(a) - 2.0f, a.Z), a + Vector3.Up * 7.0f, b + Vector3.Up * 7.0f, new Vector3(b.X, land.Height(b) - 2.0f, b.Z));
                        }
                        else if (Wall(road, i, side) > 0.0f && Wall(road, j, side) > 0.0f)
                        {
                            Vector3 a = CoastKit.Beside(road, i, side * road.HalfWidth(i), 0.3f), b = CoastKit.Beside(road, j, side * road.HalfWidth(j), 0.3f);
                            SnowScenery.AddFace(faces, a, b, b + Vector3.Down * 6.0f, a + Vector3.Down * 6.0f);
                        }
                    }
                }
            }

            SnowScenery.AddBody(city, "Skirts", faces, TrackBuilder.WallLayer, null, 0.05f);
        }

        private static void AddFlood(Node3D city, ScrapTerrain land)
        {
            if (float.IsInfinity(land.Water)) return;
            Vector2 middle = (land.Min + land.Max) * 0.5f, size = land.Max - land.Min + new Vector2(3600.0f, 3600.0f);
            var sea = new MeshInstance3D { Name = "Flood", Mesh = new PlaneMesh { Size = size }, MaterialOverride = FloodMaterial(), Position = new Vector3(middle.X, land.Water, middle.Y), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            city.AddChild(sea);
            SceneryNotes.Add(sea, "Flood", null, new[] { SceneryNotes.Number("src/track/scrap/ScrapScenery.cs", nameof(AddFlood)) });
        }
    }
}
