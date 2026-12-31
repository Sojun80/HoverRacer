using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Puts the richer scenery on Midnight Skyway, on top of what CityScenery
    /// and CitySetPieces built. It has its own random numbers, so the plain
    /// city is the same with or without it. Nothing here has collision, and
    /// everything is checked against both routes: out of the way of the car
    /// and its camera, or well above them.
    /// </summary>
    public static partial class CityScenery
    {
        private static readonly Color[] SignColors = { new Color(1.0f, 0.15f, 0.55f), new Color(0.18f, 0.70f, 1.0f), new Color(0.58f, 0.28f, 1.0f), new Color(0.28f, 0.42f, 1.0f), new Color(1.0f, 0.45f, 0.80f) };
        // Bluer than the signs: nothing big and red beside a braking corner.
        private static readonly Color[] ScreenColors = { new Color(0.80f, 0.25f, 1.0f), new Color(0.15f, 0.66f, 1.0f), new Color(0.50f, 0.32f, 1.0f), new Color(0.25f, 0.42f, 1.0f) };
        private static readonly Color[] Coats = { new Color(0.62f, 0.30f, 0.55f), new Color(0.30f, 0.44f, 0.72f), new Color(0.74f, 0.70f, 0.82f), new Color(0.40f, 0.32f, 0.66f), new Color(0.22f, 0.24f, 0.36f), new Color(0.85f, 0.60f, 0.70f) };

        /// <summary>A row of shop fronts painted on a wall: where it starts, which way it runs, and how far into the 9 m bays.</summary>
        private struct ShopRow
        {
            public Vector3 Start, Along, Out;
            public float Length, Offset;
        }

        private class Trimmings
        {
            public DetailKit Kit;
            public TrackPath[] Roads;
            public readonly Random Random = new Random(808);

            public float Rand(float a, float b) { return a + (b - a) * (float)Random.NextDouble(); }
            public bool Chance(float share) { return Random.NextDouble() < share; }
            public Color Pick(Color[] from) { return from[Random.Next(from.Length)]; }

            /// <summary>The nearest road edge on the map: how far, and that road's height and direction there.</summary>
            public (float away, float height, Vector3 at, Vector3 along) Nearest(Vector3 p)
            {
                float best = float.MaxValue, height = 0.0f;
                Vector3 at = Vector3.Zero, along = Vector3.Forward;
                foreach (TrackPath road in Roads)
                {
                    for (int i = 0; i < road.Count; i += 3)
                    {
                        Vector3 q = road.Points[i];
                        float d = new Vector2(q.X - p.X, q.Z - p.Z).Length() - road.HalfWidth(i);
                        if (d < best) { best = d; height = q.Y; at = q; along = road.Tangents[i]; }
                    }
                }

                return (best, height, at, along);
            }

            /// <summary>True if a ball of this radius keeps clear of every road, of the deck under it and of the car and camera over it.</summary>
            public bool Clear(Vector3 p, float radius, float over = 7.0f)
            {
                foreach (TrackPath road in Roads)
                {
                    for (int i = 0; i < road.Count; i++)
                    {
                        Vector3 q = road.Points[i];
                        if (p.Y + radius < q.Y - 3.5f || p.Y - radius > q.Y + over) continue;
                        if (new Vector2(q.X - p.X, q.Z - p.Z).Length() < road.HalfWidth(i) + 0.55f + radius) return false;
                    }
                }

                return true;
            }
        }

        private struct Wall
        {
            public Vector3 Middle, Out, Along; // Middle is at height 0
            public float Wide;

            public Transform3D On(float along, float y, float off = 0.0f) { return new Transform3D(new Basis(Along, Vector3.Up, Out), Middle + Along * along + Vector3.Up * y + Out * off); }
            public Transform3D Stretch(float along, float y, float off, Vector3 size) { return On(along, y, off) * new Transform3D(Basis.Identity.Scaled(size), Vector3.Zero); }
        }

        private static IEnumerable<Wall> Walls(Block b)
        {
            var across = new Vector2(-b.Along.Y, b.Along.X);
            for (int k = 0; k < 4; k++)
            {
                bool ends = k < 2;
                Vector2 n = (ends ? b.Along : across) * (k % 2 == 0 ? 1.0f : -1.0f), c = b.Centre + n * (ends ? b.HalfLength : b.HalfDepth);
                var outward = new Vector3(n.X, 0, n.Y);
                yield return new Wall { Middle = new Vector3(c.X, 0, c.Y), Out = outward, Along = Vector3.Up.Cross(outward), Wide = 2.0f * (ends ? b.HalfDepth : b.HalfLength) };
            }
        }

        private static Transform3D Standing(Vector3 p, Vector3 facing, float size = 1.0f)
        {
            Vector3 z = Flat(facing);
            return new Transform3D(new Basis(Vector3.Up.Cross(z) * size, Vector3.Up * size, z * size), p);
        }

        /// <param name="towers">The skyline's boxes, unturned.</param>
        private static void AddDetail(Node3D city, TrackPath path, TrackPath[] roads, List<Block> setPieces, List<ShopRow> shops, List<Transform3D> towers, Vector2 gridStart, Vector2 gridEnd)
        {
            ShaderMaterial piece = CityPieceMaterial(), screen = ScreenMaterial(), traffic = TrafficMaterial(), beam = BeamMaterial();
            var set = new DetailSet { Name = "Detail" };
            foreach (ShaderMaterial m in new[] { piece, screen, traffic, beam }) set.Follow(m);
            var kit = new DetailKit(piece);
            var t = new Trimmings { Kit = kit, Roads = roads };

            // name, mesh, level it starts at, how far it is drawn at the top, shadow, thinned out, square size
            kit.Define("Trim", CityProps.Trim(), 0.10f, 420.0f);
            kit.Define("Glow", CityProps.Glow(), 0.15f, 520.0f);
            kit.Define("RoofPlant", CityProps.RoofPlant(), 0.10f, 320.0f);
            kit.Define("Tank", CityProps.Tank(), 0.15f, 380.0f);
            kit.Define("Mast", CityProps.Mast(), 0.20f, 700.0f, false, false, 240.0f);
            kit.Define("LandingPad", CityProps.LandingPad(), 0.20f, 420.0f);
            kit.Define("Solar", CityProps.Solar(), 0.30f, 300.0f);
            kit.Define("Garden", CityProps.Garden(), 0.25f, 300.0f);
            kit.Define("Skylight", CityProps.Skylight(), 0.25f, 360.0f);
            kit.Define("Cooler", CityProps.Cooler(), 0.35f, 130.0f, false, true, 80.0f);
            kit.Define("FireEscape", CityProps.FireEscape(), 0.25f, 170.0f, false, false, 80.0f);
            kit.Define("Awning", CityProps.Awning(), 0.20f, 220.0f, false, false, 80.0f);
            kit.Define("HangingSign", CityProps.HangingSign(), 0.15f, 320.0f, false, false, 80.0f);
            kit.Define("Lamp", CityProps.Lamp(), 0.15f, 300.0f, false, false, 80.0f);
            kit.Define("Vending", CityProps.Vending(), 0.30f, 160.0f, false, false, 80.0f);
            kit.Define("FoodCart", CityProps.FoodCart(), 0.30f, 200.0f, false, false, 80.0f);
            kit.Define("Planter", CityProps.Planter(), 0.25f, 200.0f, false, false, 80.0f);
            kit.Define("Person", set.Vary(tier => CityProps.Person(false, tier)), 0.25f, 170.0f, false, true, 80.0f);
            kit.Define("Umbrella", set.Vary(tier => CityProps.Person(true, tier)), 0.25f, 170.0f, false, true, 80.0f);
            kit.Define("Lanterns", CityProps.Lanterns(28.0f), 0.25f, 340.0f, false, false, 80.0f);
            kit.Define("Screen", CityProps.ScreenPicture(), 0.10f, 0.0f, false, false, 240.0f, screen);
            kit.Define("Flyer", CityProps.Flyer(true), 0.15f, 0.0f, false, true, 400.0f, traffic, 420.0f);
            kit.Define("Beam", CityProps.Beam(), 0.25f, 0.0f, false, false, 5000.0f, beam, 500.0f);

            // Every tower gets the richer front.
            foreach (Node child in city.GetChildren())
            {
                string name = child.Name.ToString();
                if (child is MeshInstance3D wall && name is "ShopFronts" or "Garage") set.Swap((GeometryInstance3D)child, FineLiningMaterial(name == "Garage"));
                if (child is MultiMeshInstance3D m && (name is "Towers" or "SetPieceTowers" or "RoundTower" || name.StartsWith("Hollow")))
                {
                    set.Swap(m, FineTowerMaterial((ShaderMaterial)m.MaterialOverride));
                }
            }

            var all = new List<(Block b, bool set)>();
            foreach (Block b in setPieces) all.Add((b, true));
            int first = all.Count;
            foreach (Transform3D box in towers)
            {
                Vector3 size = box.Basis.Scale;
                var b = new Block { Centre = new Vector2(box.Origin.X, box.Origin.Z), Along = Vector2.Right, HalfLength = size.X * 0.5f, HalfDepth = size.Z * 0.5f, Y0 = 0.0f, Y1 = size.Y };
                if (all.Count > first && all[all.Count - 1].b.Centre.IsEqualApprox(b.Centre)) b.Y0 = all[all.Count - 1].b.Y1; // the slimmer upper part
                all.Add((b, false));
            }

            foreach (CityFeature f in path.Features)
            {
                if (f.Kind == CityFeatureKind.Tower) DressRoundTower(t, path, f);
            }

            foreach (var one in all)
            {
                bool halo = one.set && path.Features.Exists(f => f.Kind == CityFeatureKind.Tower) && Mathf.IsEqualApprox(one.b.HalfLength, one.b.HalfDepth) && one.b.Along == Vector2.Right;
                DressTower(t, one.b, one.set, halo);
            }

            DressStreets(t, roads, shops);
            AddTraffic(t, roads, all, gridStart, gridEnd);
            Vector2 middle = (gridStart + gridEnd) * 0.5f;
            for (int k = 0; k < 9; k++)
            {
                float a = Mathf.Tau * k / 9.0f + 0.3f;
                var foot = new Vector3(middle.X + Mathf.Cos(a) * 1050.0f, 70.0f, middle.Y + Mathf.Sin(a) * 1050.0f);
                kit.Add("Beam", new Transform3D(Basis.Identity.Scaled(new Vector3(900, 900, 900)), foot), SignColors[k % 4], k * 1.7f);
            }

            kit.Commit(set);
            city.AddChild(set);
        }

        // ---- Towers ------------------------------------------------------

        private static void DressTower(Trimmings t, Block b, bool setPiece, bool round)
        {
            var centre = new Vector3(b.Centre.X, 0, b.Centre.Y);
            var (away, height, _, _) = t.Nearest(centre);
            away -= Mathf.Max(b.HalfLength, b.HalfDepth);
            float reach = Mathf.Min(b.HalfLength, b.HalfDepth);
            if (away > 480.0f) return;
            var stone = new Color(0.34f, 0.32f, 0.48f);
            bool tall = b.Y1 > height + 40.0f;

            // What stands on the roof. Seen from above, or cut out against the sky.
            if (reach > 5.0f && !round && (away < 150.0f || tall))
            {
                Vector3 Up(float x, float z) => centre + new Vector3(b.Along.X, 0, b.Along.Y) * (x * b.HalfLength) + new Vector3(-b.Along.Y, 0, b.Along.X) * (z * b.HalfDepth) + Vector3.Up * b.Y1;
                var facing = new Vector3(b.Along.X, 0, b.Along.Y);
                void Put(string name, Vector3 p, float size, float room, Color tint, float number = 0.0f)
                {
                    if (t.Clear(p + Vector3.Up * room * 0.6f, room)) t.Kit.Add(name, Standing(p, facing, size), tint, number);
                }

                if (tall)
                {
                    if (t.Chance(0.55f)) Put("Mast", Up(t.Rand(-0.5f, 0.5f), t.Rand(-0.5f, 0.5f)), t.Rand(0.9f, 1.6f), 4.0f, new Color(1.0f, 0.45f, 0.85f), t.Rand(1.2f, 2.2f));
                    if (away < 260.0f) Put("RoofPlant", Up(0.1f, 0.0f), 1.0f, 4.0f, stone);
                }
                else
                {
                    // Roofs you look down on: a few things each, one to a corner.
                    (float x, float z)[] spots = { (-0.5f, -0.5f), (0.5f, 0.5f), (-0.5f, 0.5f), (0.5f, -0.5f) };
                    string[] kinds = { "RoofPlant", "Garden", "Tank", "Solar", "Skylight", "LandingPad" };
                    int from = t.Random.Next(kinds.Length);
                    for (int k = 0; k < 4; k++)
                    {
                        string kind = kinds[(from + k) % kinds.Length];
                        if (kind == "LandingPad" && reach < 13.0f) kind = "Tank";
                        if (!setPiece || t.Chance(0.6f)) Put(kind, Up(spots[k].x, spots[k].z), 1.0f, kind == "Tank" ? 2.2f : 4.6f, kind == "Tank" ? t.Pick(Coats) : t.Pick(SignColors));
                    }

                    // A parapet round the edge.
                    foreach (Wall w in Walls(b)) t.Kit.Add("Trim", w.Stretch(0, b.Y1 + 0.45f, -0.25f, new Vector3(w.Wide, 0.9f, 0.5f)), stone);
                }
            }

            if (round || away > 95.0f || b.Y1 - b.Y0 < 12.0f) return;
            foreach (Wall w in Walls(b))
            {
                Vector3 p = w.Middle + Vector3.Up * height;
                var (near, roadHeight, at, along) = t.Nearest(p + w.Out);
                Vector3 to = at - p;
                if (near > 85.0f || Flat(to).Dot(w.Out) < 0.05f) continue;

                // Ledges every few floors, piers up the corners and between bays.
                float low = Mathf.Max(b.Y0, roadHeight - 40.0f), floor = 3.3f * (4 + t.Random.Next(3));
                float top = Mathf.Min(b.Y1 - 2.0f, roadHeight + 120.0f);
                if (near > 0.9f)
                {
                    for (float y = Mathf.Ceil(low / floor) * floor; y < top; y += floor) t.Kit.Add("Trim", w.Stretch(0, y, 0.2f, new Vector3(w.Wide + 0.8f, 0.55f, 0.7f)), stone);
                    int bays = Mathf.Max(Mathf.RoundToInt(w.Wide / 9.2f), 1);
                    for (int k = 0; k <= bays; k++)
                    {
                        float x = Mathf.Clamp(k / (float)bays * w.Wide - w.Wide * 0.5f, -w.Wide * 0.5f + 0.3f, w.Wide * 0.5f - 0.3f);
                        t.Kit.Add("Trim", w.Stretch(x, (low + top) * 0.5f, 0.12f, new Vector3(0.6f, top - low, 0.45f)), stone);
                    }
                }

                // A lit strip under one of the ledges, on some.
                if (t.Chance(0.30f)) t.Kit.Add("Glow", w.Stretch(0, Mathf.Floor(t.Rand(low, top) / floor) * floor - 0.35f, 0.42f, new Vector3(w.Wide + 0.6f, 0.14f, 0.14f)), t.Pick(SignColors));
                // Coolers and fire escapes where the car passes close by.
                if (near < 26.0f)
                {
                    for (int k = 0; k < w.Wide * 0.35f; k++)
                    {
                        Vector3 q = w.On(t.Rand(-0.45f, 0.45f) * w.Wide, 3.3f * Mathf.Floor(t.Rand(roadHeight + 6.0f, roadHeight + 36.0f) / 3.3f) + 0.5f).Origin;
                        if (q.Y < b.Y1 - 2.0f && q.Y > b.Y0 && t.Clear(q + w.Out * 0.4f, 0.5f)) t.Kit.Add("Cooler", new Transform3D(new Basis(w.Along, Vector3.Up, w.Out), q), Colors.White);
                    }

                    float up = 3.3f * Mathf.Ceil((roadHeight + 8.0f) / 3.3f);
                    Vector3 fire = w.On(t.Rand(-0.3f, 0.3f) * w.Wide, up).Origin;
                    if (t.Chance(0.35f) && w.Wide > 12.0f && up + 10.0f < b.Y1 && t.Clear(fire + w.Out * 0.9f + Vector3.Up * 3.0f, 3.0f)) t.Kit.Add("FireEscape", new Transform3D(new Basis(w.Along, Vector3.Up, w.Out), fire), Colors.White);
                }

                // Screens that face the traffic, high enough to leave the road signs alone.
                bool ahead = Flat(along).Dot(w.Out) < 0.45f;
                if (near > 3.5f && near < 70.0f && ahead && w.Wide > 13.0f && t.Chance(setPiece ? 0.8f : 0.7f))
                {
                    float wide = Mathf.Min(w.Wide * t.Rand(0.55f, 0.85f), 24.0f), high = wide * t.Rand(0.5f, 0.75f);
                    if (t.Chance(0.3f)) (wide, high) = (Mathf.Min(high, 9.0f), Mathf.Min(wide, 9.0f) * 1.7f);
                    float y = roadHeight + t.Rand(12.0f, 26.0f) + high * 0.5f;
                    Transform3D at2 = w.On(t.Rand(-0.5f, 0.5f) * (w.Wide - wide - 1.0f), y);
                    if (y + high * 0.5f < b.Y1 - 1.0f && y - high * 0.5f > b.Y0 + 1.0f && t.Clear(at2.Origin + w.Out, wide * 0.5f, 9.0f))
                    {
                        t.Kit.Add("Trim", at2 * Box(new Vector3(0, 0, 0.35f), new Vector3(wide + 0.8f, high + 0.8f, 0.7f)), new Color(0.12f, 0.12f, 0.18f));
                        t.Kit.Add("Screen", at2 * Box(new Vector3(0, 0, 0.78f), new Vector3(wide, high, 1.0f)), t.Pick(ScreenColors), t.Random.Next(5) + t.Rand(0.05f, 0.9f));
                    }
                }
            }
        }

        /// <summary>Fins, balconies and lamps on the round tower the road climbs.</summary>
        private static void DressRoundTower(Trimmings t, TrackPath road, CityFeature f)
        {
            Vector2 P(int i) { Vector3 v = road.Point(i); return new Vector2(v.X, v.Z); }
            Vector2 a = P(f.From + 10), b = P((f.From + f.To) / 2), c = P(f.To - 10);
            float d = 2.0f * (a.X * (b.Y - c.Y) + b.X * (c.Y - a.Y) + c.X * (a.Y - b.Y)), a2 = a.LengthSquared(), b2 = b.LengthSquared(), c2 = c.LengthSquared();
            var centre = new Vector2((a2 * (b.Y - c.Y) + b2 * (c.Y - a.Y) + c2 * (a.Y - b.Y)) / d, (a2 * (c.X - b.X) + b2 * (a.X - c.X) + c2 * (b.X - a.X)) / d);
            float top = 0.0f, widest = 0.0f;
            for (int i = f.From; i <= f.To; i++)
            {
                top = Mathf.Max(top, road.Points[i].Y);
                widest = Mathf.Max(widest, road.HalfWidth(i));
            }

            float radius = centre.DistanceTo(b) - widest - f.Setback, height = top + f.Above;
            const int fins = 28;
            for (int k = 0; k < fins; k++)
            {
                float turn = Mathf.Tau * k / fins;
                var out_ = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                var basis = new Basis(Vector3.Up.Cross(out_), Vector3.Up, out_);
                var wall = new Vector3(centre.X, 0, centre.Y) + out_ * radius;
                t.Kit.Add("Trim", new Transform3D(basis, wall + Vector3.Up * height * 0.5f) * Box(Vector3.Zero, new Vector3(0.55f, height, 1.3f)), new Color(0.36f, 0.33f, 0.52f));
                if (k % 2 == 0) t.Kit.Add("Glow", new Transform3D(basis, wall + out_ * 0.72f + Vector3.Up * (height - 22.0f)) * Box(Vector3.Zero, new Vector3(0.18f, 40.0f, 0.10f)), k % 4 == 0 ? new Color(0.35f, 0.5f, 1.0f) : new Color(0.62f, 0.32f, 1.0f));
            }

            var roof = new Vector3(centre.X, height, centre.Y);
            t.Kit.Add("LandingPad", Standing(roof, Vector3.Forward, 1.5f), SignColors[1]);
            t.Kit.Add("Mast", Standing(roof + Vector3.Right * radius * 0.6f, Vector3.Forward, 2.2f), new Color(1.0f, 0.45f, 0.85f), 1.5f);
        }

        // ---- Street level ------------------------------------------------

        private static void DressStreets(Trimmings t, TrackPath[] roads, List<ShopRow> shops)
        {
            // Awnings and hanging signs over the shop fronts, in step with their 9 m bays.
            foreach (ShopRow row in shops)
            {
                for (int n = Mathf.FloorToInt(row.Offset / 9.0f); n * 9.0f < row.Offset + row.Length; n++)
                {
                    float x = n * 9.0f + 4.5f - row.Offset;
                    if (x < 2.2f || x > row.Length - 2.2f) continue;
                    var basis = new Basis(Vector3.Up.Cross(row.Out), Vector3.Up, row.Out);
                    Vector3 p = row.Start + row.Along * x;
                    Color color = t.Pick(SignColors);
                    if (t.Chance(0.6f) && t.Clear(p + row.Out * 0.9f + Vector3.Up * 4.0f, 0.6f)) t.Kit.Add("Awning", new Transform3D(basis, p + Vector3.Up * 4.35f), color);
                    Vector3 sign = p + row.Along * 4.4f + Vector3.Up * 11.2f;
                    if (x + 4.4f < row.Length - 0.5f && t.Clear(sign + row.Out * 1.0f, 1.2f, 7.5f)) t.Kit.Add("HangingSign", new Transform3D(basis, sign), color);
                }
            }

            foreach (TrackPath road in roads)
            {
                foreach (CityFeature f in road.Features)
                {
                    bool canyon = f.Kind == CityFeatureKind.Canyon, arcade = f.Kind == CityFeatureKind.Passage && f.Style == 0;
                    if (!canyon && !arcade) continue;
                    bool pavement = f.Shops || arcade;
                    for (int i = f.From + 2; i < f.To - 2; i++)
                    {
                        int k = road.Wrap(i);
                        Vector3 along = Flat(road.Tangents[k]), right = Flat(road.Rights[k]);
                        foreach (int side in new[] { -1, 1 })
                        {
                            // Along the back of the pavement, a step or two behind the barrier.
                            float room = f.Setback - 0.7f;
                            Vector3 Back(float share) => Edge(road, k, side, road.HalfWidth(k) + Mathf.Lerp(1.25f, room, share), -0.3f);
                            Vector3 facing = -right * side;
                            if (!pavement) continue;
                            if (t.Chance(0.34f)) t.Kit.Add(t.Chance(0.35f) ? "Umbrella" : "Person", Standing(Back(t.Rand(0.0f, 1.0f)), t.Chance(0.5f) ? along : (t.Chance(0.5f) ? -along : facing), t.Rand(0.95f, 1.05f)), t.Pick(Coats));
                            int step = i - f.From + (side > 0 ? 5 : 0);
                            if (canyon && step % 12 == 0) t.Kit.Add("Lamp", Standing(Back(0.0f), -facing), t.Pick(SignColors));
                            if (step % 16 == 6) t.Kit.Add("Vending", Standing(Back(1.0f), facing), t.Pick(Coats));
                            if (step % 16 == 13) t.Kit.Add("Planter", Standing(Back(arcade ? 0.5f : 1.0f), facing), t.Pick(SignColors));
                            if (arcade && step % 22 == 9) t.Kit.Add("FoodCart", Standing(Back(0.55f), facing), t.Pick(SignColors));
                        }

                        // Lanterns from side to side, above the car and between the bridges.
                        if (i % (arcade ? 9 : 13) != 0 || road.BrakeBoards.Exists(c => i > c - 90 && i < c - 12)) continue;
                        float span = 2.0f * (road.HalfWidth(k) + f.Setback) - 0.6f, up = arcade ? 11.8f : 14.5f;
                        Vector3 over = road.Points[k] + Vector3.Up * up;
                        if (pavement) t.Kit.Add("Lanterns", new Transform3D(new Basis(right * span, Vector3.Up, right.Cross(Vector3.Up)), over), Colors.White);
                    }
                }
            }
        }

        // ---- Traffic -----------------------------------------------------

        /// <summary>
        /// Lanes of flying cars down the streets between the blocks, at several
        /// heights. A lane is cut wherever it would come near a road or go
        /// through a building; what is left has to be long enough to be worth it.
        /// </summary>
        private static void AddTraffic(Trimmings t, TrackPath[] roads, List<(Block b, bool set)> blocks, Vector2 start, Vector2 end)
        {
            const float block = 58.0f, step = 12.0f;
            var near = new List<Vector3>();
            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Count; i += 6) near.Add(road.Points[i]);
                foreach (TrackLedge ledge in road.Ledges)
                {
                    // Where the craft flies, keep the air above it clear as well.
                    for (int i = ledge.Lip; i < ledge.FlightEnd; i += 6) near.Add(road.Points[i] + Vector3.Up * 16.0f);
                }
            }

            for (int way = 0; way < 2; way++)
            {
                float from = way == 0 ? start.X : start.Y, to = way == 0 ? end.X : end.Y, begin = way == 0 ? start.Y : start.X, finish = way == 0 ? end.Y : end.X;
                Vector3 along = way == 0 ? Vector3.Back : Vector3.Right, across = way == 0 ? Vector3.Right : Vector3.Back;
                for (float line = from + block * 0.5f; line < to; line += block)
                {
                    foreach (float height in new[] { 4.0f, 26.0f, 52.0f, 84.0f, 118.0f })
                    {
                        bool back = t.Chance(0.5f);
                        if (!t.Chance(height < 10.0f ? 0.7f : 0.5f)) continue;
                        float y = height + t.Rand(-5.0f, 5.0f) * (height > 10.0f ? 1.0f : 0.1f), first = float.NaN;
                        for (float s = begin; s <= finish + step; s += step)
                        {
                            Vector3 p = across * line + along * s + Vector3.Up * y;
                            bool open = s <= finish;
                            for (int k = 0; open && k < near.Count; k++)
                            {
                                Vector3 q = near[k];
                                if (Mathf.Abs(q.Y - y) < 17.0f && new Vector2(q.X - p.X, q.Z - p.Z).Length() < 27.0f) open = false;
                            }

                            for (int k = 0; open && k < blocks.Count; k++)
                            {
                                Block b = blocks[k].b;
                                if (y > b.Y0 - 2.0f && y < b.Y1 + 3.0f && b.DistanceTo(new Vector2(p.X, p.Z)) < 3.0f) open = false;
                            }

                            if (open && float.IsNaN(first)) first = s;
                            if (open || float.IsNaN(first)) continue;
                            float length = s - step - first;
                            if (length > 130.0f)
                            {
                                int cars = Mathf.RoundToInt(length / t.Rand(45.0f, 95.0f));
                                Vector3 foot = across * (line + (back ? 1.6f : -1.6f)) + along * (back ? s - step : first) + Vector3.Up * y;
                                float speed = t.Rand(0.45f, 0.85f);
                                for (int n = 0; n < cars; n++) t.Kit.Add("Flyer", Standing(foot, back ? -along : along, 1.0f), new Color((n + t.Rand(-0.3f, 0.3f)) / cars + 1.0f, speed, t.Rand(0, 1)), length);
                            }

                            first = float.NaN;
                        }
                    }
                }
            }
        }
    }
}
