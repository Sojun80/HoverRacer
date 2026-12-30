using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// What the road of a Coast track runs through and under: the town gate, the
    /// houses built over the street, the old aqueduct, the big wheel over the beach
    /// road and the raised drawbridge. Also the boulders in the corner cuts and the
    /// little squares kept clear of houses round them.
    /// </summary>
    public static partial class CoastScenery
    {
        private const float SquareRoom = 15.0f; // metres round a boulder in the town kept clear of houses

        private static readonly Color OldStone = new Color(0.86f, 0.76f, 0.60f);
        private static readonly Color Coral = new Color(0.96f, 0.42f, 0.36f);

        /// <summary>A boulder in a corner cut: where its middle stands.</summary>
        private static Vector3 BoulderAt(TrackPath path, CoastTerrain land, CoastBoulder b)
        {
            Vector3 p = path.Point(b.At) + CoastKit.Flat(path.Rights[path.Wrap(b.At)]) * b.Side * (path.HalfWidth(b.At) + b.Out);
            // The bank beside the road stands higher than the land under it: sit about where the two meet.
            float ground = land.Height(p.X, p.Z);
            p.Y = Mathf.Max(ground, (ground + path.Point(b.At).Y) * 0.5f);
            return p;
        }

        /// <summary>The boulders in the cuts. Before the houses, so that those keep out of the way.</summary>
        private static void AddBoulders(Town town)
        {
            foreach (CoastBoulder b in town.Path.Boulders)
            {
                Vector3 at = BoulderAt(town.Path, town.Land, b);
                foreach (int way in new[] { -9, 0, 9 })
                {
                    // Open from one end of the cut to the other, or the fence before the houses would close it.
                    Vector3 clear = BoulderAt(town.Path, town.Land, new CoastBoulder { At = b.At + way, Side = b.Side, Out = b.Out });
                    town.Squares.Add(new Vector2(clear.X, clear.Z));
                }

                var rock = new Transform3D(new Basis(Vector3.Up, b.At * 1.7f).Scaled(new Vector3(b.Size, b.Size * 0.9f, b.Size)), at + Vector3.Up * b.Size * 0.18f);
                town.Kit.Add("Boulder", rock, new Color(0.78f, 0.70f, 0.58f));
                _rocks.Add(rock);
            }
        }

        private static void AddLandmarks(Town town)
        {
            foreach (CoastPlace place in town.Path.Places)
            {
                switch (place.Kind)
                {
                    case CoastKind.TownGate: AddTownGate(town, place); break;
                    case CoastKind.OverHouse: AddOverHouse(town, place); break;
                    case CoastKind.Aqueduct: AddAqueduct(town, place); break;
                    case CoastKind.BigWheel: AddBigWheel(town, place); break;
                }
            }

            foreach (TrackLedge ledge in town.Path.Ledges) AddDrawbridge(town, ledge);
        }

        /// <summary>A solid foot beside the road: it counts as a building, so the fence and the car's collision know about it.</summary>
        private static Plot AddFoot(Town town, Vector3 at, Vector3 along, float length, float depth)
        {
            var plot = new Plot { Centre = new Vector2(at.X, at.Z), Along = new Vector2(along.X, along.Z), HalfLength = length * 0.5f, HalfDepth = depth * 0.5f };
            town.Plots.Add(plot);
            return plot;
        }

        /// <summary>A flat-sided arch between two feet, from its springing line up to a level top.</summary>
        private static void AddArch(SurfaceTool st, Vector3 middle, Vector3 across, float half, float spring, float crown, float top, float thick, Color color)
        {
            Vector3 along = across.Cross(Vector3.Up) * thick * 0.5f;
            const int pieces = 10;
            Vector3 On(int k)
            {
                float a = Mathf.Pi * (1.0f - k / (float)pieces);
                return middle + across * Mathf.Cos(a) * half + Vector3.Up * Mathf.Lerp(spring, crown, Mathf.Sin(a));
            }

            for (int k = 0; k < pieces; k++)
            {
                Vector3 a = On(k), b = On(k + 1), c = new Vector3(b.X, middle.Y + top, b.Z), d = new Vector3(a.X, middle.Y + top, a.Z);
                CoastKit.Quad(st, a + along, b + along, c + along, d + along, color);
                CoastKit.Quad(st, b - along, a - along, d - along, c - along, color);
                CoastKit.Quad(st, a - along, b - along, b + along, a + along, color * new Color(0.84f, 0.84f, 0.84f));
                CoastKit.Quad(st, d + along, c + along, c - along, d - along, color);
            }
        }

        /// <summary>The way into the old town: an arch under a clock tower.</summary>
        private static void AddTownGate(Town town, CoastPlace place)
        {
            TrackPath path = town.Path;
            int i = (place.From + place.To) / 2;
            Vector3 along = CoastKit.Flat(path.Tangents[i]), across = CoastKit.Flat(path.Rights[i]), p = path.Points[i];
            const float deep = 9.0f, wide = 8.0f, spring = 6.5f, crown = 13.0f, top = 17.0f;
            float half = path.HalfWidth(i) + 3.2f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = p + across * side * (half + wide * 0.5f);
                AddFoot(town, foot, along, deep, wide);
                AddBox(town.Paint, CoastKit.Standing(foot + Vector3.Down * 6.0f, along, wide, top + 6.0f, deep), OldStone);
                AddBox(town.Paint, CoastKit.Standing(foot + Vector3.Up * top, along, wide + 1.2f, 1.0f, deep + 1.2f), White);
                town.Kit.Add("Cone", CoastKit.Box(foot + Vector3.Up * (top + 5.0f), new Vector3(wide * 1.15f, 8.0f, wide * 1.15f)), new Color(0.80f, 0.42f, 0.27f));
                AddFlag(town, foot + Vector3.Up * (top + 8.5f), 4.0f, side < 0 ? Coral : new Color(0.10f, 0.42f, 0.62f), across);
            }

            AddArch(town.Paint, p, across, half, spring, crown, top, deep - 1.0f, OldStone);
            // The clock tower over the middle.
            AddBox(town.Paint, CoastKit.Standing(p + Vector3.Up * top, along, 9.0f, 13.0f, 7.5f), new Color(0.97f, 0.88f, 0.72f));
            AddBox(town.Paint, CoastKit.Standing(p + Vector3.Up * (top + 13.0f), along, 10.4f, 0.9f, 8.9f), White);
            Transform3D roof = CoastKit.Standing(p + Vector3.Up * (top + 13.9f), along, 9.6f, 5.0f, 8.2f);
            roof.Origin.Y = p.Y + top + 13.9f;
            town.Kit.Add("Roof", roof, new Color(0.80f, 0.42f, 0.27f));
            foreach (float way in new[] { -1.0f, 1.0f })
            {
                Vector3 face = p + along * way * 3.95f + Vector3.Up * (top + 7.0f);
                AddDisc(town.Paint, face, along * way, 3.1f, new Color(0.14f, 0.22f, 0.30f));
                AddDisc(town.Paint, face + along * way * 0.08f, along * way, 2.7f, White);
                AddBeam(town.Paint, face + along * way * 0.2f, face + along * way * 0.2f + Vector3.Up * 2.1f, 0.28f, new Color(0.14f, 0.22f, 0.30f));
                AddBeam(town.Paint, face + along * way * 0.2f, face + along * way * 0.2f + across * way * 1.3f + Vector3.Up * 0.5f, 0.34f, new Color(0.14f, 0.22f, 0.30f));
            }

            AddText(town.Coast, place.Name, p - along * (deep * 0.5f - 0.1f) + Vector3.Up * 14.2f, -along, 1.9f, new Color(0.45f, 0.26f, 0.12f));
        }

        private static void AddDisc(SurfaceTool st, Vector3 middle, Vector3 facing, float radius, Color color)
        {
            Vector3 x = Vector3.Up.Cross(facing).Normalized();
            const int around = 18;
            Vector3 Rim(int k) => middle + (x * Mathf.Cos(Mathf.Tau * k / around) + Vector3.Up * Mathf.Sin(Mathf.Tau * k / around)) * radius;
            for (int k = 0; k < around; k++) CoastKit.Triangle(st, middle, Rim(k), Rim(k + 1), color, color, color);
        }

        /// <summary>A house built over the street on two legs.</summary>
        private static void AddOverHouse(Town town, CoastPlace place)
        {
            TrackPath path = town.Path;
            int i = (place.From + place.To) / 2;
            Vector3 along = CoastKit.Flat(path.Tangents[i]), across = CoastKit.Flat(path.Rights[i]), p = path.Points[i];
            float deep = (place.To - place.From) * TrackPath.Step, half = path.HalfWidth(i) + 3.4f;
            const float leg = 7.0f, under = 10.5f;
            Color wall = town.Pick(HouseColors);
            float top = under + 8.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = p + across * side * (half + leg * 0.5f);
                Plot plot = AddFoot(town, foot, along, deep, leg);
                float low = Mathf.Min(p.Y, town.Land.Range(plot.Centre, 5.0f).low) - 4.0f;
                town.Kit.Add("Front", OnPlot(plot, low, p.Y + top), new Color(wall, 0.1f));
            }

            var over = new Plot { Centre = new Vector2(p.X, p.Z), Along = new Vector2(along.X, along.Z), HalfLength = deep * 0.5f, HalfDepth = half };
            town.Kit.Add("Front", OnPlot(over, p.Y + under, p.Y + top), new Color(wall, 0.1f));
            town.Kit.Add("Block", OnPlot(over, p.Y + under - 0.7f, p.Y + under, 1.04f, 1.0f), new Color(0.50f, 0.34f, 0.22f));
            var all = new Plot { Centre = over.Centre, Along = new Vector2(across.X, across.Z), HalfLength = half + leg, HalfDepth = deep * 0.5f };
            Transform3D roof = OnPlot(all, p.Y + top, p.Y + top + 3.4f, 1.05f, 1.12f);
            roof.Origin.Y = p.Y + top;
            town.Kit.Add("Roof", roof, new Color(0.76f, 0.38f, 0.25f));
        }

        /// <summary>
        /// A long stone aqueduct, level across the valley. It goes over the street at the
        /// middle of its place, square to it, and carries on over whatever road lies beyond.
        /// </summary>
        private static void AddAqueduct(Town town, CoastPlace place)
        {
            TrackPath path = town.Path;
            Vector3 a = path.Point(place.From), b = path.Point(place.To), across = CoastKit.Flat(b - a);
            // High enough for every road under it.
            float level = Mathf.Max(a.Y, b.Y) + 11.5f;
            const float pitch = 15.0f, thick = 4.0f;
            Vector3 At(float s) { Vector3 p = a + across * s; p.Y = level; return p; }
            float reach = a.DistanceTo(b);
            var piers = new List<float>();
            for (float s = -75.0f; s <= reach + 75.0f; s += pitch * 0.5f)
            {
                if (piers.Count > 0 && s - piers[piers.Count - 1] < pitch - 0.1f) continue;
                Vector3 p = At(s);
                var plot = new Plot { Centre = new Vector2(p.X, p.Z), Along = new Vector2(across.X, across.Z), HalfLength = 1.7f, HalfDepth = thick * 0.5f + 0.4f };
                float ground = town.Land.Height(p.X, p.Z);
                if (ground < town.Land.Sea + 1.0f || !town.ClearOfRoads(plot, ground - 2.0f, level + 5.0f, 3.4f) || !town.Free(plot)) continue;
                piers.Add(s);
                if (ground > level + 3.0f) continue; // it has run into the hill
                town.Plots.Add(plot);
                AddBox(town.Paint, CoastKit.Standing(new Vector3(p.X, ground - 3.0f, p.Z), across, thick, level - ground + 4.0f, 3.4f), OldStone);
            }

            for (int k = 0; k + 1 < piers.Count; k++)
            {
                float half = (piers[k + 1] - piers[k]) * 0.5f - 1.7f;
                Vector3 middle = At((piers[k] + piers[k + 1]) * 0.5f);
                AddArch(town.Paint, middle, across, half, -1.0f - half * 0.12f, 1.2f, 4.0f, thick - 0.4f, OldStone);
                AddBox(town.Paint, CoastKit.Standing(middle + Vector3.Up * 4.0f, across, thick + 0.8f, 1.1f, (half + 1.7f) * 2.0f), OldStone * new Color(1.08f, 1.08f, 1.08f));
                foreach (float s in new[] { piers[k], piers[k + 1] }) AddBox(town.Paint, CoastKit.Standing(At(s) + Vector3.Down * 1.5f, across, thick - 0.1f, 5.5f, 3.4f), OldStone);
            }
        }

        /// <summary>The big wheel on the beach: the road runs between its legs.</summary>
        private static void AddBigWheel(Town town, CoastPlace place)
        {
            TrackPath path = town.Path;
            int i = place.From;
            Vector3 along = CoastKit.Flat(path.Tangents[i]), across = CoastKit.Flat(path.Rights[i]), p = path.Points[i];
            TrackApron strip = path.Aprons.Find(q => i >= q.From && i < q.To);
            float half = path.HalfWidth(i), right = half + 5.0f, left = -half - 4.0f - (strip.Side < 0 ? strip.Width : 0.0f);
            const float radius = 24.0f, hub = 38.0f;
            Vector3 middle = p + across * (left + right) * 0.5f + Vector3.Up * hub;
            foreach (float x in new[] { left, right })
            {
                foreach (float z in new[] { -9.0f, 9.0f })
                {
                    Vector3 foot = p + across * x + along * z;
                    foot.Y = Mathf.Min(town.Land.Height(foot.X, foot.Z), p.Y) - 2.0f;
                    AddFoot(town, foot, along, 2.6f, 2.6f);
                    AddBox(town.Paint, CoastKit.Standing(foot, along, 2.6f, p.Y - foot.Y + 1.2f, 2.6f), Concrete);
                    AddBeam(town.Paint, new Vector3(foot.X, p.Y, foot.Z), middle + along * Mathf.Sign(z) * 2.4f, 1.3f, White);
                }
            }

            AddBeam(town.Paint, middle - along * 4.0f, middle + along * 4.0f, 3.0f, Coral);
            town.Coast.AddChild(new CoastWheel { Name = "BigWheel", PhysicsInterpolationMode = Node.PhysicsInterpolationModeEnum.Off, Radius = radius, Transform = new Transform3D(new Basis(across, Vector3.Up, across.Cross(Vector3.Up)), middle) });
        }

        /// <summary>The raised drawbridge: a pair of towers at each side of the gap, the cut ends of the deck and a boat going through.</summary>
        private static void AddDrawbridge(Town town, TrackLedge ledge)
        {
            TrackPath path = town.Path;
            float sea = path.WaterLevel;
            foreach (int i in new[] { ledge.Lip, ledge.Land })
            {
                Vector3 along = CoastKit.Flat(path.Tangents[i]), across = CoastKit.Flat(path.Rights[i]), p = path.Points[i];
                float half = path.HalfWidth(i), back = i == ledge.Lip ? -1.0f : 1.0f;
                // The end of the deck, in warning stripes.
                const int stripes = 10;
                for (int n = 0; n < stripes; n++)
                {
                    Vector3 a = CoastKit.Beside(path, i, Mathf.Lerp(-half - 1.2f, half + 1.2f, n / (float)stripes), -0.05f), b = CoastKit.Beside(path, i, Mathf.Lerp(-half - 1.2f, half + 1.2f, (n + 1) / (float)stripes), -0.05f);
                    Vector3 drop = Vector3.Down * 3.0f + along * back * 1.2f;
                    CoastKit.Quad(town.Paint, a, b, b + drop, a + drop, n % 2 == 0 ? BrakeColor : White);
                }

                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 foot = p + across * side * (half + 6.5f) + along * back * 5.0f;
                    AddBox(town.Paint, CoastKit.Standing(new Vector3(foot.X, sea - 12.0f, foot.Z), along, 9.0f, 14.0f, 13.0f), Stone);
                    AddBox(town.Paint, CoastKit.Standing(new Vector3(foot.X, sea + 1.0f, foot.Z), along, 6.0f, p.Y + 19.0f - sea, 8.0f), OldStone);
                    AddBox(town.Paint, CoastKit.Standing(new Vector3(foot.X, p.Y + 20.0f, foot.Z), along, 7.6f, 1.2f, 9.6f), White);
                    town.Kit.Add("Cone", CoastKit.Box(new Vector3(foot.X, p.Y + 25.7f, foot.Z), new Vector3(8.0f, 9.0f, 8.0f)), new Color(0.10f, 0.42f, 0.62f));
                    AddFlag(town, new Vector3(foot.X, p.Y + 29.5f, foot.Z), 5.0f, Coral, across);
                    // The chains that hold the two halves up.
                    Vector3 hold = CoastKit.Beside(path, i, side * (half + 1.0f), 0.0f);
                    AddBeam(town.Paint, hold, new Vector3(foot.X, p.Y + 17.0f, foot.Z) - along * back * 4.0f, 0.4f, new Color(0.20f, 0.24f, 0.28f));
                }
            }

            int mid = (ledge.Lip + ledge.Land) / 2;
            Vector3 way = CoastKit.Flat(path.Rights[mid]), at = path.Points[mid] + way * 15.0f;
            town.Kit.Add("Yacht", new Transform3D(new Basis(Vector3.Up.Cross(way) * 1.3f, Vector3.Up * 1.3f, way * 1.3f), new Vector3(at.X, sea, at.Z)), Colors.White);
        }
    }

    /// <summary>The turning part of the big wheel: a rim, spokes and cabins that hang level.</summary>
    public partial class CoastWheel : Node3D
    {
        public float Radius = 24.0f;
        private const int Cabins = 14;
        private const float Turn = 0.10f; // radians a second
        private Node3D _rim;
        private MultiMesh _cabins;
        private float _angle;

        private static readonly Color[] Colours =
        {
            new Color(0.95f, 0.36f, 0.34f), new Color(0.99f, 0.76f, 0.24f), new Color(0.16f, 0.62f, 0.72f), new Color(0.98f, 0.58f, 0.64f), new Color(0.24f, 0.66f, 0.46f),
        };

        public override void _Ready()
        {
            SurfaceTool st = CoastKit.Begin();
            void Bar(Vector3 a, Vector3 b, float thick, Color color)
            {
                Vector3 z = (b - a).Normalized(), x = z.Cross(Vector3.Back).Normalized() * thick * 0.5f, y = Vector3.Back * thick * 0.5f;
                CoastKit.Quad(st, a - x - y, b - x - y, b - x + y, a - x + y, color);
                CoastKit.Quad(st, a + x - y, b + x - y, b + x + y, a + x + y, color);
                CoastKit.Quad(st, a - x - y, b - x - y, b + x - y, a + x - y, color);
                CoastKit.Quad(st, a - x + y, b - x + y, b + x + y, a + x + y, color);
            }

            Vector3 On(float k, float r, float z) => new Vector3(Mathf.Cos(Mathf.Tau * k / Cabins) * r, Mathf.Sin(Mathf.Tau * k / Cabins) * r, z);
            for (int k = 0; k < Cabins; k++)
            {
                foreach (float z in new[] { -2.0f, 2.0f })
                {
                    Bar(On(k, 0.0f, z), On(k, Radius, z), 0.28f, Colors.White);
                    Bar(On(k, Radius, z), On(k + 0.5f, Radius, z), 0.7f, Colors.White);
                    Bar(On(k + 0.5f, Radius, z), On(k + 1, Radius, z), 0.7f, Colors.White);
                    Bar(On(k, Radius * 0.8f, z), On(k + 1, Radius * 0.8f, z), 0.35f, new Color(0.96f, 0.42f, 0.36f));
                }
            }

            _rim = new Node3D();
            AddChild(_rim);
            _rim.AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = CoastKit.Paint() });
            _cabins = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new CylinderMesh { TopRadius = 1.5f, BottomRadius = 1.2f, Height = 2.6f, RadialSegments = 10, Rings = 1 }, InstanceCount = Cabins };
            for (int k = 0; k < Cabins; k++) _cabins.SetInstanceColor(k, Colours[k % Colours.Length]);
            float box = Radius + 4.0f;
            AddChild(new MultiMeshInstance3D { Multimesh = _cabins, MaterialOverride = CoastKit.Paint(), CustomAabb = new Aabb(new Vector3(-box, -box, -4.0f), new Vector3(box * 2.0f, box * 2.0f, 8.0f)) });
            Place();
        }

        public override void _Process(double delta)
        {
            _angle = Mathf.PosMod(_angle + Turn * (float)delta, Mathf.Tau);
            Place();
        }

        private void Place()
        {
            _rim.Rotation = new Vector3(0.0f, 0.0f, _angle);
            for (int k = 0; k < Cabins; k++)
            {
                float a = _angle + Mathf.Tau * k / Cabins;
                _cabins.SetInstanceTransform(k, new Transform3D(Basis.Identity, new Vector3(Mathf.Cos(a) * Radius, Mathf.Sin(a) * Radius - 1.6f, 0.0f)));
            }
        }
    }
}
