using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Puts the richer scenery on Riviera Keys, on top of what CoastTown built.
    /// It has its own random numbers, so the plain town is the same with or
    /// without it. Nothing here has collision, so nothing that looks solid
    /// stands where a car can get to: CarReach works out where that is, off
    /// the road included, and cafes and people keep to terraces, balconies,
    /// roofs, jetties and the water instead.
    /// </summary>
    public static partial class CoastScenery
    {
        private static readonly Color[] Shirts =
        {
            new Color(0.95f, 0.30f, 0.28f), new Color(0.98f, 0.97f, 0.94f), new Color(0.16f, 0.48f, 0.72f), new Color(0.99f, 0.78f, 0.22f),
            new Color(0.24f, 0.62f, 0.46f), new Color(0.96f, 0.56f, 0.64f), new Color(0.36f, 0.32f, 0.58f), new Color(0.98f, 0.58f, 0.20f),
        };

        private static readonly Color[] HullColors =
        {
            new Color(0.08f, 0.16f, 0.34f), new Color(0.05f, 0.34f, 0.42f), new Color(0.72f, 0.14f, 0.14f), new Color(0.16f, 0.17f, 0.20f), new Color(0.16f, 0.46f, 0.68f), new Color(0.90f, 0.58f, 0.16f),
        };

        private static readonly Color[] Paints = { new Color(0.25f, 0.51f, 0.45f), new Color(0.30f, 0.50f, 0.66f), new Color(0.66f, 0.40f, 0.29f) };

        private class Dressing
        {
            public Town Town;
            public DetailKit Kit;
            public DetailSet Set;
            public CarReach Reach;
            public readonly Random Random = new Random(1931);
            public readonly List<Plot> Taken = new List<Plot>(); // ground already used by larger pieces

            public float Rand(float a, float b) { return a + (b - a) * (float)Random.NextDouble(); }
            public bool Chance(float share) { return Random.NextDouble() < share; }
            public Color Pick(Color[] from) { return from[Random.Next(from.Length)]; }

            public float Ground(Vector3 p) { return Town.Land.Height(p.X, p.Z); }

            /// <summary>Metres from the nearest road edge at about this height.</summary>
            public float FromRoad(Vector3 p)
            {
                float best = float.MaxValue;
                foreach (TrackPath road in Town.Roads)
                {
                    for (int i = 0; i < road.Count; i += 2)
                    {
                        Vector3 q = road.Points[i];
                        if (Mathf.Abs(q.Y - p.Y) > 16.0f) continue;
                        best = Mathf.Min(best, new Vector2(q.X - p.X, q.Z - p.Z).Length() - road.HalfWidth(i));
                    }
                }

                return best;
            }

            /// <summary>Puts a piece on the ground if nothing is there and it keeps this far from every road.</summary>
            public bool Stand(string name, Vector3 p, Vector3 facing, Color tint, float room, float size = 1.0f, float fromRoad = 11.0f, float sink = 0.0f, float number = 0.0f)
            {
                var at = new Vector2(p.X, p.Z);
                p.Y = Ground(p) - sink;
                if (Reach.Near(p, room)) return false;
                if (p.Y < Town.Land.Sea + 0.3f || !Town.Free(at, room) || FromRoad(p) < fromRoad) return false;
                foreach (Plot t in Taken)
                {
                    if (t.DistanceTo(at) < room) return false;
                }

                Kit.Add(name, Facing(p, facing, size), tint, number);
                return true;
            }

            public void Someone(Vector3 p, Vector3 facing, float size = 1.0f) { Kit.Add("Person" + Random.Next(3), Facing(p, facing.Rotated(Vector3.Up, Rand(-0.9f, 0.9f)), size * Rand(0.94f, 1.06f)), Pick(Shirts)); }

            public void StandSomeone(Vector3 p, Vector3 facing, float fromRoad = 11.0f)
            {
                p.Y = Ground(p);
                if (p.Y > Town.Land.Sea + 0.3f && !Reach.Near(p, 0.5f) && Town.Free(new Vector2(p.X, p.Z), 0.5f) && FromRoad(p) >= fromRoad) Someone(p, facing);
            }
        }

        /// <summary>A transform standing at p with its +z toward `facing`.</summary>
        private static Transform3D Facing(Vector3 p, Vector3 facing, float size = 1.0f)
        {
            Vector3 z = CoastKit.Flat(facing);
            return new Transform3D(new Basis(Vector3.Up.Cross(z) * size, Vector3.Up * size, z * size), p);
        }

        /// <summary>One wall of a building: its middle, which way it looks, and its size.</summary>
        private struct Face
        {
            public Vector3 Middle, Out, Along; // Middle is at height 0
            public float Wide;
            public bool Sideways;              // looks along the plot's length
            public int Sign;

            public Transform3D On(float along, float y, float off = 0.0f) { return new Transform3D(new Basis(Along, Vector3.Up, Out), Middle + Along * along + Vector3.Up * y + Out * off); }
            public Transform3D Stretch(float along, float y, float off, Vector3 size) { return On(along, y, off) * new Transform3D(Basis.Identity.Scaled(size), Vector3.Zero); }
        }

        private static IEnumerable<Face> Faces(Plot p)
        {
            for (int k = 0; k < 4; k++)
            {
                bool sideways = k < 2;
                int sign = k % 2 == 0 ? 1 : -1;
                Vector2 n = (sideways ? p.Along : p.Across) * sign;
                Vector2 c = p.Centre + n * (sideways ? p.HalfLength : p.HalfDepth);
                var outward = new Vector3(n.X, 0, n.Y);
                yield return new Face { Middle = new Vector3(c.X, 0, c.Y), Out = outward, Along = Vector3.Up.Cross(outward), Wide = 2.0f * (sideways ? p.HalfDepth : p.HalfLength), Sideways = sideways, Sign = sign };
            }
        }

        private static void AddDetail(Town town)
        {
            ShaderMaterial pieces = PieceMaterial();
            var set = new DetailSet { Name = "Detail" };
            var d = new Dressing { Town = town, Kit = new DetailKit(pieces), Set = set, Reach = new CarReach(town.Path, town.Roads, town.Land, town.Plots.ConvertAll(p => (IFootprint)p)) };
            set.Follow(pieces);
            DetailKit kit = d.Kit;

            // name, mesh, level it starts at, how far it is drawn at the top, shadow, thinned out
            kit.Define("Window", set.Vary(tier => CoastProps.Window(false, tier)), 0.10f, 105.0f, false, false, 60.0f);
            kit.Define("WindowBox", set.Vary(tier => CoastProps.Window(true, tier)), 0.10f, 105.0f, false, false, 60.0f);
            kit.Define("Trim", CoastProps.Trim(), 0.10f, 420.0f, true);
            kit.Define("Cornice", CoastProps.Cornice(), 0.10f, 110.0f, false, false, 60.0f);
            kit.Define("Balcony", CoastProps.Balcony(), 0.25f, 170.0f, true, false, 80.0f);
            kit.Define("ShopFront", CoastProps.ShopFront(), 0.20f, 200.0f);
            kit.Define("Door", set.Vary(CoastProps.Door), 0.20f, 260.0f, true);
            kit.Define("HotelBalcony", CoastProps.HotelBalcony(), 0.15f, 380.0f, true);
            kit.Define("GrandBalcony", CoastProps.GrandBalcony(), 0.15f, 380.0f, true);
            kit.Define("Cooler", CoastProps.Cooler(), 0.45f, 160.0f);
            kit.Define("Chimney", CoastProps.Chimney(), 0.20f, 420.0f);
            kit.Define("Aerial", CoastProps.Aerial(), 0.40f, 240.0f);
            kit.Define("Dormer", CoastProps.Dormer(), 0.20f, 420.0f);
            kit.Define("RoofTerrace", CoastProps.RoofTerrace(), 0.35f, 320.0f);
            kit.Define("Washing", CoastProps.Washing(), 0.45f, 220.0f);
            kit.Define("RoofPlant", CoastProps.RoofPlant(), 0.30f, 500.0f, true);
            kit.Define("CafeTable", CoastProps.CafeTable(), 0.25f, 260.0f, true, true);
            kit.Define("BeachSet", CoastProps.BeachSet(), 0.10f, 360.0f, true);
            kit.Define("BeachParasol", CoastProps.Parasol(), 0.10f, 360.0f, true);
            kit.Define("Terrace", CoastProps.Terrace(), 0.20f, 300.0f, true, false, 80.0f);
            kit.Define("LampPost", CoastProps.LampPost(), 0.15f, 360.0f, true);
            kit.Define("BridgeLamp", CoastProps.BridgeLamp(), 0.15f, 700.0f, true, false, 240.0f);
            kit.Define("Bench", CoastProps.Bench(), 0.30f, 170.0f);
            kit.Define("FlowerTub", CoastProps.FlowerTub(), 0.30f, 220.0f, true);
            kit.Define("Car", CoastProps.Car(), 0.35f, 260.0f, true, true);
            kit.Define("Scooter", CoastProps.Scooter(), 0.45f, 150.0f, false, true);
            kit.Define("Stall", CoastProps.Stall(), 0.35f, 260.0f, true, true);
            for (int k = 0; k < 3; k++)
            {
                int pose = k;
                kit.Define("Person" + k, set.Vary(tier => CoastProps.Person(pose, tier)), 0.30f, 210.0f, false, true);
            }
            kit.Define("Sunbather", CoastProps.Sunbather(), 0.30f, 200.0f, false, true);
            kit.Define("BeachBar", CoastProps.BeachBar(), 0.20f, 500.0f, true);
            kit.Define("Volleyball", CoastProps.Volleyball(), 0.30f, 260.0f);
            kit.Define("Bollard", CoastProps.Bollard(), 0.30f, 150.0f);
            kit.Define("Bunting", CoastProps.Bunting(), 0.40f, 320.0f);
            kit.Define("FinePalm", CoastProps.Palm(), 0.05f, 0.0f, true, false, 160.0f, SwayMaterial());
            kit.Define("FineBush", CoastProps.Bush(false), 0.05f, 330.0f);
            kit.Define("FlowerBush", CoastProps.Bush(true), 0.05f, 330.0f);
            kit.Define("FineCypress", CoastProps.Cypress(), 0.05f, 0.0f, true, false, 160.0f);
            DefineRoadside(d);
            kit.Define("Gull", CoastProps.Gull(), 0.30f, 420.0f, false, true, 200.0f, null, 60.0f);
            kit.Define("YachtA", set.Vary(tier => CoastBoats.Yacht(false, tier)), 0.05f, 600.0f, false, false, 160.0f, null, 2.0f);
            kit.Define("YachtB", set.Vary(tier => CoastBoats.Yacht(true, tier)), 0.05f, 600.0f, false, false, 160.0f, null, 2.0f);
            kit.Define("SailUp", set.Vary(tier => CoastBoats.Sailboat(true, tier)), 0.05f, 700.0f, false, false, 240.0f, null, 2.0f);
            kit.Define("SailDown", set.Vary(tier => CoastBoats.Sailboat(false, tier)), 0.25f, 450.0f, false, true, 160.0f, null, 2.0f);
            kit.Define("Launch", set.Vary(CoastBoats.Launch), 0.25f, 300.0f, false, true, 160.0f, null, 2.0f);
            kit.Define("Rowboat", set.Vary(CoastBoats.Rowboat), 0.25f, 260.0f, false, true, 160.0f, null, 2.0f);
            kit.Define("Superyacht", set.Vary(CoastBoats.Superyacht), 0.20f, 0.0f, false, false, 240.0f, null, 2.0f);
            kit.Define("Jetty", CoastBoats.JettyDetail(), 0.15f, 420.0f);
            kit.Define("Buoy", CoastBoats.Buoy(), 0.30f, 400.0f, false, false, 160.0f, null, 2.0f);

            // The plain boats and plants stand in only below the level the fine ones start at,
            // and the plain walls and roofs change material.
            ShaderMaterial front = FineFrontMaterial(), tile = TileMaterial();
            foreach (Node child in town.Coast.GetChildren())
            {
                if (child is not GeometryInstance3D g) continue;
                string kind = child.Name.ToString().Split('_')[0];
                if (kind == "Front") set.Swap(g, front);
                if (kind == "Roof") set.Swap(g, tile);
                if (kind is "Yacht" or "Sailboat" or "Palm" or "Boulder") set.Show(g, 0.0f, 0.05f);
                if (kind is "Parasol") set.Show(g, 0.0f, 0.10f);
            }

            foreach (Building b in town.Buildings)
            {
                if (b.Kind == BuildingKind.House) DressHouse(d, b);
                if (b.Kind == BuildingKind.BeachHotel) DressBeachHotel(d, b);
                if (b.Kind == BuildingKind.GrandHotel) DressGrandHotel(d, b);
            }

            DressHarbour(d);
            DressVillage(d);
            DressBeach(d);
            DressBridge(d);
            DressLighthouse(d);
            DressSea(d);
            DressPlants(d);
            DressReef(d);
            DressRoadside(d); // last, so the random numbers above stay the same
            kit.Commit(set);
            town.Coast.AddChild(set);
        }

        // ---- Buildings ---------------------------------------------------

        /// <summary>The wall's distance from the nearest road and whether it can be seen from there.</summary>
        private static bool SeenFromRoad(Dressing d, Face f, float y, float reach, out float distance)
        {
            distance = float.MaxValue;
            bool seen = false;
            foreach (TrackPath road in d.Town.Roads)
            {
                for (int i = 0; i < road.Count; i += 4)
                {
                    Vector3 to = road.Points[i] - f.Middle;
                    float away = new Vector2(to.X, to.Z).Length() - road.HalfWidth(i);
                    if (away > reach || Mathf.Abs(road.Points[i].Y - y) > 60.0f) continue;
                    if (CoastKit.Flat(to).Dot(f.Out) < 0.12f) continue;
                    seen = true;
                    distance = Mathf.Min(distance, away);
                }
            }

            return seen;
        }

        /// <summary>True where another building stands right against this part of a wall.</summary>
        private static bool Against(Dressing d, Plot own, Vector3 p)
        {
            foreach (Plot other in d.Town.Plots)
            {
                if (other.Centre.IsEqualApprox(own.Centre)) continue;
                if (other.DistanceTo(new Vector2(p.X, p.Z)) < 0.9f) return true;
            }

            return false;
        }

        private static float ShaderHash(float x, float y)
        {
            // Matches hash() in the front shader, so shutters made here are the colour painted there.
            float F(float v) { return v - Mathf.Floor(v); }
            float a = F(x * 0.1031f), b = F(y * 0.1031f), c = F(x * 0.1031f);
            float k = a * (b + 33.33f) + b * (c + 33.33f) + c * (a + 33.33f);
            return F((a + k + b + k) * (c + k));
        }

        private static void DressHouse(Dressing d, Building b)
        {
            const float tall = 3.4f;
            float seed = b.Plot.Centre.X * 0.137f + b.Plot.Centre.Y * 0.271f;
            seed -= Mathf.Floor(seed);
            float pick = ShaderHash(Mathf.Floor(seed * 91.0f), 3.0f);
            Color shutters = Paints[pick < 0.35f ? 0 : (pick < 0.7f ? 1 : 2)], cream = new Color(0.93f, 0.89f, 0.80f);
            bool close = false;
            float best = float.MaxValue;
            Face street = default;
            foreach (Face f in Faces(b.Plot))
            {
                if (!SeenFromRoad(d, f, b.High - 6.0f, 62.0f, out float away)) continue;
                if (Against(d, b.Plot, f.Middle + f.Out * 0.8f)) continue;
                float ground = d.Ground(f.Middle + f.Out * 1.5f);
                bool near = away < 34.0f;
                close |= near;
                if (away < best) { best = away; street = f; }

                // Eaves and a course above the ground floor.
                int pieces = Mathf.Max(Mathf.RoundToInt(f.Wide), 1);
                for (int k = 0; near && k < pieces; k++)
                {
                    float x = ((k + 0.5f) / pieces - 0.5f) * f.Wide;
                    d.Kit.Add("Cornice", f.Stretch(x, b.High - 0.16f, 0.0f, new Vector3(f.Wide / pieces, 1, 1)), cream);
                }

                if (!near) d.Kit.Add("Trim", f.Stretch(0, b.High - 0.16f, 0.15f, new Vector3(f.Wide + 0.5f, 0.24f, 0.36f)), cream);
                d.Kit.Add("Trim", f.Stretch(0, ground + 0.35f, 0.05f, new Vector3(f.Wide + 0.16f, 0.9f, 0.20f)), new Color(0.72f, 0.66f, 0.56f));

                int n = Mathf.Max(Mathf.FloorToInt(f.Wide / 3.1f), 1);
                float bay = f.Wide / n;
                bool shops = near && away > 9.0f && f.Wide > 8.0f;
                float floorLine = ground + (shops ? 4.7f : 0.5f);
                int balconies = d.Chance(0.6f) ? d.Random.Next(n) : -1;
                for (int row = 0; ; row++)
                {
                    float y = b.High - 0.7f - row * tall - 1.6f; // middle of this row of windows
                    if (y - 0.9f < floorLine) break;
                    bool above = y - 0.9f > ground + 3.0f;
                    for (int k = 0; k < n; k++)
                    {
                        float x = ((k + 0.5f) / n - 0.5f) * f.Wide;
                        if (Against(d, b.Plot, f.Middle + f.Along * x + f.Out * 0.8f)) continue;
                        bool balcony = above && (k == balconies || (n > 3 && k == n - 1 - balconies)) && y + 1.6f < b.High;
                        d.Kit.Add(!balcony && d.Chance(0.22f) ? "WindowBox" : "Window", f.On(x, y), shutters);
                        if (balcony) d.Kit.Add("Balcony", f.On(x, y - 1.02f), Colors.White);
                        else if (above && near && d.Chance(0.07f)) d.Kit.Add("Cooler", f.On(x + bay * 0.5f - 0.2f, y - 0.9f), Colors.White);
                    }
                }

                if (shops)
                {
                    // Shop and cafe fronts along the pavement.
                    int fronts = Mathf.Max(Mathf.FloorToInt((f.Wide - 1.2f) / 4.2f), 1);
                    for (int k = 0; k < fronts; k++) d.Kit.Add("ShopFront", f.On((k - (fronts - 1) * 0.5f) * 4.2f, ground + 0.05f), d.Pick(new[] { new Color(0.16f, 0.40f, 0.38f), new Color(0.62f, 0.20f, 0.18f), new Color(0.18f, 0.30f, 0.50f), new Color(0.84f, 0.60f, 0.24f), new Color(0.40f, 0.44f, 0.30f) }));
                    d.Kit.Add("Trim", f.Stretch(0, ground + 4.15f, 0.10f, new Vector3(f.Wide + 0.2f, 0.26f, 0.32f)), cream);
                    // A cafe on a first-floor terrace, over the heads of anyone driving past.
                    int lengths = Mathf.FloorToInt((f.Wide - 1.0f) / 4.0f);
                    float floor = ground + 5.05f;
                    Color cloth = d.Pick(Shirts), petals = d.Pick(Shirts);
                    for (int k = 0; away > 12.0f && k < lengths; k++)
                    {
                        float x = (k - (lengths - 1) * 0.5f) * 4.0f;
                        d.Kit.Add("Terrace", f.On(x, floor), petals);
                        foreach (float at in new[] { x - 1.0f, x + 1.0f })
                        {
                            if (d.Chance(0.72f)) d.Kit.Add("CafeTable", f.On(at, floor, 1.75f + d.Rand(-0.15f, 0.15f)), cloth);
                            if (d.Chance(0.55f)) d.Someone(f.On(at + d.Rand(0.7f, 1.0f), floor, d.Rand(0.9f, 2.8f)).Origin, d.Chance(0.6f) ? f.Out : f.Along);
                        }
                    }
                }
                else if (near)
                {
                    d.Kit.Add("Door", f.On((d.Random.Next(n) + 0.5f) / n * f.Wide - f.Wide * 0.5f + bay * 0.5f * (n > 1 ? 0 : 0), ground), shutters);
                }
            }

            // The roof.
            if (best > 130.0f) return;
            var frame = new Transform3D(new Basis(new Vector3(b.Plot.Along.X, 0, b.Plot.Along.Y), Vector3.Up, new Vector3(-b.Plot.Along.Y, 0, b.Plot.Along.X)), new Vector3(b.Plot.Centre.X, b.High, b.Plot.Centre.Y));
            Transform3D Up(float x, float y, float z) => frame * new Transform3D(Basis.Identity, new Vector3(x * b.Plot.HalfLength, y, z * b.Plot.HalfDepth));
            if (b.Roof > 0.0f)
            {
                d.Kit.Add("Chimney", Up(d.Chance(0.5f) ? 0.34f : -0.34f, b.Roof * 0.62f, d.Rand(-0.3f, 0.3f)), b.Wall);
                if (d.Chance(0.4f)) d.Kit.Add("Aerial", Up(d.Rand(-0.3f, 0.3f), b.Roof, 0), Colors.White);
                if (close && b.Plot.HalfLength > 4.8f && !street.Sideways && d.Chance(0.7f))
                {
                    foreach (float x in b.Plot.HalfLength > 6.2f ? new[] { -0.36f, 0.36f } : new[] { 0.0f })
                    {
                        d.Kit.Add("Dormer", new Transform3D(new Basis(street.Along, Vector3.Up, street.Out), Up(x, b.Roof * 0.30f, street.Sign * 0.70f).Origin), b.Wall);
                    }
                }
            }
            else
            {
                Vector3 look = street.Out == Vector3.Zero ? Vector3.Forward : street.Out;
                if (Mathf.Min(b.Plot.HalfDepth, b.Plot.HalfLength) > 4.0f) d.Kit.Add("RoofTerrace", Facing(Up(0, 0.9f, 0).Origin, look), d.Pick(Shirts));
                if (d.Chance(0.5f)) d.Kit.Add("Washing", Facing(Up(0.0f, 0.9f, -0.62f).Origin, look), d.Pick(Shirts));
                d.Kit.Add("Aerial", Up(0.8f, 0.9f, 0.7f), Colors.White);
            }
        }

        private static void DressBeachHotel(Dressing d, Building b)
        {
            const float tall = 3.6f;
            float seed = b.Plot.Centre.X * 0.137f + b.Plot.Centre.Y * 0.271f;
            seed -= Mathf.Floor(seed);
            Color cushion = d.Pick(Shirts);
            foreach (Face f in Faces(b.Plot))
            {
                if (!SeenFromRoad(d, f, b.High - 10.0f, 90.0f, out float away)) continue;
                float ground = d.Ground(f.Middle + f.Out * 2.0f);
                bool front = !f.Sideways && away < 30.0f;
                // The tall fin of colour, where the shader paints it: measured from the plot's low side.
                float fin = f.Wide * (seed < 0.5f ? 0.30f : 0.70f) - f.Wide * 0.5f;
                Vector2 low = f.Sideways ? b.Plot.Across : b.Plot.Along;
                if (new Vector2(f.Along.X, f.Along.Z).Dot(low) < 0.0f) fin = -fin;
                for (int row = 0; ; row++)
                {
                    float floor = b.High - 1.6f - row * tall - 2.65f; // just under this row of windows
                    if (floor < ground + 4.2f) break;
                    if (!front)
                    {
                        d.Kit.Add("Trim", f.Stretch(0, floor - 0.2f, 0.25f, new Vector3(f.Wide + 0.4f, 0.34f, 0.6f)), White);
                        continue;
                    }

                    // Balconies either side of the fin.
                    foreach (var part in new[] { (-f.Wide * 0.5f + 1.0f, fin - 2.4f), (fin + 2.4f, f.Wide * 0.5f - 1.0f) })
                    {
                        float room = part.Item2 - part.Item1;
                        int bays = Mathf.RoundToInt(room / 4.0f);
                        for (int k = 0; k < bays; k++)
                        {
                            float x = part.Item1 + (k + 0.5f) * room / bays;
                            d.Kit.Add("HotelBalcony", f.Stretch(x, floor, 0.0f, new Vector3(room / bays / 4.0f, 1, 1)), cushion);
                            if (d.Chance(0.10f)) d.Someone(f.On(x - 0.9f, floor, 1.1f).Origin, f.Out);
                        }
                    }
                }

                if (!front) continue;
                foreach (float side in new[] { -1.0f, 1.0f }) d.Kit.Add("Trim", f.Stretch(fin + side * 2.2f, (b.High + ground) * 0.5f + 2.0f, 0.5f, new Vector3(0.35f, b.High - ground + 1.0f, 1.2f)), White);
                // The way in: a canopy, glass doors, and where no car can get to it, planting, parked cars and guests.
                float entry = fin > 0 ? fin - f.Wide * 0.26f : fin + f.Wide * 0.26f;
                d.Kit.Add("Trim", f.Stretch(entry, ground + 4.6f, 1.7f, new Vector3(8.5f, 0.45f, 3.4f)), White);
                d.Kit.Add("Trim", f.Stretch(entry, ground + 4.6f, 3.45f, new Vector3(8.6f, 0.62f, 0.14f)), cushion);
                for (int k = -1; k <= 1; k++) d.Kit.Add("ShopFront", f.On(entry + k * 4.1f, ground + 0.05f), new Color(0.80f, 0.80f, 0.78f));
                for (int k = 0; k < 2; k++) if (d.Chance(0.7f)) d.Stand("Car", f.On(entry + (k == 0 ? -7.5f : 7.0f), 0, 3.2f).Origin, f.Along, d.Pick(Shirts), 1.0f, 1.0f, 5.5f);
                foreach (float x in new[] { -5.0f, 5.0f }) d.Stand("FlowerTub", f.On(entry + x, ground, 1.6f).Origin, f.Out, d.Pick(Shirts), 0.8f, 1.0f, 5.5f);
                for (float x = -f.Wide * 0.5f + 1.5f; x < f.Wide * 0.5f - 1.0f; x += 1.7f)
                {
                    if (Mathf.Abs(x - entry) < 9.5f) continue;
                    Vector3 p = f.On(x, ground + 0.35f, 0.9f).Origin;
                    d.Kit.Add(d.Chance(0.5f) ? "FlowerBush" : "FineBush", new Transform3D(new Basis(Vector3.Up, d.Rand(0, 6)).Scaled(new Vector3(1.9f, 1.5f, 1.9f)), p), d.Pick(new[] { new Color(0.95f, 0.28f, 0.55f), new Color(0.98f, 0.60f, 0.20f), new Color(0.98f, 0.95f, 0.92f) }));
                }

                for (int k = 0; k < 4; k++) d.StandSomeone(f.On(entry + d.Rand(-6, 6), ground, d.Rand(1.5f, 4.5f)).Origin, d.Chance(0.5f) ? f.Along : -f.Along, 5.5f);

                // Roof terrace over the front: rail, loungers, palms in tubs.
                float roof = b.High + 0.8f;
                for (float x = -f.Wide * 0.5f + 2.0f; x < f.Wide * 0.5f - 1.5f; x += 4.2f)
                {
                    if (d.Chance(0.75f)) d.Kit.Add("BeachSet", new Transform3D(new Basis(f.Along, Vector3.Up, f.Out), f.On(x, roof, -1.9f).Origin), cushion);
                    if (d.Chance(0.25f)) d.Someone(f.On(x + 1.6f, roof, -1.0f).Origin, f.Out);
                }

                d.Kit.Add("Trim", f.Stretch(0, roof + 1.0f, -0.35f, new Vector3(f.Wide - 0.6f, 0.08f, 0.08f)), White);
                for (float x = -f.Wide * 0.5f + 0.4f; x < f.Wide * 0.5f; x += 1.9f) d.Kit.Add("Trim", f.Stretch(x, roof + 0.5f, -0.35f, new Vector3(0.06f, 1.0f, 0.06f)), White);
                foreach (float side in new[] { -1.0f, 1.0f }) d.Kit.Add("FinePalm", Facing(f.On(side * (f.Wide * 0.5f - 2.2f), roof - 0.2f, -3.0f).Origin, f.Out, 0.42f), Colors.White);
            }

            var top = new Vector3(b.Plot.Centre.X, b.High + b.Roof + 0.7f, b.Plot.Centre.Y);
            d.Kit.Add("RoofPlant", Facing(top, new Vector3(b.Plot.Across.X, 0, b.Plot.Across.Y)), b.Wall);
            for (int k = 0; k < 3; k++) d.Kit.Add("Aerial", new Transform3D(new Basis(Vector3.Up, k), top + new Vector3(b.Plot.Along.X, 0, b.Plot.Along.Y) * (k * 1.6f - 6.5f)), White);
        }

        private static void DressGrandHotel(Dressing d, Building b)
        {
            const float tall = 5.6f;
            var stone = new Color(0.95f, 0.92f, 0.85f);
            foreach (Face f in Faces(b.Plot))
            {
                if (!SeenFromRoad(d, f, b.High - 10.0f, 260.0f, out float away)) continue;
                float ground = d.Ground(f.Middle + f.Out * 2.0f);
                bool inside = false;
                foreach (Vector3 p in new[] { f.Middle + f.Out * 3.0f }) inside |= d.FromRoad(new Vector3(p.X, b.High - 24.0f, p.Z)) < 6.0f;
                int n = Mathf.Max(Mathf.FloorToInt(f.Wide / 4.4f), 1);
                for (int row = 0; ; row++)
                {
                    float y = b.High - 1.8f - row * tall;
                    float floor = y - 4.5f;
                    if (floor < ground + 0.8f) break;
                    d.Kit.Add("Trim", f.Stretch(0, y - 5.2f, 0.18f, new Vector3(f.Wide + 0.3f, 0.36f, 0.42f)), stone);
                    for (int k = 0; !inside && k < n; k++)
                    {
                        float x = ((k + 0.5f) / n - 0.5f) * f.Wide;
                        if (Mathf.Abs(x) > f.Wide * 0.5f - 1.7f) continue;
                        d.Kit.Add("GrandBalcony", f.On(x, floor), new Color(0.80f, 0.24f, 0.22f));
                    }
                }

                d.Kit.Add("Trim", f.Stretch(0, b.High - 0.25f, 0.35f, new Vector3(f.Wide + 0.7f, 0.45f, 0.8f)), stone);
                for (float x = -f.Wide * 0.5f + 0.5f; x < f.Wide * 0.5f; x += 1.0f) d.Kit.Add("Trim", f.Stretch(x, b.High + 1.65f, -0.2f, new Vector3(0.26f, 0.9f, 0.26f)), stone);
                d.Kit.Add("Trim", f.Stretch(0, b.High + 2.15f, -0.2f, new Vector3(f.Wide + 0.4f, 0.22f, 0.45f)), stone);
            }
        }

        // ---- Along the road ----------------------------------------------

        private static void DressHarbour(Dressing d)
        {
            Town town = d.Town;
            TrackPath path = town.Path;
            CoastPlace quay = Find(path, CoastKind.Quay);
            float sea = path.WaterLevel;
            for (int i = quay.From + 8; i < quay.To + 4; i++)
            {
                int k = path.Wrap(i);
                Vector3 along = CoastKit.Flat(path.Tangents[k]), right = CoastKit.Flat(path.Rights[k]);
                float half = path.HalfWidth(k);
                int step = i - quay.From;
                // The quayside: lamps, and bollards along its edge.
                if (step % 9 == 0)
                {
                    PutBeside(d, "LampPost", path, i, -1, 4.8f, along, d.Pick(HullColors));
                    PutBeside(d, "LampPost", path, i + 4, 1, 5.0f, along, d.Pick(HullColors));
                }

                if (step % 4 == 2) PutBeside(d, "Bollard", path, i, -1, 5.4f, along, White);
                if (step % 9 == 5) PutBeside(d, "Bench", path, i, 1, 5.7f, -right, White);
                // The promenade in front of the houses: cafe tables, stalls, tubs and strollers.
                Vector3 At(float out_) => path.Points[k] + right * (half + out_);
                if (step % 2 == 0 && d.Chance(0.62f)) d.Stand("CafeTable", At(d.Rand(12.0f, 13.6f)) + along * d.Rand(-0.6f, 0.6f), -right, d.Pick(Shirts), 1.1f);
                if (step % 14 == 6) d.Stand("Stall", At(11.3f), -right, d.Pick(Shirts), 1.4f, 1.0f, 10.5f);
                if (step % 11 == 3) d.Stand("FlowerTub", At(11.0f), -right, d.Pick(Shirts), 0.8f, 1.0f, 10.0f);
                if (step % 17 == 9) d.Stand("Scooter", At(11.6f), along, d.Pick(Shirts), 0.8f);
                if (d.Chance(0.55f)) d.StandSomeone(At(d.Rand(10.8f, 14.6f)), d.Chance(0.5f) ? -right : along, 10.5f);
            }

            // The jetties: planks and posts on the plain ones, small boats along both sides, people.
            for (int i = quay.From + 12; i < quay.To - 4; i += 28)
            {
                Vector3 out_ = -CoastKit.Flat(path.Rights[path.Wrap(i)]), edge = path.Point(i) + out_ * (path.HalfWidth(path.Wrap(i)) + 7.5f), side = out_.Cross(Vector3.Up);
                edge.Y = sea;
                Vector3 deck = edge + out_ * 24.0f + Vector3.Up * 1.1f;
                d.Kit.Add("Jetty", Facing(deck, out_), White);
                for (int n = 0; n < 6; n++) if (d.Chance(0.7f)) d.Someone(deck + out_ * d.Rand(-20.0f, 23.0f) + side * d.Rand(-1.0f, 1.0f) + Vector3.Up * 0.1f, d.Chance(0.5f) ? out_ : -out_);
                for (float along = 30.0f; along < 49.0f; along += 5.4f)
                {
                    foreach (float s in new[] { -1.0f, 1.0f })
                    {
                        Vector3 p = edge + out_ * along + side * s * 6.4f;
                        if (town.Land.Height(p.X, p.Z) > sea - 1.0f || NearBoat(town, p, 8.0f)) continue;
                        Kit(d, d.Chance(0.55f) ? "Launch" : "Rowboat", p, side * -s, 1.0f, 0.8f);
                    }
                }
            }

            // A second and third row out from the quay: masts, mostly.
            for (int i = quay.From + 8; i < quay.To + 26; i += 4)
            {
                int k = path.Wrap(i);
                Vector3 out_ = -CoastKit.Flat(path.Rights[k]), along = CoastKit.Flat(path.Tangents[k]);
                for (int row = 0; row < 3; row++)
                {
                    Vector3 p = path.Points[k] + out_ * (path.HalfWidth(k) + 66.0f + row * 19.0f + d.Rand(-2, 2)) + along * d.Rand(-2.0f, 2.0f);
                    p.Y = sea;
                    if (!d.Chance(0.62f) || town.Land.Height(p.X, p.Z) > sea - 2.0f || NearBoat(town, p, 13.0f)) continue;
                    Kit(d, d.Chance(0.8f) ? "SailDown" : "YachtB", p, d.Chance(0.5f) ? along : -along, d.Rand(0.9f, 1.2f), 0.5f);
                }
            }
        }

        private static void Kit(Dressing d, string name, Vector3 p, Vector3 stern, float size, float bob) { d.Kit.Add(name, Facing(p, stern, size), d.Pick(HullColors), bob); }

        private static bool NearBoat(Town town, Vector3 p, float reach)
        {
            foreach (string kind in new[] { "Yacht", "Sailboat" })
            {
                foreach (Transform3D t in town.Kit.Placed(kind))
                {
                    if (new Vector2(t.Origin.X - p.X, t.Origin.Z - p.Z).Length() < reach) return true;
                }
            }

            return false;
        }

        /// <summary>Stands something slim beside the road, on the pavement or the ground, unless a building or another road is there.</summary>
        private static void PutBeside(Dressing d, string name, TrackPath path, int i, int side, float out_, Vector3 facing, Color tint)
        {
            i = path.Wrap(i);
            Vector3 p = path.Points[i] + CoastKit.Flat(path.Rights[i]) * side * (path.HalfWidth(i) + out_);
            float ground = d.Ground(p), pavement = path.Points[i].Y - 0.35f;
            p.Y = out_ <= Pavement + 0.4f ? Mathf.Max(ground, pavement) : ground;
            if (!d.Town.Free(new Vector2(p.X, p.Z), 0.6f) || d.FromRoad(p) < Mathf.Min(out_ - 0.8f, 4.0f) || d.Reach.Near(p, 0.3f)) return;
            d.Kit.Add(name, Facing(p, facing), tint);
        }

        private static void DressVillage(Dressing d)
        {
            TrackPath path = d.Town.Path;
            CoastPlace village = Find(path, CoastKind.Village);
            for (int i = village.From + 6; i < village.To - 4; i++)
            {
                Vector3 along = CoastKit.Flat(path.Tangents[i]), right = CoastKit.Flat(path.Rights[i]);
                float half = path.HalfWidth(i);
                foreach (int side in new[] { -1, 1 })
                {
                    if ((i + side * 5) % 16 == 0) PutBeside(d, "LampPost", path, i, side, 2.9f, along, d.Pick(HullColors));
                    if ((i + side * 3) % 11 == 0) PutBeside(d, "FlowerTub", path, i, side, 3.0f, along, d.Pick(Shirts));
                    if ((i + side * 7) % 23 == 0) PutBeside(d, "Scooter", path, i, side, 3.1f, along, d.Pick(Shirts));
                }

                // Flags across the street, from house to house and well above the car.
                if (i % 13 != 0) continue;
                float reach = half + 4.4f;
                Vector3 l = path.Points[i] - right * reach, r = path.Points[i] + right * reach;
                if (d.Town.Free(new Vector2(l.X, l.Z), 3.0f) || d.Town.Free(new Vector2(r.X, r.Z), 3.0f)) continue;
                bool gate = false;
                foreach (int turnIn in path.BrakeBoards) for (int n = 1; n <= 3; n++) gate |= Mathf.Abs(path.Wrap(turnIn - n * 25) - i) < 14;
                if (gate) continue; // don't hang anything over a brake board
                var basis = new Basis(right * (reach * 2.0f + 2.0f), Vector3.Up, right.Cross(Vector3.Up));
                d.Kit.Add("Bunting", new Transform3D(basis, path.Points[i] + Vector3.Up * 13.5f), White);
            }

            // Open corners between the houses get parked cars, trees and people.
            for (int i = village.From - 30; i < village.To + 60; i += 3)
            {
                int k = path.Wrap(i);
                Vector3 right = CoastKit.Flat(path.Rights[k]), along = CoastKit.Flat(path.Tangents[k]);
                foreach (float side in new[] { -1.0f, 1.0f })
                {
                    Vector3 p = path.Points[k] + right * side * (path.HalfWidth(k) + d.Rand(12.0f, 20.0f));
                    if (d.Chance(0.25f)) d.Stand("Car", p, along, d.Pick(Shirts), 2.4f);
                    else if (d.Chance(0.4f)) d.StandSomeone(p, -right * side);
                }
            }
        }

        private static void DressBeach(Dressing d)
        {
            Town town = d.Town;
            TrackPath path = town.Path;
            CoastPlace beach = Find(path, CoastKind.Beach);
            foreach (Transform3D t in town.Kit.Placed("Parasol"))
            {
                d.Kit.Add(d.Reach.Near(t.Origin, 1.6f) ? "BeachParasol" : "BeachSet", new Transform3D(t.Basis, t.Origin), d.Pick(new[] { new Color(0.95f, 0.30f, 0.30f), new Color(0.10f, 0.60f, 0.72f), new Color(0.99f, 0.76f, 0.20f), new Color(0.98f, 0.55f, 0.62f), new Color(0.20f, 0.66f, 0.45f) }));
            }

            int spot = 0;
            for (int i = beach.From; i < beach.To + 16; i++)
            {
                int k = path.Wrap(i);
                Vector3 along = CoastKit.Flat(path.Tangents[k]), sea = -CoastKit.Flat(path.Rights[k]);
                float half = path.HalfWidth(k);
                if ((i - beach.From) % 9 == 0) PutBeside(d, "LampPost", path, i, 1, 5.4f, along, d.Pick(Shirts));
                if ((i - beach.From) % 18 == 5) PutBeside(d, "Bench", path, i, 1, 5.9f, sea, White);
                if ((i - beach.From) % 18 == 11) PutBeside(d, "FlowerTub", path, i, 1, 6.2f, sea, d.Pick(Shirts));
                if (d.Chance(0.30f)) d.StandSomeone(path.Points[k] - sea * (half + d.Rand(11.0f, 12.6f)), along, 10.5f);
                // Out where the sand goes under: people paddling, lying on lilos, a bar on stilts, a net.
                float edge = half + 24.0f;
                while (edge < half + 80.0f && d.Ground(path.Points[k] + sea * edge) > town.Land.Sea - 0.15f) edge += 0.5f;
                if (edge >= half + 80.0f) continue;
                Vector3 shore = path.Points[k] + sea * edge;
                shore.Y = town.Land.Sea;
                for (int n = 0; n < 2; n++)
                {
                    Vector3 p = shore + sea * d.Rand(2.5f, 12.0f) + along * d.Rand(-1, 1);
                    float bed = d.Ground(p);
                    if (d.Reach.Near(p, 0.5f) || bed > town.Land.Sea - 0.1f) continue;
                    p.Y = Mathf.Max(bed, town.Land.Sea - 1.15f);
                    if (d.Chance(0.42f)) d.Someone(p, d.Chance(0.5f) ? -sea : along);
                    else if (d.Chance(0.25f)) d.Kit.Add("Sunbather", Facing(new Vector3(p.X, town.Land.Sea + 0.04f, p.Z), along.Rotated(Vector3.Up, d.Rand(-0.8f, 0.8f))), d.Pick(Shirts), 0.4f);
                }

                if ((i - beach.From) % 22 != 12) continue;
                bool bar = spot++ % 2 == 0;
                Vector3 place = shore + sea * (bar ? 9.0f : 7.0f);
                if (d.Reach.Near(place, 4.5f)) continue;
                place.Y = bar ? town.Land.Sea + 0.9f : Mathf.Max(d.Ground(place), town.Land.Sea - 0.8f);
                d.Kit.Add(bar ? "BeachBar" : "Volleyball", Facing(place, bar ? -sea : along), d.Pick(Shirts));
                for (int n = 0; n < 4; n++) d.Someone(place + along * d.Rand(-3.4f, 3.4f) + sea * (d.Chance(0.5f) ? 2.9f : -2.9f), bar ? -sea : along);
            }

            // Small boats pulled up at the water's edge and pottering about off the beach.
            for (int i = beach.From + 5; i < beach.To; i += 10)
            {
                Vector3 sea = -CoastKit.Flat(path.Rights[i]), along = CoastKit.Flat(path.Tangents[i]);
                Vector3 p = path.Points[i] + sea * (path.HalfWidth(i) + d.Rand(75.0f, 120.0f));
                p.Y = town.Land.Sea;
                if (town.Land.Height(p.X, p.Z) < p.Y - 1.0f && !NearBoat(town, p, 14.0f)) Kit(d, d.Chance(0.6f) ? "Launch" : "SailUp", p, along.Rotated(Vector3.Up, d.Rand(-0.6f, 0.6f)), 1.0f, 1.0f);
            }
        }

        private static void DressBridge(Dressing d)
        {
            TrackPath path = d.Town.Path;
            CoastPlace bridge = Find(path, CoastKind.Bridge);
            for (int i = bridge.From; i < bridge.To; i += 15)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    // Outside the glass, standing on the edge of the deck and leaning in.
                    if (Wall(path, i, side) <= 0.0f) continue;
                    Vector3 p = path.Points[i] + CoastKit.Flat(path.Rights[i]) * side * (path.HalfWidth(i) + 1.15f);
                    if (d.Town.Land.OnGround(path, i)) continue;
                    d.Kit.Add("BridgeLamp", Facing(p, CoastKit.Flat(path.Tangents[i]) * side * -1.0f), White);
                }
            }
        }

        private static void DressLighthouse(Dressing d)
        {
            (Vector3 foot, float lamp, float room) = d.Town.Light;
            var detail = new MeshInstance3D { Name = "LighthouseDetail", Mesh = CoastProps.LighthouseDetail(lamp), MaterialOverride = FixedPieces(d), Position = foot };
            d.Set.AddChild(detail);
            d.Set.Show(detail, 0.10f);
            for (int k = 0; k < 34; k++)
            {
                float a = d.Rand(0, 6.28f), r = room * d.Rand(0.42f, 0.98f), size = d.Rand(1.2f, 4.6f);
                Vector3 p = foot + new Vector3(Mathf.Cos(a) * r, 0.2f, Mathf.Sin(a) * r);
                if (d.FromRoad(p) < 5.0f || d.Reach.Near(p, size * 0.5f)) continue;
                AddRock(d, "Stone", new Transform3D(new Basis(new Vector3(d.Rand(-0.4f, 0.4f), 1, d.Rand(-0.4f, 0.4f)).Normalized(), a * 3.0f).Scaled(new Vector3(size, size * 0.65f, size)), p), d.Ground(p));
            }

            for (int k = 0; k < 14; k++)
            {
                float a = d.Rand(0, 6.28f), r = room * d.Rand(0.5f, 0.9f);
                Vector3 p = foot + new Vector3(Mathf.Cos(a) * r, 0.9f, Mathf.Sin(a) * r);
                if (d.FromRoad(p) > 5.0f) d.Kit.Add("FlowerBush", new Transform3D(new Basis(Vector3.Up, a).Scaled(Vector3.One * d.Rand(1.6f, 2.8f)), p), d.Pick(new[] { new Color(0.95f, 0.28f, 0.55f), new Color(0.99f, 0.85f, 0.35f) }));
            }
        }

        /// <summary>The piece shader reads each copy's own data; a single mesh has none, so it gets a plain white copy.</summary>
        private static Material FixedPieces(Dressing d)
        {
            var paint = PieceMaterial();
            d.Set.Follow(paint);
            return paint;
        }

        // ---- The water ---------------------------------------------------

        private static void DressSea(Dressing d)
        {
            Town town = d.Town;
            TrackPath path = town.Path;
            float sea = path.WaterLevel;
            int count = 0;
            foreach (Transform3D t in town.Kit.Placed("Yacht"))
            {
                bool moored = (count++, t.Basis.Scale.X).Item2 > 0.0f && NearQuay(path, t.Origin);
                string kind = d.Chance(0.45f) ? "YachtB" : "YachtA";
                d.Kit.Add(kind, t, d.Pick(HullColors), moored ? 0.35f : 0.8f);
                if (!moored) continue;
                // People on deck.
                for (int n = 0; n < 3; n++)
                {
                    var spot = new[] { new Vector3(-0.9f, 1.57f, 7.6f), new Vector3(1.0f, 3.82f, 5.4f), new Vector3(-1.2f, 3.82f, 4.6f) }[n];
                    if (d.Chance(0.5f)) d.Someone(t * spot, t.Basis.Z, 1.0f);
                }
            }

            foreach (Transform3D t in town.Kit.Placed("Sailboat"))
            {
                d.Kit.Add(NearQuay(path, t.Origin) ? "SailDown" : "SailUp", t, d.Pick(HullColors), 0.9f);
            }

            // Superyachts at anchor where the road looks out to sea.
            CoastPlace quay = Find(path, CoastKind.Quay), cliff = Find(path, CoastKind.Lookout), bridge = Find(path, CoastKind.Bridge), beach = Find(path, CoastKind.Beach);
            var anchored = new List<Vector3>();
            foreach (var want in new[] { (quay.From + 60, 165.0f), (quay.To + 26, 150.0f), (cliff.From + 14, 170.0f), (cliff.To + 10, 200.0f), (beach.From + 70, 190.0f), (bridge.From + 40, 150.0f), (bridge.To - 40, 170.0f) })
            {
                for (int tries = 0; tries < 14; tries++)
                {
                    int i = path.Wrap(want.Item1 + (tries % 2 == 0 ? tries : -tries) * 3);
                    Vector3 p = path.Points[i] - CoastKit.Flat(path.Rights[i]) * (path.HalfWidth(i) + want.Item2 + tries * 5.0f);
                    p.Y = sea;
                    var plot = new Plot { Centre = new Vector2(p.X, p.Z), Along = Vector2.Right, HalfLength = 32, HalfDepth = 32 };
                    if (town.Land.Height(p.X, p.Z) > sea - 5.0f || !town.ClearOfRoads(plot, sea - 6.0f, sea + 24.0f, 12.0f) || NearBoat(town, p, 34.0f) || anchored.Exists(q => q.DistanceTo(p) < 90.0f)) continue;
                    Vector3 heading = CoastKit.Flat(path.Tangents[i]).Rotated(Vector3.Up, d.Rand(-0.5f, 0.5f));
                    d.Kit.Add("Superyacht", Facing(p, heading, d.Rand(0.95f, 1.15f)), new[] { new Color(0.95f, 0.95f, 0.94f), new Color(0.07f, 0.13f, 0.26f), new Color(0.62f, 0.68f, 0.72f) }[anchored.Count % 3], 0.25f);
                    Kit(d, "Launch", p + CoastKit.Flat(path.Rights[i]) * 14.0f, heading, 1.0f, 0.8f);
                    anchored.Add(p);
                    break;
                }
            }

            // Buoys marking the way under the bridge, and gulls over the water and the harbour.
            for (int i = bridge.From + 10; i < bridge.To; i += 24)
            {
                foreach (float side in new[] { -1.0f, 1.0f })
                {
                    Vector3 p = path.Points[i] + CoastKit.Flat(path.Rights[i]) * side * (path.HalfWidth(i) + 30.0f);
                    p.Y = sea;
                    if (town.Land.Height(p.X, p.Z) < sea - 2.0f) d.Kit.Add("Buoy", new Transform3D(Basis.Identity, p), side < 0 ? new Color(0.85f, 0.15f, 0.14f) : new Color(0.10f, 0.55f, 0.30f), 1.0f);
                }
            }

            for (int i = 0; i < path.Count; i += 7)
            {
                bool shore = (i > quay.From && i < quay.To) || i > path.Count + quay.From || (i > cliff.From - 20 && i < cliff.To + 20) || (i > beach.From && i < bridge.To);
                if (!shore) continue;
                Vector3 p = path.Points[i] - CoastKit.Flat(path.Rights[i]) * d.Rand(24.0f, 70.0f) + Vector3.Up * d.Rand(9.0f, 24.0f);
                d.Kit.Add("Gull", new Transform3D(Basis.Identity, p), White, -d.Rand(9.0f, 22.0f));
            }
        }

        private static bool NearQuay(TrackPath path, Vector3 p)
        {
            CoastPlace quay = Find(path, CoastKind.Quay);
            for (int i = quay.From; i < quay.To; i += 4)
            {
                if (new Vector2(path.Point(i).X - p.X, path.Point(i).Z - p.Z).Length() < 48.0f) return true;
            }

            return false;
        }

        private static void DressPlants(Dressing d)
        {
            foreach (Transform3D t in d.Town.Kit.Placed("Palm")) d.Kit.Add("FinePalm", t, Colors.White);
            // Leafy ones stand over the plain round bushes and cones, a touch larger, so far away the plain ones carry on.
            Color[] flowers = { new Color(0.95f, 0.26f, 0.56f), new Color(0.99f, 0.84f, 0.32f), new Color(0.98f, 0.55f, 0.24f), new Color(0.96f, 0.95f, 0.92f) };
            foreach (Transform3D t in d.Town.Kit.Placed("Bush"))
            {
                Vector3 size = t.Basis.Scale;
                if (d.FromRoad(t.Origin) > 170.0f || d.Town.Light.foot.DistanceTo(t.Origin) < d.Town.Light.room) continue;
                bool wide = size.Y < size.X * 0.6f; // the crown of an umbrella pine
                d.Kit.Add(!wide && d.Chance(0.3f) ? "FlowerBush" : "FineBush", new Transform3D(t.Basis.Scaled(new Vector3(1.28f, 1.35f, 1.28f)), t.Origin - Vector3.Up * size.Y * 0.12f), d.Pick(flowers));
            }

            foreach (Transform3D t in d.Town.Kit.Placed("Cone"))
            {
                Vector3 size = t.Basis.Scale;
                if (size.Y < 6.5f || size.X > 2.6f || size.X < 2.0f) continue; // only the cypresses
                d.Kit.Add("FineCypress", new Transform3D(t.Basis.Scaled(new Vector3(1.05f, 1.0f, 1.05f)), t.Origin), White);
            }
        }

        // ---- Under the sea -----------------------------------------------

        private static void DressReef(Dressing d)
        {
            Town town = d.Town;
            TrackPath road = town.Path.Branch;
            CoastPlace glass = road != null ? Find(road, CoastKind.GlassTunnel) : null;
            if (glass == null) return;
            ShaderMaterial deep = DeepMaterial();
            d.Set.Follow(deep);
            for (int k = 0; k < 3; k++) d.Kit.Define("Coral" + k, CoastProps.Coral(k), 0.10f, 85.0f, false, true, 60.0f, deep);
            d.Kit.Define("Kelp", CoastProps.Kelp(), 0.20f, 170.0f, false, true, 80.0f, deep, 2.0f);
            d.Kit.Define("SeaRock", CoastProps.Rock(), 0.10f, 190.0f, false, false, 80.0f, deep);
            for (int k = 0; k < 3; k++) d.Kit.Define("Animal" + k, CoastProps.SeaAnimal(k), 0.20f, 0.0f, false, false, 400.0f, deep, 30.0f);
            d.Kit.Define("Wreck", CoastProps.Wreck(), 0.10f, 0.0f, false, false, 400.0f, deep);
            Color[] coral = { new Color(0.95f, 0.45f, 0.45f), new Color(0.98f, 0.66f, 0.35f), new Color(0.75f, 0.45f, 0.85f), new Color(0.95f, 0.85f, 0.45f), new Color(0.45f, 0.80f, 0.70f), new Color(0.96f, 0.60f, 0.76f) };
            float roof = town.Path.WaterLevel - 4.0f;
            bool Clear(Vector3 p, float reach, float low, float high, float room) => town.ClearOfRoads(new Plot { Centre = new Vector2(p.X, p.Z), Along = Vector2.Right, HalfLength = reach, HalfDepth = reach }, low, high, room);

            // The wreck lies where the tunnel bends round it.
            Vector3 wreck = Vector3.Zero;
            for (int i = (glass.From + glass.To) / 2, tries = 0; tries < 60 && wreck == Vector3.Zero; tries++)
            {
                int at = i + (tries / 2) * (tries % 2 == 0 ? 2 : -2);
                foreach (float side in new[] { 1.0f, -1.0f })
                {
                    Vector3 p = road.Point(at) + CoastKit.Flat(road.Rights[road.Wrap(at)]) * side * (road.HalfWidth(at) + 19.0f);
                    p.Y = d.Ground(p);
                    if (at < glass.From + 20 || at > glass.To - 20 || p.Y > roof - 9.0f || !Clear(p, 11.5f, p.Y, p.Y + 10.0f, 2.5f)) continue;
                    wreck = p;
                    d.Kit.Add("Wreck", Facing(p + Vector3.Down * 0.8f, CoastKit.Flat(road.Tangents[road.Wrap(at)]).Rotated(Vector3.Up, 0.35f)), White);
                    d.Kit.Add("Animal2", new Transform3D(Basis.Identity, p + Vector3.Up * 7.0f), White, 12.0f);
                    break;
                }
            }

            for (int i = glass.From - 4; i < glass.To + 4; i++)
            {
                int k = road.Wrap(i);
                foreach (float side in new[] { -1.0f, 1.0f })
                {
                    Vector3 out_ = CoastKit.Flat(road.Rights[k]) * side;
                    for (int n = 0; n < 3; n++)
                    {
                        Vector3 p = road.Points[k] + out_ * (road.HalfWidth(k) + 3.6f + 26.0f * Mathf.Pow(d.Rand(0, 1), 1.7f)) + CoastKit.Flat(road.Tangents[k]) * d.Rand(-1, 1);
                        p.Y = d.Ground(p) - 0.15f;
                        float size = d.Rand(0.8f, 1.9f);
                        if (p.Y > roof - 4.0f || !Clear(p, size, p.Y, p.Y + 8.0f, 2.6f) || (wreck != Vector3.Zero && p.DistanceTo(wreck) < 13.0f)) continue;
                        var basis = new Basis(Vector3.Up, d.Rand(0, 6.28f)).Scaled(Vector3.One * size);
                        d.Kit.Add("Coral" + d.Random.Next(3), new Transform3D(basis, p), d.Pick(coral));
                        if (n == 0 && i % 3 == 0) d.Kit.Add("SeaRock", new Transform3D(basis.Scaled(new Vector3(2.2f, 1.5f, 2.2f)), p), White);
                        Vector3 q = p + out_ * d.Rand(5.0f, 14.0f);
                        q.Y = d.Ground(q);
                        if (n == 1 && i % 2 == 0 && q.Y < roof - 10.5f && Clear(q, 1.0f, q.Y, q.Y + 11.0f, 3.5f)) d.Kit.Add("Kelp", new Transform3D(new Basis(Vector3.Up, d.Rand(0, 6.28f)).Scaled(Vector3.One * d.Rand(0.7f, 1.05f)), q), White, -1.0f);
                    }
                }

                if (i % 26 != 0) continue;
                // A turtle or a ray circling to one side, clear of the glass.
                float way = (i / 26) % 2 == 0 ? 1.0f : -1.0f, ring = d.Rand(7.0f, 10.0f);
                Vector3 c = road.Points[k] + CoastKit.Flat(road.Rights[k]) * way * (road.HalfWidth(k) + ring + 8.0f) + Vector3.Up * 5.0f;
                if (c.Y < roof - 1.5f && Clear(c, ring + 1.5f, c.Y - 2.0f, c.Y + 2.0f, 2.0f)) d.Kit.Add("Animal" + (i / 26) % 2, new Transform3D(Basis.Identity, c), White, ring);
            }

            // The whale's tail outside the aquarium.
            CoastPlace hall = Find(road, CoastKind.Aquarium);
            if (hall == null) return;
            Vector3 door = road.Points[hall.From], right = CoastKit.Flat(road.Rights[hall.From]), back = -CoastKit.Flat(road.Tangents[hall.From]);
            for (float x = 13.0f; x < 40.0f; x += 1.5f)
            {
                Vector3 p = door + right * (road.HalfWidth(hall.From) + x) + back * 9.0f;
                p.Y = d.Ground(p);
                if (d.FromRoad(p) < 11.0f || d.Reach.Near(p, 2.5f) || !town.Free(new Vector2(p.X, p.Z), 3.0f) || p.Y < town.Land.Sea + 0.5f) continue;
                var tail = new MeshInstance3D { Name = "WhaleTail", Mesh = CoastProps.WhaleTail(), MaterialOverride = FixedPieces(d), Transform = Facing(p + Vector3.Down * 0.4f, back) };
                d.Set.AddChild(tail);
                d.Set.Show(tail, 0.15f);
                break;
            }
        }
    }
}
