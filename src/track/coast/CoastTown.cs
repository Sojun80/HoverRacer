using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Everything that stands, grows or floats round a Coast track: the old
    /// town, the Grand Hotel, the beach hotels, the lighthouse, the bridge
    /// masts, palms, boats and the reef. None of it has collision; the road's
    /// own walls keep the craft clear, and every piece is checked against both
    /// routes before it is placed.
    /// </summary>
    public static partial class CoastScenery
    {
        /// <summary>A footprint as CarReach sees it.</summary>
        public interface IFootprint
        {
            Vector2 Middle { get; }
            float Reach { get; }
            float DistanceTo(Vector2 p);
        }

        /// <summary>A building's footprint, turned to any angle.</summary>
        private struct Plot : IFootprint
        {
            public Vector2 Middle => Centre;
            public float Reach => HalfLength + HalfDepth;
            public Vector2 Centre, Along; // Along is a unit vector
            public float HalfLength, HalfDepth;

            public Vector2 Across => new Vector2(-Along.Y, Along.X);

            public float DistanceTo(Vector2 p)
            {
                Vector2 d = p - Centre;
                return new Vector2(Mathf.Max(Mathf.Abs(d.Dot(Along)) - HalfLength, 0.0f), Mathf.Max(Mathf.Abs(d.Dot(Across)) - HalfDepth, 0.0f)).Length();
            }

            public bool Touches(Plot o)
            {
                Vector2 d = o.Centre - Centre;
                foreach (Vector2 axis in new[] { Along, Across, o.Along, o.Across })
                {
                    float mine = HalfLength * Mathf.Abs(axis.Dot(Along)) + HalfDepth * Mathf.Abs(axis.Dot(Across));
                    float theirs = o.HalfLength * Mathf.Abs(axis.Dot(o.Along)) + o.HalfDepth * Mathf.Abs(axis.Dot(o.Across));
                    if (Mathf.Abs(d.Dot(axis)) >= mine + theirs) return false;
                }

                return true;
            }
        }

        private enum BuildingKind { House, BeachHotel, GrandHotel }

        /// <summary>What the detail on a building needs to know about it.</summary>
        private struct Building
        {
            public BuildingKind Kind;
            public Plot Plot;
            public float Low, High, Roof; // Roof: height of a hipped roof or an upper block; 0 = flat
            public Color Wall;
        }

        private static readonly Color[] HouseColors =
        {
            new Color(0.96f, 0.80f, 0.55f), new Color(0.95f, 0.68f, 0.50f), new Color(0.97f, 0.88f, 0.72f), new Color(0.91f, 0.60f, 0.52f),
            new Color(0.98f, 0.93f, 0.84f), new Color(0.94f, 0.75f, 0.66f), new Color(0.88f, 0.82f, 0.66f), new Color(0.97f, 0.85f, 0.60f),
        };

        private static readonly Color[] HotelColors =
        {
            new Color(0.99f, 0.78f, 0.78f), new Color(0.68f, 0.92f, 0.86f), new Color(0.99f, 0.93f, 0.72f), new Color(0.72f, 0.85f, 0.97f),
            new Color(0.98f, 0.97f, 0.94f), new Color(0.99f, 0.82f, 0.66f), new Color(0.86f, 0.80f, 0.95f),
        };

        private class Town
        {
            public Node3D Coast;
            public TrackPath Path;
            public TrackPath[] Roads;
            public CoastTerrain Land;
            public readonly CoastKit Kit = new CoastKit();
            public readonly List<Plot> Plots = new List<Plot>();
            public readonly List<Vector2> Squares = new List<Vector2>(); // kept clear of houses, round the boulders
            public readonly Random Random = new Random(23);
            public SurfaceTool Paint = CoastKit.Begin();
            public readonly List<Building> Buildings = new List<Building>(); // for the detail that goes on them
            public (Vector3 foot, float lamp, float room) Light;

            public float Rand(float a, float b) { return a + (b - a) * (float)Random.NextDouble(); }
            public Color Pick(Color[] from) { return from[Random.Next(from.Length)]; }

            /// <summary>True if the plot keeps clear of both routes between two heights.</summary>
            public bool ClearOfRoads(Plot plot, float low, float high, float room)
            {
                foreach (TrackPath road in Roads)
                {
                    for (int i = 0; i < road.Count; i++)
                    {
                        Vector3 p = road.Points[i];
                        if (p.Y - 4.0f > high || p.Y + 12.0f < low) continue;
                        if (plot.DistanceTo(new Vector2(p.X, p.Z)) < road.HalfWidth(i) + room) return false;
                    }
                }

                return true;
            }

            public bool Free(Plot plot)
            {
                foreach (Vector2 square in Squares)
                {
                    if (plot.DistanceTo(square) < SquareRoom) return false;
                }

                foreach (Plot other in Plots)
                {
                    if (plot.Touches(other)) return false;
                }

                return true;
            }

            public bool Free(Vector2 p, float room)
            {
                foreach (Vector2 square in Squares)
                {
                    if (square.DistanceTo(p) < SquareRoom) return false;
                }

                foreach (Plot other in Plots)
                {
                    if (other.DistanceTo(p) < room) return false;
                }

                return true;
            }
        }

        private static List<Plot> BuildTown(Node3D coast, TrackPath path, TrackPath[] roads, CoastTerrain land, out Town town)
        {
            town = new Town { Coast = coast, Path = path, Roads = roads, Land = land };
            CoastKit kit = town.Kit;
            StandardMaterial3D paint = CoastKit.Paint(), solid = CoastKit.Paint(0.85f, false);
            kit.Define("Front", new BoxMesh { Size = Vector3.One }, FrontMaterial(), true);
            kit.Define("Block", new BoxMesh { Size = Vector3.One }, solid, true);
            kit.Define("Roof", RoofMesh(), paint, true);
            kit.Define("Cone", new CylinderMesh { TopRadius = 0.0f, BottomRadius = 0.5f, Height = 1.0f, RadialSegments = 10, Rings = 1 }, solid, true);
            kit.Define("Drum", new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 1.0f, RadialSegments = 14, Rings = 1 }, solid, true);
            kit.Define("Dome", new SphereMesh { Radius = 0.5f, Height = 0.5f, IsHemisphere = true, RadialSegments = 14, Rings = 6 }, solid, true);
            kit.Define("Bush", new SphereMesh { Radius = 0.5f, Height = 1.0f, RadialSegments = 7, Rings = 3 }, solid, false, 420.0f);
            kit.Define("Boulder", new SphereMesh { Radius = 0.5f, Height = 1.0f, RadialSegments = 7, Rings = 3 }, solid, true); // at PLAIN; CoastRoadside has the broken ones
            kit.Define("Palm", PalmMesh(), SwayMaterial(), true, 900.0f);
            kit.Define("Parasol", ParasolMesh(), paint, true, 500.0f);
            kit.Define("Yacht", YachtMesh(), paint, false);
            kit.Define("Sailboat", SailboatMesh(), paint, false);
            kit.Define("Weed", WeedMesh(), SeaLifeMaterial(), false, 200.0f);
            kit.Define("Fish", FishMesh(), SeaLifeMaterial(), false, 160.0f);

            AddGrandHotel(town);
            AddAquarium(town);
            AddLighthouse(town);
            AddBoulders(town);
            AddLandmarks(town);
            AddBeach(town);
            AddWaterfront(town);
            AddVillage(town);
            AddBridgeMasts(town);
            AddGreenery(town);
            AddBoats(town);
            AddReef(town);
            AddFarIslands(town);
            CoastKit.Show(coast, "TownDetails", town.Paint, paint);
            kit.Commit(coast);
            return town.Plots;
        }

        // ---- Buildings ---------------------------------------------------

        private static Transform3D OnPlot(Plot p, float low, float high, float lengthScale = 1.0f, float depthScale = 1.0f)
        {
            var x = new Vector3(p.Along.X, 0, p.Along.Y) * p.HalfLength * 2.0f * lengthScale;
            var z = new Vector3(-p.Along.Y, 0, p.Along.X) * p.HalfDepth * 2.0f * depthScale;
            return new Transform3D(new Basis(x, Vector3.Up * (high - low), z), new Vector3(p.Centre.X, (low + high) * 0.5f, p.Centre.Y));
        }

        /// <summary>An old town house: painted walls and a tiled roof, or a flat one with a terrace wall.</summary>
        private static void AddHouse(Town town, Plot plot, float low, float high)
        {
            town.Plots.Add(plot);
            Color wall = town.Pick(HouseColors);
            town.Kit.Add("Front", OnPlot(plot, low, high), new Color(wall, 0.1f));
            if (town.Rand(0, 1) < 0.78f)
            {
                Color tile = new Color(0.80f, 0.42f, 0.27f).Lerp(new Color(0.70f, 0.34f, 0.24f), town.Rand(0, 1));
                Transform3D roof = OnPlot(plot, high, high + town.Rand(2.0f, 3.2f), 1.07f, 1.07f);
                roof.Origin.Y = high;
                town.Kit.Add("Roof", roof, tile);
                town.Buildings.Add(new Building { Kind = BuildingKind.House, Plot = plot, Low = low, High = high, Roof = roof.Basis.Y.Length(), Wall = wall });
            }
            else
            {
                town.Kit.Add("Block", OnPlot(plot, high, high + 0.9f, 1.03f, 1.03f), White);
                town.Buildings.Add(new Building { Kind = BuildingKind.House, Plot = plot, Low = low, High = high, Wall = wall });
            }
        }

        private static void AddVillage(Town town)
        {
            TrackPath path = town.Path;
            CoastPlace village = Find(path, CoastKind.Village);
            // Rows right up against the pavement on both sides...
            for (int side = -1; side <= 1; side += 2)
            {
                float s = village.From * TrackPath.Step;
                while (s < village.To * TrackPath.Step)
                {
                    float length = town.Rand(9.0f, 15.0f);
                    int mid = Mathf.RoundToInt((s + length * 0.5f) / TrackPath.Step);
                    s += length + (town.Rand(0, 1) < 0.2f ? 5.0f : 0.4f);
                    Vector3 along = CoastKit.Flat(path.Tangents[mid]), out_ = CoastKit.Flat(path.Rights[mid]) * side;
                    float depth = town.Rand(9.0f, 12.0f), ground = path.Points[mid].Y;
                    for (float gap = 4.4f; gap < 12.0f; gap += 0.8f)
                    {
                        Vector3 c = path.Points[mid] + out_ * (path.HalfWidth(mid) + gap + depth * 0.5f);
                        var plot = new Plot { Centre = new Vector2(c.X, c.Z), Along = new Vector2(along.X, along.Z), HalfLength = length * 0.5f, HalfDepth = depth * 0.5f };
                        float low = Mathf.Min(ground, town.Land.Range(plot.Centre, 6.0f).low) - 4.0f, high = ground + town.Rand(8.0f, 18.0f);
                        bool clear = town.ClearOfRoads(plot, low, high + 3.0f, 3.6f);
                        for (; !clear && high > ground + 4.0f; high -= 2.5f)
                        {
                            clear = town.ClearOfRoads(plot, low, high + 3.0f, 3.6f); // stay under the road above
                        }

                        if (clear && town.Free(plot))
                        {
                            AddHouse(town, plot, low, high);
                            break;
                        }
                    }
                }
            }

            // ...then the rest of the hillside, facing downhill like terraces.
            Vector2 min = town.Land.Min, max = town.Land.Max;
            const float grid = 15.0f;
            for (float x = min.X; x < max.X; x += grid)
            {
                for (float z = min.Y; z < max.Y; z += grid)
                {
                    var at = new Vector2(x + town.Rand(-2.5f, 2.5f), z + town.Rand(-2.5f, 2.5f));
                    if (town.Land.Inland(at.X, at.Y) < 26.0f) continue;
                    float near = float.MaxValue;
                    for (int i = village.From - 60; i < village.To + 60; i += 6)
                    {
                        Vector3 p = path.Point(i);
                        near = Mathf.Min(near, at.DistanceTo(new Vector2(p.X, p.Z)));
                    }

                    if (near > town.Rand(120.0f, 230.0f) || town.Land.Height(x, z) < town.Land.Sea + 4.0f) continue;
                    var slope = new Vector2(town.Land.Height(x + 6, z) - town.Land.Height(x - 6, z), town.Land.Height(x, z + 6) - town.Land.Height(x, z - 6));
                    Vector2 along = slope.Length() > 0.5f ? new Vector2(-slope.Y, slope.X).Normalized() : Vector2.Right;
                    var plot = new Plot { Centre = at, Along = along, HalfLength = town.Rand(4.5f, 7.0f), HalfDepth = town.Rand(4.2f, 5.5f) };
                    var (low, high) = town.Land.Range(at, 6.0f);
                    float top = high + town.Rand(5.0f, 12.0f);
                    if (town.Free(plot) && town.ClearOfRoads(plot, low - 3.0f, top + 3.0f, 8.0f))
                    {
                        AddHouse(town, plot, low - 3.0f, top);
                    }
                }
            }
        }

        /// <summary>Tall painted houses along the harbour front, set back behind a promenade.</summary>
        private static void AddWaterfront(Town town)
        {
            TrackPath path = town.Path;
            CoastPlace quay = Find(path, CoastKind.Quay);
            float s = (quay.From + 6) * TrackPath.Step;
            while (s < (quay.To + 6) * TrackPath.Step)
            {
                float length = town.Rand(12.0f, 19.0f);
                int mid = path.Wrap(Mathf.RoundToInt((s + length * 0.5f) / TrackPath.Step));
                s += length + (town.Rand(0, 1) < 0.25f ? 7.0f : 0.3f);
                Vector3 along = CoastKit.Flat(path.Tangents[mid]), out_ = CoastKit.Flat(path.Rights[mid]);
                float depth = town.Rand(12.0f, 15.0f), ground = path.Points[mid].Y;
                Vector3 c = path.Points[mid] + out_ * (path.HalfWidth(mid) + 15.0f + depth * 0.5f);
                var plot = new Plot { Centre = new Vector2(c.X, c.Z), Along = new Vector2(along.X, along.Z), HalfLength = length * 0.5f, HalfDepth = depth * 0.5f };
                float low = town.Land.Range(plot.Centre, 9.0f).low - 3.0f, high = ground + town.Rand(14.0f, 25.0f);
                if (!town.Free(plot) || !town.ClearOfRoads(plot, low, high, 6.0f)) continue;
                AddHouse(town, plot, low, high);

                // A striped awning over the shop front.
                Vector3 front = new Vector3(plot.Centre.X, ground + 3.4f, plot.Centre.Y) - out_ * depth * 0.5f;
                Color cloth = town.Pick(new[] { new Color(0.85f, 0.20f, 0.18f), new Color(0.10f, 0.42f, 0.62f), new Color(0.08f, 0.50f, 0.36f), new Color(0.95f, 0.62f, 0.12f) });
                int stripes = Mathf.RoundToInt(length * 0.85f / 1.3f);
                for (int k = 0; k < stripes; k++)
                {
                    Vector3 a = front + along * ((k / (float)stripes - 0.5f) * length * 0.85f), b = a + along * (length * 0.85f / stripes);
                    Vector3 drop = -out_ * 3.2f + Vector3.Down * 1.1f;
                    CoastKit.Quad(town.Paint, a, a + drop, b + drop, b, k % 2 == 0 ? cloth : White);
                }
            }
        }

        private static void AddGrandHotel(Town town)
        {
            TrackPath path = town.Path;
            CoastPlace place = Find(path, CoastKind.GrandHotel);
            int mid = (place.From + place.To) / 2;
            Vector3 along = CoastKit.Flat(path.Point(place.To) - path.Point(place.From)), across = CoastKit.Flat(path.Rights[mid]);
            Vector3 centre = (path.Point(place.From) + path.Point(place.To)) * 0.5f;
            float half = path.HalfWidth(mid) + 3.4f, floor = centre.Y, length = (place.To - place.From) * TrackPath.Step;
            const float ceiling = 12.0f, wing = 30.0f;
            var cream = new Color(0.98f, 0.94f, 0.84f, 0.5f);
            var copper = new Color(0.36f, 0.66f, 0.58f);

            Transform3D Piece(float x, float z, float y0, float y1, float wide, float deep) =>
                new Transform3D(new Basis(across * wide, Vector3.Up * (y1 - y0), along * -deep), centre + across * x + along * z + Vector3.Up * ((y0 + y1) * 0.5f));

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (half + wing * 0.5f);
                Vector3 c = centre + across * x;
                town.Plots.Add(new Plot { Centre = new Vector2(c.X, c.Z), Along = new Vector2(along.X, along.Z), HalfLength = length * 0.5f + 3.0f, HalfDepth = wing * 0.5f + 3.0f });
                town.Kit.Add("Front", Piece(x, 0, -14.0f, 24.0f, wing, length), cream);
                town.Buildings.Add(new Building { Kind = BuildingKind.GrandHotel, Low = floor - 14.0f, High = floor + 24.0f, Wall = cream, Plot = new Plot { Centre = new Vector2(c.X, c.Z), Along = new Vector2(across.X, across.Z), HalfLength = wing * 0.5f, HalfDepth = length * 0.5f } });
                town.Kit.Add("Block", Piece(x, 0, 24.0f, 25.2f, wing + 1.6f, length + 1.6f), White);
                // A domed corner tower at each end, so both ways in look like a front door.
                foreach (int end in new[] { -1, 1 })
                {
                    float tx = side * (half + 6.0f), tz = end * (length * 0.5f - 1.0f);
                    town.Kit.Add("Front", Piece(tx, tz, -14.0f, 33.0f, 11.0f, 11.0f), cream);
                    town.Kit.Add("Block", Piece(tx, tz, 33.0f, 34.0f, 12.2f, 12.2f), White);
                    Vector3 corner = centre + across * tx + along * tz;
                    town.Buildings.Add(new Building { Kind = BuildingKind.GrandHotel, Low = floor - 14.0f, High = floor + 33.0f, Wall = cream, Plot = new Plot { Centre = new Vector2(corner.X, corner.Z), Along = new Vector2(across.X, across.Z), HalfLength = 5.5f, HalfDepth = 5.5f } });
                    town.Kit.Add("Dome", new Transform3D(Basis.Identity.Scaled(new Vector3(10.5f, 15.0f, 10.5f)), centre + across * tx + along * tz + Vector3.Up * 34.0f), copper);
                    town.Kit.Add("Cone", CoastKit.Box(centre + across * tx + along * tz + Vector3.Up * 44.0f, new Vector3(1.0f, 6.0f, 1.0f)), new Color(0.95f, 0.80f, 0.35f));
                }
            }

            // The floors over the road, a vaulted ceiling of lamps, and the name on the front.
            town.Kit.Add("Front", Piece(0, 0, ceiling, 27.0f, half * 2.0f, length - 5.0f), cream);
            town.Kit.Add("Block", Piece(0, 0, 27.0f, 28.4f, half * 2.0f + 1.6f, length - 3.0f), White);
            for (float z = -length * 0.5f + 5.0f; z < length * 0.5f - 3.0f; z += 8.0f)
            {
                town.Kit.Add("Block", Piece(0, z, ceiling - 0.9f, ceiling, half * 2.0f, 1.2f), White);
                for (int side = -1; side <= 1; side += 2)
                {
                    town.Kit.Add("Block", Piece(side * (half - 0.4f), z, -0.4f, ceiling, 0.9f, 1.2f), White);
                }
            }

            SurfaceTool lamps = CoastKit.Begin();
            for (float z = -length * 0.5f + 9.0f; z < length * 0.5f - 6.0f; z += 8.0f)
            {
                AddBox(lamps, Piece(0, z, ceiling - 0.35f, ceiling - 0.1f, half * 1.1f, 1.6f), new Color(1.0f, 0.93f, 0.74f));
            }

            CoastKit.Show(town.Coast, "HotelLamps", lamps, CoastKit.Glow(1.1f));
            AddText(town.Coast, place.Name, centre - along * (length * 0.5f - 2.0f) + Vector3.Up * (ceiling + 3.0f), -along, 2.6f, new Color(0.62f, 0.42f, 0.10f));
            for (int k = -3; k <= 3; k++)
            {
                AddFlag(town, centre + across * k * half * 0.3f - along * (length * 0.5f - 3.0f) + Vector3.Up * 28.4f, 6.0f, k % 2 == 0 ? new Color(0.90f, 0.25f, 0.25f) : White, across);
            }
        }

        private static void AddFlag(Town town, Vector3 foot, float height, Color color, Vector3 way)
        {
            town.Kit.Add("Block", CoastKit.Box(foot + Vector3.Up * height * 0.5f, new Vector3(0.18f, height, 0.18f)), White);
            Vector3 top = foot + Vector3.Up * height;
            CoastKit.Quad(town.Paint, top, top + way * 2.6f + Vector3.Down * 0.3f, top + way * 2.6f + Vector3.Down * 1.6f, top + Vector3.Down * 1.6f, color);
        }

        /// <summary>The building the alternate route goes down through: a wave-roofed hall with the tunnel mouth in its back wall.</summary>
        private static void AddAquarium(Town town)
        {
            TrackPath road = town.Path.Branch;
            CoastPlace place = road != null ? Find(road, CoastKind.Aquarium) : null;
            if (place == null) return;
            int mid = (place.From + place.To) / 2;
            Vector3 along = CoastKit.Flat(road.Point(place.To) - road.Point(place.From)), across = CoastKit.Flat(road.Rights[mid]);
            Vector3 centre = (road.Point(place.From) + road.Point(place.To)) * 0.5f;
            float top = road.Points[place.From].Y + 13.0f, length = (place.To - place.From) * TrackPath.Step;
            float inner = road.HalfWidth(mid) + 2.2f, floor = town.Path.WaterLevel - 16.0f;
            var teal = new Color(0.20f, 0.68f, 0.72f);
            for (int side = -1; side <= 1; side += 2)
            {
                // Each wing as wide as the main road beside it allows.
                float wing = 26.0f;
                Plot plot;
                do
                {
                    wing -= 1.0f;
                    Vector3 c = centre + across * side * (inner + wing * 0.5f);
                    plot = new Plot { Centre = new Vector2(c.X, c.Z), Along = new Vector2(along.X, along.Z), HalfLength = length * 0.5f, HalfDepth = wing * 0.5f };
                }
                while (wing > 2.0f && !ClearOfMain(town, plot));

                town.Plots.Add(plot);
                town.Kit.Add("Block", OnPlot(plot, floor, top), new Color(0.93f, 0.96f, 0.96f));
                // Portholes along the outside are paint enough at this distance; the front gets bands of blue.
                for (int k = 0; k < 3; k++)
                {
                    town.Kit.Add("Block", OnPlot(plot, top - 3.0f - k * 3.4f, top - 1.8f - k * 3.4f, 1.01f, 1.02f), teal.Lerp(new Color(0.08f, 0.33f, 0.55f), k / 2.0f));
                }
            }

            // Roof in overlapping waves, high enough for the car and camera going in.
            for (int k = 0; k < 7; k++)
            {
                float z = (k / 6.0f - 0.5f) * (length - 6.0f);
                Vector3 at = centre + along * z;
                at.Y = top + 1.0f + Mathf.Sin(k * 1.35f) * 1.3f;
                town.Kit.Add("Block", new Transform3D(new Basis(across * (inner * 2.0f + 5.0f), Vector3.Up * 2.2f, along * -(length / 6.0f + 1.0f)), at), k % 2 == 0 ? White : teal);
            }

            // The back wall: lined like the tunnel, with the road's own opening left in it.
            Vector3[] arch = Profile(road, place.To);
            for (int k = 0; k < arch.Length - 1; k++)
            {
                Vector3 a = arch[k], b = arch[k + 1];
                CoastKit.Quad(town.Paint, a, b, new Vector3(b.X, top + 3.0f, b.Z), new Vector3(a.X, top + 3.0f, a.Z), new Color(0.12f, 0.42f, 0.56f));
            }

            // The hall is wider than the road and the road bends in it: shut the strip behind each barrier
            // at the way in, and the corners between the hall and the tunnel at the back.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 kerb = CoastKit.Beside(road, place.From, side * road.HalfWidth(place.From), 0.0f), mouth = CoastKit.Beside(road, place.To, side * road.HalfWidth(place.To), 0.0f);
                Vector3 door = road.Points[place.From] + across * side * (inner + 0.6f), corner = road.Points[place.To] + across * side * (inner + 0.6f);
                foreach (var (a, b) in new[] { (kerb, door), (mouth, corner) })
                {
                    Vector3 a0 = new Vector3(a.X, floor, a.Z), b0 = new Vector3(b.X, floor, b.Z), a1 = new Vector3(a.X, top + 3.0f, a.Z), b1 = new Vector3(b.X, top + 3.0f, b.Z);
                    CoastKit.Quad(town.Paint, a0, b0, b1, a1, new Color(0.12f, 0.42f, 0.56f));
                    Shut(a0, b0, b1, a1);
                }

                // A slanted wing outside the door, so a car a little wide is led in and doesn't hit the wall flat.
                Vector3 tip = CoastKit.Beside(road, place.From - 5, side * (road.HalfWidth(place.From - 5) + 3.2f), 0.0f);
                Vector3 low = Vector3.Down * 3.0f, high = Vector3.Up * 2.4f, tall = Vector3.Up * 9.0f;
                CoastKit.Quad(town.Paint, kerb + low, tip + low, tip + high, kerb + high, AlternateColor);
                Shut(kerb + low, tip + low, tip + tall, kerb + tall);
            }

            Vector3 front = road.Points[place.From] - along * 1.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                town.Kit.Add("Block", CoastKit.Standing(front + across * side * (inner + 0.6f) + Vector3.Down * 1.0f, along, 1.6f, 15.5f, 1.6f), AlternateColor);
            }

            town.Kit.Add("Block", CoastKit.Standing(front + Vector3.Up * 10.6f, along, inner * 2.0f + 2.8f, 3.6f, 1.2f), AlternateColor);
            AddText(town.Coast, place.Name, front - along * 0.7f + Vector3.Up * 12.4f, -along, 2.3f, Colors.White);
        }

        private static bool ClearOfMain(Town town, Plot plot)
        {
            for (int i = 0; i < town.Path.Count; i++)
            {
                Vector3 p = town.Path.Points[i];
                if (plot.DistanceTo(new Vector2(p.X, p.Z)) < town.Path.HalfWidth(i) + 2.2f) return false;
            }

            return true;
        }

        private static void AddLighthouse(Town town)
        {
            TrackPath path = town.Path;
            CoastPlace place = Find(path, CoastKind.Lighthouse);
            // The middle of the corner's circle.
            int mid = (place.From + place.To) / 2;
            Vector3 a = path.Points[place.From + 4], b = path.Points[place.To - 4], ra = CoastKit.Flat(path.Rights[place.From + 4]), rb = CoastKit.Flat(path.Rights[place.To - 4]);
            float cross = ra.X * rb.Z - ra.Z * rb.X, radius = ((b.X - a.X) * rb.Z - (b.Z - a.Z) * rb.X) / cross;
            Vector3 centre = a + ra * radius;
            float ground = path.Points[mid].Y - 1.0f;
            float room = radius - path.HalfWidth(mid) - 7.0f;
            town.Plots.Add(new Plot { Centre = new Vector2(centre.X, centre.Z), Along = Vector2.Right, HalfLength = room * 0.75f, HalfDepth = room * 0.75f });
            _lighthouse = new Vector3(centre.X, ground, centre.Z); // made solid in CoastOffRoad

            town.Light = (new Vector3(centre.X, ground, centre.Z), 3.4f + 6 * 5.6f, room);
            Vector3 At(float up) => new Vector3(centre.X, ground + up, centre.Z);
            for (int k = 0; k < 14; k++)
            {
                // Rocks round its foot.
                float angle = Mathf.Tau * k / 14.0f, size = town.Rand(4.0f, 8.0f);
                var rock = new Transform3D(new Basis(Vector3.Up, angle).Scaled(new Vector3(size, size * 0.6f, size)), At(0) + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * room * town.Rand(0.45f, 0.75f));
                if (k % 3 == 1) continue; // gaps wide enough to drive through
                town.Kit.Add("Boulder", rock, new Color(0.78f, 0.70f, 0.58f));
                _rocks.Add(rock);
            }

            // A scatter of boulders out towards the apex, with gaps between them: a
            // brave line across the corner can thread them.
            Vector3 apex = path.Points[mid];
            float toApex = Mathf.Atan2(apex.Z - centre.Z, apex.X - centre.X);
            float[] spread = { -0.62f, -0.31f, 0.0f, 0.31f, 0.62f }, reach = { 0.92f, 1.02f, 0.9f, 1.0f, 0.94f }, sizes = { 4.2f, 3.6f, 4.8f, 3.8f, 4.4f };
            for (int k = 0; k < spread.Length; k++)
            {
                float angle = toApex + spread[k], size = sizes[k];
                var rock = new Transform3D(new Basis(Vector3.Up, angle * 3.0f).Scaled(new Vector3(size, size * 0.6f, size)), At(0) + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * room * reach[k]);
                town.Kit.Add("Boulder", rock, new Color(0.78f, 0.70f, 0.58f));
                _rocks.Add(rock);
            }

            town.Kit.Add("Drum", CoastKit.Box(At(1.0f), new Vector3(15.0f, 5.0f, 15.0f)), Stone);
            const int bands = 6;
            for (int k = 0; k < bands; k++)
            {
                float wide = Mathf.Lerp(9.0f, 5.6f, k / (float)(bands - 1));
                town.Kit.Add("Drum", CoastKit.Box(At(6.2f + k * 5.6f), new Vector3(wide, 5.6f, wide)), k % 2 == 0 ? White : new Color(0.88f, 0.16f, 0.14f));
            }

            float lamp = 3.4f + bands * 5.6f;
            town.Kit.Add("Drum", CoastKit.Box(At(lamp + 0.4f), new Vector3(8.6f, 0.7f, 8.6f)), White);
            town.Kit.Add("Drum", CoastKit.Box(At(lamp + 2.6f), new Vector3(4.2f, 3.8f, 4.2f)), new Color(1.0f, 0.90f, 0.55f));
            town.Kit.Add("Cone", CoastKit.Box(At(lamp + 6.0f), new Vector3(6.4f, 3.2f, 6.4f)), new Color(0.88f, 0.16f, 0.14f));
        }

        private static void AddBeach(Town town)
        {
            TrackPath path = town.Path;
            CoastPlace beach = Find(path, CoastKind.Beach);
            string[] names = { "CORALINE", "THE MARLOW", "SEAFOAM", "TWIN GULLS", "SOLANA", "PALM & PINE", "THE DRIFTER", "BLUE PELICAN" };
            int sign = 0;
            float s = (beach.From + 4) * TrackPath.Step;
            while (s < (beach.To - 14) * TrackPath.Step)
            {
                float length = town.Rand(26.0f, 40.0f);
                int mid = Mathf.RoundToInt((s + length * 0.5f) / TrackPath.Step);
                s += length + town.Rand(5.0f, 11.0f);
                Vector3 along = CoastKit.Flat(path.Tangents[mid]), out_ = CoastKit.Flat(path.Rights[mid]);
                float depth = town.Rand(20.0f, 26.0f), ground = path.Points[mid].Y;
                Vector3 c = path.Points[mid] + out_ * (path.HalfWidth(mid) + 13.0f + depth * 0.5f);
                var plot = new Plot { Centre = new Vector2(c.X, c.Z), Along = new Vector2(along.X, along.Z), HalfLength = length * 0.5f, HalfDepth = depth * 0.5f };
                float high = ground + town.Rand(5, 11) * 3.6f + 1.6f, low = ground - 6.0f;
                if (!town.Free(plot) || !town.ClearOfRoads(plot, low, high, 7.0f)) continue;
                town.Plots.Add(plot);
                Color wall = HotelColors[sign % HotelColors.Length];
                town.Kit.Add("Front", OnPlot(plot, low, high), new Color(wall, 0.3f));
                town.Kit.Add("Block", OnPlot(plot, high, high + 0.8f, 1.03f, 1.04f), White);
                float upper = high + town.Rand(2, 4) * 3.6f;
                town.Kit.Add("Front", OnPlot(plot, high, upper, 0.55f, 0.7f), new Color(wall, 0.3f));
                town.Kit.Add("Block", OnPlot(plot, upper, upper + 0.7f, 0.58f, 0.74f), White);
                town.Buildings.Add(new Building { Kind = BuildingKind.BeachHotel, Plot = plot, Low = low, High = high, Roof = upper - high, Wall = wall });

                // An upright sign on the near corner, its name reading toward the traffic.
                Vector3 corner = new Vector3(plot.Centre.X, 0, plot.Centre.Y) - out_ * (depth * 0.5f + 1.8f) - along * (length * 0.5f - 1.2f);
                string name = names[sign % names.Length];
                float tall = name.Length * 2.1f + 2.0f, foot = ground + 6.0f;
                Color board = new[] { new Color(0.90f, 0.22f, 0.38f), new Color(0.02f, 0.50f, 0.58f), new Color(0.95f, 0.50f, 0.12f), new Color(0.30f, 0.30f, 0.62f) }[sign % 4];
                town.Kit.Add("Block", CoastKit.Standing(new Vector3(corner.X, foot, corner.Z), along, 3.4f, tall, 0.8f), board);
                town.Coast.AddChild(new Label3D
                {
                    Name = "HotelSign", Text = string.Join("\n", name.ToCharArray()), FontSize = 128, PixelSize = 0.0165f, LineSpacing = -52.0f, OutlineSize = 0, Shaded = false, Modulate = Colors.White, DoubleSided = false,
                    Transform = new Transform3D(new Basis(Vector3.Up.Cross(-along), Vector3.Up, -along), new Vector3(corner.X, foot + tall * 0.5f, corner.Z) - along * 0.45f),
                });
                sign++;
            }

            // Parasols and towels on the sand past the run-off strip, a lifeguard hut now and then.
            Color[] cloth = { new Color(0.95f, 0.30f, 0.30f), new Color(0.10f, 0.60f, 0.72f), new Color(0.99f, 0.76f, 0.20f), new Color(0.98f, 0.55f, 0.62f), new Color(0.20f, 0.66f, 0.45f) };
            for (int i = beach.From; i < beach.To + 14; i += 2)
            {
                Vector3 along = CoastKit.Flat(path.Tangents[i]), out_ = -CoastKit.Flat(path.Rights[i]);
                for (int row = 0; row < 3; row++)
                {
                    Vector3 p = path.Points[i] + out_ * (path.HalfWidth(i) + 28.0f + row * 4.6f + town.Rand(-1, 1)) + along * town.Rand(-1.4f, 1.4f);
                    float h = town.Land.Height(p.X, p.Z);
                    if (h < town.Land.Sea + 0.7f || town.Rand(0, 1) < 0.35f || !town.ClearOfRoads(new Plot { Centre = new Vector2(p.X, p.Z), Along = Vector2.Right, HalfLength = 2, HalfDepth = 2 }, h, h + 4, 2.0f)) continue;
                    Color color = town.Pick(cloth);
                    town.Kit.Add("Parasol", new Transform3D(new Basis(Vector3.Up, town.Rand(0, 6)).Rotated(along, town.Rand(-0.2f, 0.2f)), new Vector3(p.X, h, p.Z)), color);
                    Vector3 towel = p + along * 1.9f;
                    town.Kit.Add("Block", CoastKit.Standing(new Vector3(towel.X, town.Land.Height(towel.X, towel.Z) + 0.05f, towel.Z), out_, 0.9f, 0.14f, 2.0f), town.Pick(cloth));
                }
            }

            for (int i = beach.From + 30; i < beach.To; i += 52)
            {
                Vector3 out_ = -CoastKit.Flat(path.Rights[i]), p = path.Points[i] + out_ * (path.HalfWidth(i) + 31.0f);
                float h = Mathf.Max(town.Land.Height(p.X, p.Z), town.Land.Sea);
                foreach (var leg in new[] { (-1.6f, -1.6f), (1.6f, -1.6f), (-1.6f, 1.6f), (1.6f, 1.6f) })
                {
                    town.Kit.Add("Block", CoastKit.Box(new Vector3(p.X + leg.Item1, h + 1.0f, p.Z + leg.Item2), new Vector3(0.3f, 3.0f, 0.3f)), White);
                }

                town.Kit.Add("Block", CoastKit.Standing(new Vector3(p.X, h + 2.4f, p.Z), out_, 4.2f, 2.8f, 4.2f), town.Pick(new[] { new Color(0.99f, 0.62f, 0.66f), new Color(0.45f, 0.85f, 0.85f) }));
                Transform3D roof = CoastKit.Standing(new Vector3(p.X, h + 5.2f, p.Z), out_, 5.4f, 1.6f, 5.4f);
                roof.Origin.Y = h + 5.2f;
                town.Kit.Add("Roof", roof, new Color(0.99f, 0.93f, 0.80f));
            }
        }

        // ---- The bridge --------------------------------------------------

        /// <summary>A pair of leaning white masts at the top of the bridge, with a fan of cables to the deck.</summary>
        private static void AddBridgeMasts(Town town)
        {
            TrackPath path = town.Path;
            CoastPlace bridge = Find(path, CoastKind.Bridge);
            var tops = new List<int>();
            for (int i = bridge.From + 20; i < bridge.To - 20; i++)
            {
                if (path.Ledges.Exists(l => i > l.Lip - 60 && i < l.Land + 60)) continue; // the drawbridge has its own towers
                bool highest = true;
                for (int k = -45; k <= 45; k++) highest &= path.Point(i + k).Y <= path.Points[i].Y;
                if (highest && (tops.Count == 0 || i - tops[tops.Count - 1] > 60)) tops.Add(i);
            }

            foreach (int top in tops)
            {
                // As near the top as its legs can stand without going through the tunnel below.
                int i = top;
                for (int n = 1; n < 40 && !LegsClear(town, i); n++) i = top + (n % 2 == 0 ? n / 2 : -(n / 2 + 1));
                Vector3 across = CoastKit.Flat(path.Rights[i]), p = path.Points[i];
                float half = path.HalfWidth(i) + 5.0f, tall = 44.0f;
                Vector3 peak = p + Vector3.Up * tall;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 foot = p + across * side * half;
                    AddBox(town.Paint, CoastKit.Standing(new Vector3(foot.X, path.WaterLevel - 14.0f, foot.Z), path.Tangents[i], 3.0f, foot.Y + 2.0f - path.WaterLevel + 14.0f, 4.4f), White);
                    AddBeam(town.Paint, foot, peak + across * side * 1.2f, 2.2f, White);
                    for (int n = 1; n <= 9; n++)
                    {
                        foreach (int way in new[] { -1, 1 })
                        {
                            Vector3 to = CoastKit.Beside(path, i + way * n * 6, side * (path.HalfWidth(i + way * n * 6) + 1.2f), -0.3f);
                            AddBeam(town.Paint, to, peak + Vector3.Down * (10 - n) * 1.7f + across * side * (1.4f + (10 - n) * 0.45f), 0.22f, White);
                        }
                    }
                }

                AddBeam(town.Paint, p + across * -half * 0.72f + Vector3.Up * 14.0f, p + across * half * 0.72f + Vector3.Up * 14.0f, 1.6f, new Color(0.96f, 0.42f, 0.36f));
            }
        }

        private static bool LegsClear(Town town, int i)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = town.Path.Points[i] + CoastKit.Flat(town.Path.Rights[i]) * side * (town.Path.HalfWidth(i) + 5.0f);
                var plot = new Plot { Centre = new Vector2(foot.X, foot.Z), Along = Vector2.Right, HalfLength = 2.4f, HalfDepth = 2.4f };
                if (!town.ClearOfRoads(plot, town.Path.WaterLevel - 24.0f, town.Path.WaterLevel - 6.0f, 3.0f)) return false;
            }

            return true;
        }

        private static void AddBeam(SurfaceTool st, Vector3 a, Vector3 b, float thick, Color color)
        {
            Vector3 z = (b - a).Normalized(), x = z.Cross(Mathf.Abs(z.Y) > 0.95f ? Vector3.Right : Vector3.Up).Normalized(), y = z.Cross(x);
            AddBox(st, new Transform3D(new Basis(x * thick, y * thick, z * a.DistanceTo(b)), (a + b) * 0.5f), color);
        }

        // ---- Plants, boats and the reef ----------------------------------

        private static void AddGreenery(Town town)
        {
            TrackPath path = town.Path;
            CoastPlace quay = Find(path, CoastKind.Quay), beach = Find(path, CoastKind.Beach), light = Find(path, CoastKind.Lighthouse);
            void Palm(Vector3 p, float size)
            {
                var at = new Vector2(p.X, p.Z);
                float h = town.Land.Height(p.X, p.Z);
                if (!town.Free(at, 1.5f) || !town.ClearOfRoads(new Plot { Centre = at, Along = Vector2.Right, HalfLength = 0.4f, HalfDepth = 0.4f }, h, h + 12.0f, 2.6f)) return;
                town.Kit.Add("Palm", new Transform3D(new Basis(Vector3.Up, town.Rand(0, 6.28f)).Scaled(Vector3.One * size), new Vector3(p.X, Mathf.Max(h, p.Y) - 0.4f, p.Z)), new Color(1, 1, 1).Lerp(new Color(0.86f, 0.95f, 0.80f), town.Rand(0, 1)));
            }

            // Lines of palms beside the fast stretches: a steady beat to judge speed by.
            for (int i = quay.From + 4; i < quay.To + 8; i += 9)
            {
                Palm(CoastKit.Beside(path, i, path.HalfWidth(path.Wrap(i)) + 4.6f, -0.35f), town.Rand(0.95f, 1.15f));
            }

            for (int i = beach.From + 4; i < beach.To + 24; i += 9)
            {
                Palm(CoastKit.Beside(path, i, path.HalfWidth(i) + 4.6f, -0.35f), town.Rand(1.0f, 1.25f));
                if (i % 2 == 0) Palm(CoastKit.Beside(path, i, -path.HalfWidth(i) - town.Rand(28.5f, 34.0f), -3.0f), town.Rand(0.8f, 1.1f));
            }

            for (int i = light.From - 30; i < light.To + 24; i += 8)
            {
                Palm(CoastKit.Beside(path, i, -path.HalfWidth(path.Wrap(i)) - town.Rand(5.0f, 14.0f), -0.6f), town.Rand(0.8f, 1.15f));
            }

            foreach (var key in town.Land.Keys)
            {
                for (int k = 0; k < 16; k++)
                {
                    float angle = town.Rand(0, Mathf.Tau), r = key.radius * Mathf.Sqrt(town.Rand(0, 0.55f));
                    var p = new Vector3(key.at.X + Mathf.Cos(angle) * r, 0, key.at.Y + Mathf.Sin(angle) * r);
                    if (town.Land.Height(p.X, p.Z) > town.Land.Sea + 1.0f) Palm(p, town.Rand(0.7f, 1.15f));
                }
            }

            // Cypresses, umbrella pines and scrub over the hills; palms and scrub low down.
            Vector2 min = town.Land.Min, max = town.Land.Max;
            for (int n = 0; n < 5200; n++)
            {
                var at = new Vector2(town.Rand(min.X, max.X), town.Rand(min.Y, max.Y));
                float inland = town.Land.Inland(at.X, at.Y), h = town.Land.Height(at.X, at.Y), up = h - town.Land.Sea;
                if (inland < 9.0f || up < 2.5f || !town.Free(at, 2.2f)) continue;
                if (!town.ClearOfRoads(new Plot { Centre = at, Along = Vector2.Right, HalfLength = 1.6f, HalfDepth = 1.6f }, h - 2.0f, h + 13.0f, 7.0f)) continue;
                float kind = town.Rand(0, 1);
                var foot = new Vector3(at.X, h, at.Y);
                var green = new Color(0.20f, 0.36f, 0.15f).Lerp(new Color(0.34f, 0.46f, 0.18f), town.Rand(0, 1));
                if (up < 9.0f && kind < 0.45f)
                {
                    Palm(foot, town.Rand(0.8f, 1.2f));
                }
                else if (up > 9.0f && kind < 0.35f)
                {
                    float tall = town.Rand(7.0f, 12.0f);
                    town.Kit.Add("Cone", CoastKit.Box(foot + Vector3.Up * (tall * 0.5f - 0.5f), new Vector3(2.3f, tall, 2.3f)), new Color(0.13f, 0.27f, 0.14f));
                }
                else if (up > 9.0f && kind < 0.6f)
                {
                    float tall = town.Rand(5.0f, 8.0f), wide = town.Rand(5.0f, 7.5f);
                    town.Kit.Add("Block", CoastKit.Box(foot + Vector3.Up * tall * 0.45f, new Vector3(0.5f, tall, 0.5f)), new Color(0.45f, 0.32f, 0.22f));
                    town.Kit.Add("Bush", CoastKit.Box(foot + Vector3.Up * tall, new Vector3(wide, 2.6f, wide)), green);
                }
                else
                {
                    float wide = town.Rand(1.6f, 3.8f);
                    town.Kit.Add("Bush", CoastKit.Box(foot + Vector3.Up * wide * 0.25f, new Vector3(wide, wide * 0.8f, wide)), green);
                }
            }
        }

        private static void AddBoats(Town town)
        {
            TrackPath path = town.Path;
            float sea = path.WaterLevel;
            CoastPlace quay = Find(path, CoastKind.Quay);
            // Yachts moored stern-first along the quay, with jetties between them.
            for (int i = quay.From + 12; i < quay.To - 4; i += 7)
            {
                Vector3 out_ = -CoastKit.Flat(path.Rights[path.Wrap(i)]), edge = path.Point(i) + out_ * (path.HalfWidth(path.Wrap(i)) + 7.5f);
                edge.Y = sea;
                if ((i - quay.From) % 28 == 12)
                {
                    town.Kit.Add("Block", CoastKit.Standing(edge + out_ * 24.0f + Vector3.Down * 1.0f, out_, 3.0f, 2.1f, 50.0f), new Color(0.78f, 0.66f, 0.50f));
                    continue;
                }

                float size = town.Rand(0.8f, 1.5f);
                Vector3 p = edge + out_ * (9.0f * size + 2.0f);
                if (town.Land.Height(p.X, p.Z) > sea - 1.5f) continue;
                Vector3 x = Vector3.Up.Cross(-out_);
                town.Kit.Add("Yacht", new Transform3D(new Basis(x * size, Vector3.Up * size, -out_ * size), p), Colors.White);
                if (town.Rand(0, 1) < 0.5f)
                {
                    Vector3 far = p + out_ * town.Rand(38.0f, 60.0f) + x * town.Rand(-4.0f, 4.0f);
                    if (town.Land.Height(far.X, far.Z) < sea - 2.0f) town.Kit.Add(town.Rand(0, 1) < 0.5f ? "Sailboat" : "Yacht", new Transform3D(new Basis(Vector3.Up, town.Rand(0, 6.28f)), far), Colors.White);
                }
            }

            // Sails scattered over open water, clear of the bridge.
            Vector2 min = town.Land.Min - new Vector2(300, 300), max = town.Land.Max + new Vector2(300, 300);
            for (int n = 0; n < 240; n++)
            {
                var at = new Vector2(town.Rand(min.X, max.X), town.Rand(min.Y, max.Y));
                if (town.Land.Height(at.X, at.Y) > sea - 9.0f || !town.ClearOfRoads(new Plot { Centre = at, Along = Vector2.Right, HalfLength = 6, HalfDepth = 6 }, sea, sea + 24.0f, 16.0f)) continue;
                town.Kit.Add(n % 5 == 0 ? "Yacht" : "Sailboat", new Transform3D(new Basis(Vector3.Up, town.Rand(0, 6.28f)).Scaled(Vector3.One * town.Rand(1.0f, 1.5f)), new Vector3(at.X, sea, at.Y)), Colors.White);
            }
        }

        private static void AddReef(Town town)
        {
            TrackPath road = town.Path.Branch;
            CoastPlace glass = road != null ? Find(road, CoastKind.GlassTunnel) : null;
            if (glass == null) return;
            Color[] coral = { new Color(0.95f, 0.45f, 0.45f), new Color(0.98f, 0.66f, 0.35f), new Color(0.75f, 0.45f, 0.85f), new Color(0.95f, 0.85f, 0.45f), new Color(0.35f, 0.75f, 0.60f), new Color(0.25f, 0.60f, 0.35f) };
            Color[] fish = { new Color(1.0f, 0.75f, 0.15f), new Color(1.0f, 0.45f, 0.20f), new Color(0.75f, 0.92f, 1.0f), new Color(0.35f, 0.60f, 1.0f) };
            float roof = town.Path.WaterLevel - 4.0f;
            for (int i = glass.From; i < glass.To; i += 1)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 out_ = CoastKit.Flat(road.Rights[i]) * side;
                    Vector3 p = road.Points[i] + out_ * (road.HalfWidth(i) + 4.0f + 34.0f * Mathf.Pow(town.Rand(0, 1), 1.6f));
                    float bed = town.Land.Height(p.X, p.Z);
                    if (bed > roof - 4.0f || !town.ClearOfRoads(new Plot { Centre = new Vector2(p.X, p.Z), Along = Vector2.Right, HalfLength = 1, HalfDepth = 1 }, bed, bed + 9, 3.2f)) continue;
                    float size = town.Rand(0.9f, 2.0f);
                    town.Kit.Add("Weed", new Transform3D(new Basis(Vector3.Up, town.Rand(0, 6.28f)).Scaled(new Vector3(size, size * town.Rand(0.7f, 1.6f), size)), new Vector3(p.X, bed - 0.2f, p.Z)), new Color(town.Pick(coral), 0.6f));
                    if (i % 6 != 0) continue;
                    Vector3 centre = road.Points[i] + out_ * town.Rand(26.0f, 38.0f) + Vector3.Up * town.Rand(3.0f, 12.0f);
                    if (centre.Y > roof || !town.ClearOfRoads(new Plot { Centre = new Vector2(centre.X, centre.Z), Along = Vector2.Right, HalfLength = 11, HalfDepth = 11 }, centre.Y - 2, centre.Y + 2, 3.0f)) continue;
                    Color school = town.Pick(fish);
                    for (int k = 0; k < 14; k++)
                    {
                        // Fish in a school share a phase, so they circle together.
                        town.Kit.Add("Fish", new Transform3D(Basis.Identity.Scaled(Vector3.One * town.Rand(0.8f, 1.3f)), centre + new Vector3(town.Rand(-1.6f, 1.6f), town.Rand(-1.2f, 1.2f), town.Rand(-1.6f, 1.6f))), school);
                    }
                }
            }
        }

        /// <summary>Hazy hills on the horizon, so the sea has a far side.</summary>
        private static void AddFarIslands(Town town)
        {
            SurfaceTool st = CoastKit.Begin();
            Vector2 middle = (town.Land.Min + town.Land.Max) * 0.5f;
            var noise = new FastNoiseLite { Seed = 4, Frequency = 0.9f, FractalOctaves = 3 };
            const int around = 220;
            Vector3 Ridge(int k, float up)
            {
                float angle = Mathf.Tau * k / around;
                float high = Mathf.Max(0.0f, noise.GetNoise2D(Mathf.Cos(angle) * 2.2f, Mathf.Sin(angle) * 2.2f) + 0.02f) * 620.0f;
                return new Vector3(middle.X + Mathf.Cos(angle) * 2900.0f, town.Path.WaterLevel - 2.0f + high * up, middle.Y + Mathf.Sin(angle) * 2900.0f);
            }

            var low = new Color(0.60f, 0.77f, 0.86f);
            var top = new Color(0.42f, 0.60f, 0.72f);
            for (int k = 0; k < around; k++)
            {
                CoastKit.Fade(st, Ridge(k, 0), Ridge(k + 1, 0), Ridge(k, 1), Ridge(k + 1, 1), low, top);
            }

            CoastKit.Show(town.Coast, "FarIslands", st, CoastKit.Outdoors(distant: true));
        }

        // ---- Shapes ------------------------------------------------------

        /// <summary>A hipped roof one unit each way, standing on y = 0 with its ridge along x.</summary>
        private static Mesh RoofMesh()
        {
            SurfaceTool st = CoastKit.Begin();
            Vector3 a = new Vector3(-0.5f, 0, -0.5f), b = new Vector3(0.5f, 0, -0.5f), c = new Vector3(0.5f, 0, 0.5f), d = new Vector3(-0.5f, 0, 0.5f);
            Vector3 r0 = new Vector3(-0.22f, 1, 0), r1 = new Vector3(0.22f, 1, 0);
            CoastKit.Quad(st, b, a, r0, r1, Colors.White);
            CoastKit.Quad(st, d, c, r1, r0, Colors.White);
            CoastKit.Triangle(st, a, d, r0, Colors.White, Colors.White, Colors.White);
            CoastKit.Triangle(st, c, b, r1, Colors.White, Colors.White, Colors.White);
            return st.Commit();
        }

        private static Mesh PalmMesh()
        {
            SurfaceTool st = CoastKit.Begin();
            var bark = new Color(0.62f, 0.50f, 0.36f, 0.0f);
            const float tall = 9.0f;
            Vector3 Trunk(float f) => new Vector3(f * f * 1.5f, f * tall, 0.0f);
            for (int n = 0; n < 4; n++)
            {
                float f0 = n / 4.0f, f1 = (n + 1) / 4.0f, r0 = Mathf.Lerp(0.36f, 0.20f, f0), r1 = Mathf.Lerp(0.36f, 0.20f, f1);
                for (int k = 0; k < 5; k++)
                {
                    float a0 = Mathf.Tau * k / 5.0f, a1 = Mathf.Tau * (k + 1) / 5.0f;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                    CoastKit.Quad(st, Trunk(f0) + d0 * r0, Trunk(f0) + d1 * r0, Trunk(f1) + d1 * r1, Trunk(f1) + d0 * r1, n % 2 == 0 ? bark : bark * new Color(0.86f, 0.86f, 0.86f));
                }
            }

            Vector3 crown = Trunk(1.0f);
            for (int k = 0; k < 11; k++)
            {
                // Each leaf is a drooping ridge: two strips folded along the rib.
                float angle = Mathf.Tau * k / 11.0f + (k % 2) * 0.2f, lift = k % 3 == 0 ? 1.5f : (k % 3 == 1 ? 0.8f : 0.1f);
                Vector3 way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)), side = new Vector3(-way.Z, 0, way.X);
                Vector3 Rib(float f) => crown + way * f * 4.3f + Vector3.Up * (lift * Mathf.Sin(f * Mathf.Pi * 0.6f) - f * f * 2.4f);
                Color leaf = k % 2 == 0 ? new Color(0.24f, 0.48f, 0.16f) : new Color(0.36f, 0.58f, 0.20f);
                for (int n = 0; n < 3; n++)
                {
                    float f0 = n / 3.0f, f1 = (n + 1) / 3.0f;
                    float w0 = n == 0 ? 0.25f : (n == 1 ? 0.85f : 0.70f), w1 = n == 0 ? 0.85f : (n == 1 ? 0.70f : 0.05f);
                    var c0 = new Color(leaf, f0);
                    var c1 = new Color(leaf, f1);
                    foreach (float s in new[] { -1.0f, 1.0f })
                    {
                        CoastKit.Fade(st, Rib(f0), Rib(f0) + side * s * w0 + Vector3.Down * w0 * 0.5f, Rib(f1), Rib(f1) + side * s * w1 + Vector3.Down * w1 * 0.5f, c0, c1);
                    }
                }
            }

            return st.Commit();
        }

        private static Mesh ParasolMesh()
        {
            SurfaceTool st = CoastKit.Begin();
            AddBox(st, CoastKit.Box(new Vector3(0, 1.2f, 0), new Vector3(0.09f, 2.4f, 0.09f)), Colors.White);
            for (int k = 0; k < 8; k++)
            {
                float a0 = Mathf.Tau * k / 8.0f, a1 = Mathf.Tau * (k + 1) / 8.0f;
                Color c = k % 2 == 0 ? Colors.White : new Color(1.6f, 1.6f, 1.6f);
                CoastKit.Triangle(st, new Vector3(0, 2.7f, 0), new Vector3(Mathf.Cos(a0) * 1.5f, 2.05f, Mathf.Sin(a0) * 1.5f), new Vector3(Mathf.Cos(a1) * 1.5f, 2.05f, Mathf.Sin(a1) * 1.5f), c, c, c);
            }

            return st.Commit();
        }

        /// <summary>A hull with its bow toward -z, floating on y = 0.</summary>
        private static void AddHull(SurfaceTool st, float length, float beam, float side, Color color, Color stripe)
        {
            Vector3[] Line(float y, float grow) => new[]
            {
                new Vector3(-beam * 0.42f * grow, y, length * 0.5f), new Vector3(-beam * 0.5f * grow, y, 0.0f), new Vector3(-beam * 0.32f * grow, y, -length * 0.3f), new Vector3(0, y + (y > 0 ? 0.35f : 0.0f), -length * 0.5f * grow),
                new Vector3(beam * 0.32f * grow, y, -length * 0.3f), new Vector3(beam * 0.5f * grow, y, 0.0f), new Vector3(beam * 0.42f * grow, y, length * 0.5f),
            };
            Vector3[] low = Line(-0.4f, 0.82f), band = Line(side * 0.55f, 0.95f), top = Line(side, 1.0f);
            for (int k = 0; k < 7; k++)
            {
                int n = (k + 1) % 7;
                CoastKit.Quad(st, low[k], low[n], band[n], band[k], stripe);
                CoastKit.Quad(st, band[k], band[n], top[n], top[k], color);
                CoastKit.Triangle(st, top[k], top[n], new Vector3(0, side, 0), new Color(0.80f, 0.68f, 0.50f), new Color(0.80f, 0.68f, 0.50f), new Color(0.80f, 0.68f, 0.50f));
            }
        }

        private static Mesh YachtMesh()
        {
            SurfaceTool st = CoastKit.Begin();
            var glass = new Color(0.10f, 0.20f, 0.28f);
            AddHull(st, 18.0f, 5.0f, 2.0f, White, new Color(0.10f, 0.22f, 0.40f));
            AddBox(st, CoastKit.Box(new Vector3(0, 2.8f, 1.5f), new Vector3(3.6f, 1.7f, 9.0f)), White);
            AddBox(st, CoastKit.Box(new Vector3(0, 3.0f, 1.2f), new Vector3(3.7f, 0.7f, 8.8f)), glass);
            AddBox(st, CoastKit.Box(new Vector3(0, 4.4f, 2.4f), new Vector3(2.9f, 1.5f, 5.0f)), White);
            AddBox(st, CoastKit.Box(new Vector3(0, 4.5f, 2.2f), new Vector3(3.0f, 0.6f, 5.0f)), glass);
            AddBox(st, CoastKit.Box(new Vector3(0, 5.3f, 2.8f), new Vector3(3.2f, 0.18f, 4.6f)), White);
            AddBox(st, CoastKit.Box(new Vector3(0, 6.3f, 3.6f), new Vector3(0.14f, 2.0f, 0.14f)), White);
            return st.Commit();
        }

        private static Mesh SailboatMesh()
        {
            SurfaceTool st = CoastKit.Begin();
            AddHull(st, 11.0f, 3.2f, 1.2f, White, new Color(0.80f, 0.22f, 0.20f));
            AddBox(st, CoastKit.Box(new Vector3(0, 7.6f, -0.6f), new Vector3(0.16f, 13.0f, 0.16f)), new Color(0.86f, 0.84f, 0.80f));
            Color sail = new Color(0.99f, 0.98f, 0.94f), jib = new Color(0.97f, 0.80f, 0.55f);
            CoastKit.Triangle(st, new Vector3(0.05f, 2.2f, -0.4f), new Vector3(0.05f, 13.8f, -0.4f), new Vector3(1.2f, 2.4f, 4.8f), sail, sail, sail);
            CoastKit.Triangle(st, new Vector3(0, 12.0f, -0.8f), new Vector3(0, 1.6f, -5.2f), new Vector3(0.7f, 2.0f, -0.9f), jib, jib, jib);
            return st.Commit();
        }

        private static Mesh WeedMesh()
        {
            SurfaceTool st = CoastKit.Begin();
            for (int k = 0; k < 6; k++)
            {
                float angle = Mathf.Tau * k / 6.0f;
                Vector3 way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)), side = new Vector3(-way.Z, 0, way.X) * 0.28f;
                Vector3 mid = way * 0.55f + Vector3.Up * 0.9f, tip = way * (0.9f + 0.2f * (k % 2)) + Vector3.Up * (1.6f + 0.6f * (k % 3));
                CoastKit.Quad(st, -side * 0.6f, side * 0.6f, mid + side, mid - side, new Color(0.62f, 0.62f, 0.62f, 1.0f));
                CoastKit.Triangle(st, mid - side, mid + side, tip, new Color(0.9f, 0.9f, 0.9f), new Color(0.9f, 0.9f, 0.9f), Colors.White);
            }

            return st.Commit();
        }

        private static Mesh FishMesh()
        {
            SurfaceTool st = CoastKit.Begin();
            Color c = Colors.White, d = new Color(0.65f, 0.65f, 0.65f);
            Vector3 nose = new Vector3(0, 0, -0.7f), top = new Vector3(0, 0.34f, -0.1f), low = new Vector3(0, -0.30f, -0.1f), tail = new Vector3(0, 0, 0.55f);
            foreach (float s in new[] { -0.13f, 0.13f })
            {
                Vector3 flank = new Vector3(s, 0, -0.15f);
                CoastKit.Triangle(st, nose, top, flank, c, d, c);
                CoastKit.Triangle(st, nose, low, flank, c, c, c);
                CoastKit.Triangle(st, tail, top, flank, c, d, c);
                CoastKit.Triangle(st, tail, low, flank, c, c, c);
            }

            CoastKit.Triangle(st, tail, new Vector3(0, 0.30f, 0.95f), new Vector3(0, -0.30f, 0.95f), c, d, d);
            return st.Commit();
        }
    }
}
