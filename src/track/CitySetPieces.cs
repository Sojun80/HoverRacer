using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The buildings that belong to the road: the ones it runs through, squeezes
    /// between, crosses the roofs of, or winds round. Each is described by a
    /// CityFeature on the track. None of them has collision: the road's own
    /// walls keep the craft inside, and every block is checked against every
    /// road so that nothing solid-looking ever stands on one.
    /// </summary>
    public static partial class CityScenery
    {
        private static readonly Color Pink = new Color(1.0f, 0.15f, 0.55f);

        /// <summary>A building footprint, turned to any angle, from Y0 to Y1.</summary>
        public struct Block
        {
            public Vector2 Centre;
            public Vector2 Along;      // unit vector; the other axis is at a right angle to it
            public float HalfLength;   // along Along
            public float HalfDepth;    // across it
            public float Y0, Y1;

            public Vector2 ToLocal(Vector2 p)
            {
                Vector2 d = p - Centre;
                return new Vector2(d.Dot(Along), d.Dot(new Vector2(-Along.Y, Along.X)));
            }

            public float DistanceTo(Vector2 p)
            {
                Vector2 q = ToLocal(p).Abs() - new Vector2(HalfLength, HalfDepth);
                return new Vector2(Mathf.Max(q.X, 0.0f), Mathf.Max(q.Y, 0.0f)).Length();
            }

            public Transform3D Box()
            {
                var x = new Vector3(Along.X, 0, Along.Y) * HalfLength * 2.0f;
                var z = new Vector3(-Along.Y, 0, Along.X) * HalfDepth * 2.0f;
                return new Transform3D(new Basis(x, Vector3.Up * (Y1 - Y0), z), new Vector3(Centre.X, (Y0 + Y1) * 0.5f, Centre.Y));
            }
        }

        /// <summary>Everything the set pieces add to, so the whole lot ends up in a handful of meshes.</summary>
        private class Pieces
        {
            public Node3D City;
            public TrackPath[] Roads;
            public List<ShopRow> Shops; // for the detail that goes over them
            public readonly List<Block> Blocks = new List<Block>();
            public readonly List<Transform3D> Towers = new List<Transform3D>();
            public readonly List<Color> TowerColors = new List<Color>();
            public readonly List<Transform3D> Neon = new List<Transform3D>();
            public readonly List<Color> NeonColors = new List<Color>();
            public readonly List<Transform3D> Props = new List<Transform3D>();
            public readonly List<Color> PropColors = new List<Color>();
            public readonly SurfaceTool[] Lining = { Begin(), Begin() }; // by style
            public readonly Random Random = new Random(77);

            public float Rand(float a, float b) { return a + (b - a) * (float)Random.NextDouble(); }

            public void AddNeon(Transform3D box, Color color) { Neon.Add(box); NeonColors.Add(color); }

            public void AddTower(Block block)
            {
                Blocks.Add(block);
                Towers.Add(block.Box());
                TowerColors.Add(new Color(Rand(0, 1), Rand(0, 1), 0.0f));
            }

            /// <summary>True if the block keeps clear of every road, apart from samples From to To of `own`.</summary>
            public bool Clear(Block b, TrackPath own = null, int from = 0, int to = -1)
            {
                foreach (TrackPath road in Roads)
                {
                    for (int i = 0; i < road.Count; i++)
                    {
                        if (road == own && i >= from && i <= to)
                        {
                            continue;
                        }

                        Vector3 p = road.Points[i];
                        // Room for the deck under the road, and for the car and camera over it.
                        if (p.Y - 4.0f > b.Y1 || p.Y + 11.0f < b.Y0)
                        {
                            continue;
                        }

                        if (b.DistanceTo(new Vector2(p.X, p.Z)) < road.HalfWidth(i) + 1.2f)
                        {
                            return false;
                        }
                    }
                }

                return true;
            }
        }

        private static List<Block> BuildFeatures(Node3D city, TrackPath[] roads, List<ShopRow> shops)
        {
            var pieces = new Pieces { City = city, Roads = roads, Shops = shops };
            // Big fixed pieces first; the rows of buildings then fit in round them.
            foreach (TrackPath road in roads)
            {
                foreach (CityFeature f in road.Features)
                {
                    if (f.Kind == CityFeatureKind.Passage) BuildPassage(pieces, road, f);
                    if (f.Kind == CityFeatureKind.Tower) BuildRoundTower(pieces, road, f);
                    if (f.Kind == CityFeatureKind.Rooftop) BuildRooftops(pieces, road, f);
                }
            }

            pieces.Blocks.Add(TrainRoom(roads[0]));
            foreach (TrackPath road in roads)
            {
                foreach (CityFeature f in road.Features)
                {
                    if (f.Kind == CityFeatureKind.Canyon) BuildCanyon(pieces, road, f);
                }

                BuildAprons(pieces, road);
            }

            AddBoxes(city, "SetPieceTowers", pieces.Towers, pieces.TowerColors, TowerMaterial());
            AddBoxes(city, "SetPieceNeon", pieces.Neon, pieces.NeonColors, Neon(1.35f));
            AddBoxes(city, "SetPieceProps", pieces.Props, pieces.PropColors, PropMaterial());
            for (int style = 0; style < 2; style++)
            {
                ArrayMesh mesh = pieces.Lining[style].Commit();
                if (mesh.GetSurfaceCount() > 0)
                {
                    city.AddChild(new MeshInstance3D { Name = style == 0 ? "ShopFronts" : "Garage", Mesh = mesh, MaterialOverride = LiningMaterial(style), CastShadow = Off });
                }
            }

            return pieces.Blocks;
        }

        // ---- Through a building ------------------------------------------

        private static void BuildPassage(Pieces pieces, TrackPath road, CityFeature f)
        {
            // Start and end where the hall's own walls are clear of any other road,
            // so a building at a fork never stands in the lane beside it.
            while (f.From < f.To && !HallClear(pieces, road, f, f.From)) f.From++;
            while (f.To > f.From && !HallClear(pieces, road, f, f.To)) f.To--;

            // The footprint: the smallest box, at any angle, that holds the hall and
            // stands clear of every other road. If none does, start further in.
            bool straight = f.Style == 0;
            Block best = default;
            for (int shift = 0; shift < 30 && !FindFootprint(pieces, road, f, straight, out best); shift++)
            {
                f.From++;
            }

            // Grow each side outward as far as the other roads allow.
            var across = new Vector2(-best.Along.Y, best.Along.X);
            for (int side = 0; side < 4; side++)
            {
                bool lengthwise = side < 2;
                if (straight && lengthwise)
                {
                    continue;
                }

                Vector2 way = (lengthwise ? best.Along : across) * (side % 2 == 0 ? 1.0f : -1.0f);
                for (float grown = 0.0f; grown < f.Side; grown += 2.0f)
                {
                    Block bigger = best;
                    bigger.Centre += way;
                    if (lengthwise) bigger.HalfLength += 1.0f; else bigger.HalfDepth += 1.0f;
                    if (!pieces.Clear(bigger, road, f.From - 14, f.To + 14))
                    {
                        break;
                    }

                    best = bigger;
                }
            }

            // Where the road crosses the walls, going in and coming out.
            int enter = f.From, leave = f.To;
            while (enter > f.From - 60 && Inside(best, road, enter - 1)) enter--;
            while (leave < f.To + 60 && Inside(best, road, leave + 1)) leave++;
            enter = road.Wrap(enter);
            leave = road.Wrap(leave);
            pieces.Blocks.Add(best);
            if (!pieces.Clear(best, road, 0, road.Count))
            {
                // Only possible if a track is changed so that two roads squeeze the building.
                GD.PushWarning($"{f.Name}: the building touches another road.");
            }

            ShaderMaterial material = TowerMaterial();
            var at = new Vector4[2];
            var ways = new Vector4[2];
            Color trim = f.Style == 1 ? AlternateColor : (f.Shops ? Pink : EdgeColor);
            for (int k = 0; k < 2; k++)
            {
                int i = k == 0 ? enter : leave;
                Vector3 p = road.Points[i], way = Flat(road.Tangents[i]);
                float half = road.HalfWidth(i) + f.Setback;
                at[k] = new Vector4(p.X, p.Y, p.Z, half + 0.3f);
                ways[k] = new Vector4(way.X, way.Y, way.Z, f.Ceiling + 0.3f);

                // A lit frame round the opening, with the building's name over the way in.
                Transform3D gate = new Transform3D(new Basis(way.Cross(Vector3.Up), Vector3.Up, -way), p + (k == 0 ? -way : way) * 1.2f);
                pieces.AddNeon(gate * Box(new Vector3(-half, f.Ceiling * 0.5f, 0), new Vector3(0.8f, f.Ceiling + 0.8f, 0.8f)), trim);
                pieces.AddNeon(gate * Box(new Vector3(half, f.Ceiling * 0.5f, 0), new Vector3(0.8f, f.Ceiling + 0.8f, 0.8f)), trim);
                pieces.AddNeon(gate * Box(new Vector3(0, f.Ceiling, 0), new Vector3(half * 2.0f, 0.8f, 0.8f)), trim);
                if (k == 0)
                {
                    pieces.City.AddChild(new Label3D
                    {
                        Text = f.Name, FontSize = 256, PixelSize = Mathf.Min(0.014f, half * 1.7f / (f.Name.Length * 150.0f)), OutlineSize = 0, Shaded = false,
                        Modulate = trim.Lerp(Colors.White, 0.35f),
                        Transform = gate * new Transform3D(Basis.Identity, new Vector3(0, f.Ceiling + 3.4f, half * 0.6f)),
                    });
                }
            }

            material.SetShaderParameter("portal_at", at);
            material.SetShaderParameter("portal_way", ways);
            AddBoxes(pieces.City, "Hollow_" + f.Name.Replace(" ", ""), new List<Transform3D> { best.Box() }, new List<Color> { new Color(0.55f, f.Style == 1 ? 0.2f : 0.9f, 0) }, material);
            AddRoofTrim(pieces, best, trim);

            // The hall itself.
            SurfaceTool lining = pieces.Lining[f.Style];
            for (int i = enter - 1; i < leave + 1; i++)
            {
                AddLining(lining, road, i, f.Setback, f.Ceiling);
            }

            f.From = enter;
            f.To = leave;
        }

        private static bool FindFootprint(Pieces pieces, TrackPath road, CityFeature f, bool straight, out Block best)
        {
            best = default;
            float bestArea = float.MaxValue, top = 0.0f;
            for (int i = f.From; i <= f.To; i++)
            {
                top = Mathf.Max(top, road.Points[i].Y);
            }

            Vector3 chord = road.Point(f.To) - road.Point(f.From);
            float chordAngle = Mathf.Atan2(chord.Z, chord.X);
            for (int step = 0; step < (straight ? 1 : 30); step++)
            {
                float angle = chordAngle + Mathf.DegToRad(step * 3.0f);
                var b = new Block { Along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), Y0 = 0.0f, Y1 = top + f.Ceiling + f.Above };
                Vector2 min = new Vector2(1e9f, 1e9f), max = -min;
                for (int i = f.From; i <= f.To; i++)
                {
                    Vector2 q = b.ToLocal(new Vector2(road.Points[i].X, road.Points[i].Z));
                    float room = road.HalfWidth(i) + f.Setback + 1.0f;
                    bool end = straight || i < f.From + 4 || i > f.To - 4; // the walls may cut straight across the way in and out
                    Vector3 right = Flat(road.Rights[i]);
                    Vector2 across = b.ToLocal(b.Centre + new Vector2(right.X, right.Z)).Abs() * room;
                    Vector2 pad = end ? across : new Vector2(room, room);
                    min = min.Min(q - pad);
                    max = max.Max(q + pad);
                }

                Vector2 size = max - min;
                Vector2 mid = (min + max) * 0.5f;
                b.Centre = b.Along * mid.X + new Vector2(-b.Along.Y, b.Along.X) * mid.Y;
                b.HalfLength = size.X * 0.5f;
                b.HalfDepth = size.Y * 0.5f;
                if (size.X * size.Y < bestArea && (straight || pieces.Clear(b, road, f.From - 14, f.To + 14)))
                {
                    bestArea = size.X * size.Y;
                    best = b;
                }
            }

            return bestArea < float.MaxValue;
        }

        private static bool HallClear(Pieces pieces, TrackPath road, CityFeature f, int i)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 p = Edge(road, i, side, road.HalfWidth(i) + f.Setback + 0.6f, 0.0f);
                foreach (TrackPath other in pieces.Roads)
                {
                    for (int k = 0; other != road && k < other.Count; k++)
                    {
                        Vector3 q = other.Points[k];
                        if (Mathf.Abs(q.Y - p.Y) < 14.0f && new Vector2(q.X - p.X, q.Z - p.Z).Length() < other.HalfWidth(k) + 1.0f)
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        private static bool Inside(Block b, TrackPath road, int i)
        {
            Vector3 p = road.Point(i);
            Vector2 q = b.ToLocal(new Vector2(p.X, p.Z)).Abs();
            return q.X <= b.HalfLength && q.Y <= b.HalfDepth;
        }

        /// <summary>Side walls, ceiling and pavements for one step of a passage.</summary>
        private static void AddLining(SurfaceTool st, TrackPath road, int i, float setback, float ceiling)
        {
            i = road.Wrap(i);
            int j = road.Wrap(i + 1);
            float s0 = i * TrackPath.Step, s1 = s0 + TrackPath.Step;
            float a = road.HalfWidth(i) + setback, b = road.HalfWidth(j) + setback;
            for (int side = -1; side <= 1; side += 2)
            {
                float kind = side < 0 ? 0.0f : 0.33f;
                Lined(st, Edge(road, i, side, a, -0.4f), Edge(road, i, side, a, ceiling), Edge(road, j, side, b, ceiling), Edge(road, j, side, b, -0.4f),
                    new Vector2(s0, 0), new Vector2(s0, ceiling), new Vector2(s1, ceiling), new Vector2(s1, 0), kind);
                Lined(st, Edge(road, i, side, a - setback + 0.5f, -0.3f), Edge(road, i, side, a, -0.3f), Edge(road, j, side, b, -0.3f), Edge(road, j, side, b - setback + 0.5f, -0.3f),
                    new Vector2(s0, 0), new Vector2(s0, setback), new Vector2(s1, setback), new Vector2(s1, 0), 1.0f);
            }

            Lined(st, Edge(road, i, -1, a, ceiling), Edge(road, i, 1, a, ceiling), Edge(road, j, 1, b, ceiling), Edge(road, j, -1, b, ceiling),
                new Vector2(s0, -a), new Vector2(s0, a), new Vector2(s1, b), new Vector2(s1, -b), 0.66f);
        }

        /// <summary>A quad whose colour says what it is: 0 or 0.33 a wall, 0.66 ceiling, 1 pavement. UVs are metres.</summary>
        private static void Lined(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, float kind)
        {
            var color = new Color(kind, 0, 0);
            st.SetColor(color); st.SetUV(ua); st.AddVertex(a);
            st.SetColor(color); st.SetUV(ub); st.AddVertex(b);
            st.SetColor(color); st.SetUV(uc); st.AddVertex(c);
            st.SetColor(color); st.SetUV(ua); st.AddVertex(a);
            st.SetColor(color); st.SetUV(uc); st.AddVertex(c);
            st.SetColor(color); st.SetUV(ud); st.AddVertex(d);
        }

        // ---- Between buildings -------------------------------------------

        private static void BuildCanyon(Pieces pieces, TrackPath road, CityFeature f)
        {
            string[] names = { "ORBIT TEA", "KITE NOODLES", "9TH CLOUD", "TIDEWIRE", "MOTH & CO", "VOLT BATHS", "PAPER MOON", "SLOW ECHO" };
            int sign = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                float s = f.From * TrackPath.Step;
                while (s < f.To * TrackPath.Step)
                {
                    float length = pieces.Rand(20.0f, 34.0f);
                    int mid = road.Wrap(Mathf.RoundToInt((s + length * 0.5f) / TrackPath.Step));
                    s += length + 1.5f;
                    Vector3 along = Flat(road.Tangents[mid]), out_ = Flat(road.Rights[mid]) * side;
                    float depth = pieces.Rand(22.0f, 32.0f);
                    float ground = road.Points[mid].Y;
                    float height = ground + f.Above * pieces.Rand(0.45f, 1.0f);
                    bool placed = false;
                    var block = new Block();
                    float gap = f.Setback;
                    for (; gap < f.Setback + 12.0f && !placed; gap += 0.5f)
                    {
                        Vector3 c = road.Points[mid] + out_ * (road.HalfWidth(mid) + gap + depth * 0.5f);
                        block = new Block { Centre = new Vector2(c.X, c.Z), Along = new Vector2(along.X, along.Z), HalfLength = length * 0.5f, HalfDepth = depth * 0.5f, Y0 = 0.0f, Y1 = height };
                        placed = pieces.Clear(block);
                        // Another road passes overhead: stay under it.
                        for (float lower = height - 6.0f; !placed && lower > ground + 14.0f; lower -= 6.0f)
                        {
                            block.Y1 = lower;
                            placed = pieces.Clear(block);
                        }
                    }

                    foreach (Block other in pieces.Blocks)
                    {
                        placed &= !Overlap(block, other);
                    }

                    if (!placed)
                    {
                        continue;
                    }

                    // Standing right on the pavement: a lit front, a sign and a cornice.
                    pieces.AddTower(block);
                    Vector3 face = road.Points[mid] + out_ * (road.HalfWidth(mid) + gap - 0.5f);
                    face = new Vector3(block.Centre.X, 0, block.Centre.Y) - out_ * (depth * 0.5f + 0.15f);
                    if (f.Shops)
                    {
                        Vector3 l = face - along * length * 0.5f, r = face + along * length * 0.5f;
                        float s0 = s - length - 1.5f;
                        float y = ground - 0.6f;
                        Lined(pieces.Lining[0], l + Vector3.Up * y, l + Vector3.Up * (y + 7.4f), r + Vector3.Up * (y + 7.4f), r + Vector3.Up * y,
                            new Vector2(s0, 0), new Vector2(s0, 7.4f), new Vector2(s0 + length, 7.4f), new Vector2(s0 + length, 0), side < 0 ? 0.0f : 0.33f);
                        pieces.Shops.Add(new ShopRow { Start = l + Vector3.Up * y, Along = along, Out = -out_, Length = length, Offset = s0 });
                    }

                    Color color = NeonColor(pieces);
                    if (block.Y1 > ground + 24.0f)
                    {
                        // A tall blade sign on the near corner, and a lit line part way up.
                        float blade = Mathf.Min(pieces.Rand(12.0f, 26.0f), block.Y1 - ground - 14.0f);
                        Vector3 corner = face - along * (length * 0.5f - 0.6f) - out_ * 0.4f + Vector3.Up * (ground + 11.0f + blade * 0.5f);
                        pieces.AddNeon(new Transform3D(new Basis(along * 0.5f, Vector3.Up * blade, out_ * 1.0f), corner), color);
                        AddRoofTrim(pieces, block, color);
                    }

                    if (f.Shops && sign < names.Length && block.Y1 > ground + 20.0f && pieces.Rand(0, 1) < 0.75f)
                    {
                        // Shop names turned to face the traffic, high enough to clear the car and camera.
                        Vector3 position = face - out_ * 3.4f + Vector3.Up * (ground + 11.5f) - along * (length * 0.25f);
                        Vector3 facing = (-along - out_ * 0.45f).Normalized();
                        pieces.City.AddChild(new Label3D
                        {
                            Text = names[sign], FontSize = 200, PixelSize = 0.0075f, OutlineSize = 0, Shaded = false, Modulate = color.Lerp(Colors.White, 0.3f),
                            Transform = new Transform3D(new Basis(Vector3.Up.Cross(facing).Normalized(), Vector3.Up, facing), position),
                        });
                        sign++;
                    }
                }
            }

            // Pavements, and bridges between the two sides overhead.
            for (int i = f.From; f.Shops && i < f.To; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int j = road.Wrap(i + 1);
                    float a = road.HalfWidth(i), b = road.HalfWidth(j), wide = f.Setback + 1.5f;
                    Lined(pieces.Lining[0], Edge(road, i, side, a + 0.4f, -0.3f), Edge(road, i, side, a + wide, -0.3f), Edge(road, j, side, b + wide, -0.3f), Edge(road, j, side, b + 0.4f, -0.3f),
                        new Vector2(i * 2.0f, 0), new Vector2(i * 2.0f, wide), new Vector2(i * 2.0f + 2.0f, wide), new Vector2(i * 2.0f + 2.0f, 0), 1.0f);
                }
            }

            int spacing = f.Shops ? 38 : 60, count = 0;
            for (int i = f.From + 14; i < f.To - 6; i += spacing)
            {
                Vector3 p = road.Points[i], over = Flat(road.Rights[i]);
                float low = p.Y + 14.0f + (count++ % 3) * 7.0f;
                var bridge = new Block
                {
                    Centre = new Vector2(p.X, p.Z), Along = new Vector2(over.X, over.Z),
                    HalfLength = road.HalfWidth(i) + f.Setback + 5.0f, HalfDepth = 3.0f, Y0 = low, Y1 = low + 4.6f,
                };
                if (!pieces.Clear(bridge))
                {
                    continue;
                }

                pieces.Towers.Add(bridge.Box());
                pieces.TowerColors.Add(new Color(0.98f, pieces.Rand(0, 1), 0.0f)); // most of its windows lit
                Color under = count % 2 == 0 ? ArchColor : Pink;
                Transform3D frame = new Transform3D(new Basis(over, Vector3.Up, over.Cross(Vector3.Up)), new Vector3(p.X, low - 0.15f, p.Z));
                pieces.AddNeon(frame * Box(new Vector3(0, 0, 3.0f), new Vector3(bridge.HalfLength * 2.0f, 0.35f, 0.35f)), under);
                pieces.AddNeon(frame * Box(new Vector3(0, 0, -3.0f), new Vector3(bridge.HalfLength * 2.0f, 0.35f, 0.35f)), under);
            }
        }

        private static bool Overlap(Block a, Block b)
        {
            if (a.Y1 < b.Y0 || b.Y1 < a.Y0)
            {
                return false;
            }

            // Separating axes of two turned rectangles. A little overlap is fine
            // between neighbours in a curved row.
            Vector2 aSide = new Vector2(-a.Along.Y, a.Along.X), bSide = new Vector2(-b.Along.Y, b.Along.X);
            foreach (Vector2 axis in new[] { a.Along, aSide, b.Along, bSide })
            {
                float reach = Mathf.Abs(axis.Dot(a.Along)) * a.HalfLength + Mathf.Abs(axis.Dot(aSide)) * a.HalfDepth
                    + Mathf.Abs(axis.Dot(b.Along)) * b.HalfLength + Mathf.Abs(axis.Dot(bSide)) * b.HalfDepth;
                if (Mathf.Abs(axis.Dot(b.Centre - a.Centre)) > reach - 4.0f)
                {
                    return false;
                }
            }

            return true;
        }

        // ---- Over the roofs ----------------------------------------------

        private static void BuildRooftops(Pieces pieces, TrackPath road, CityFeature f)
        {
            const int step = 31; // samples per building, alley included
            for (int from = f.From; from < f.To - 6; from += step)
            {
                int to = Mathf.Min(from + step - 3, f.To);
                int mid = (from + to) / 2;
                Vector3 along = Flat(road.Points[to] - road.Points[from]);
                var right = new Vector2(-along.Z, along.X);
                var b = new Block { Along = new Vector2(along.X, along.Z), Y0 = 0.0f, Y1 = float.MaxValue };
                Vector2 min = new Vector2(1e9f, 1e9f), max = -min;
                for (int i = from; i <= to; i++)
                {
                    float left = road.HalfWidth(i) + 2.5f;
                    foreach (TrackApron a in road.Aprons)
                    {
                        if (i >= a.From && i <= a.To) left = road.HalfWidth(i) + a.Width + 0.6f;
                    }

                    Vector3 l = Edge(road, i, -1, left, -0.45f), r = Edge(road, i, 1, road.HalfWidth(i) + 1.0f, -0.45f);
                    b.Y1 = Mathf.Min(b.Y1, Mathf.Min(l.Y, r.Y));
                    r = Edge(road, i, 1, road.HalfWidth(i) + f.Setback + 13.0f, 0.0f);
                    foreach (Vector3 q in new[] { l, r })
                    {
                        Vector2 local = b.ToLocal(new Vector2(q.X, q.Z));
                        min = min.Min(local);
                        max = max.Max(local);
                    }
                }

                Vector2 centre = (min + max) * 0.5f;
                b.Centre = b.Along * centre.X + right * centre.Y;
                b.HalfLength = (to - from) * TrackPath.Step * 0.5f;
                b.HalfDepth = (max.Y - min.Y) * 0.5f;
                if (!pieces.Clear(b, road, f.From - 30, f.To + 30))
                {
                    continue;
                }

                pieces.AddTower(b);
                AddRoofTrim(pieces, b, (from / step) % 2 == 0 ? new Color(0.25f, 0.4f, 1.0f) : new Color(0.55f, 0.25f, 1.0f));

                // Roof clutter on the walled side: plant rooms, tanks and masts.
                for (int n = 0; n < 7; n++)
                {
                    int i = road.Wrap(from + 3 + n * (to - from - 6) / 7);
                    float w = pieces.Rand(2.2f, 5.0f), h = pieces.Rand(1.6f, 5.0f), d = pieces.Rand(2.5f, 5.0f);
                    float away = road.HalfWidth(i) + pieces.Rand(6.5f, f.Setback + 9.0f);
                    Vector3 p = road.Points[i] + Flat(road.Rights[i]) * away;
                    Vector3 fwd = Flat(road.Tangents[i]);
                    var basis = new Basis(Flat(road.Rights[i]) * w, Vector3.Up * h, -fwd * d);
                    if (!pieces.Clear(new Block { Centre = new Vector2(p.X, p.Z), Along = Vector2.Right, HalfLength = 3.5f, HalfDepth = 3.5f, Y0 = b.Y1, Y1 = b.Y1 + 13.0f }))
                    {
                        continue; // the other route passes here
                    }

                    pieces.Props.Add(new Transform3D(basis, new Vector3(p.X, b.Y1 + h * 0.5f, p.Z)));
                    pieces.PropColors.Add(new Color(0.20f, 0.21f, 0.32f).Lerp(new Color(0.32f, 0.24f, 0.36f), pieces.Rand(0, 1)));
                    if (n % 3 == 1)
                    {
                        pieces.AddNeon(Box(new Vector3(p.X, b.Y1 + h + 4.0f, p.Z), new Vector3(0.22f, 8.0f, 0.22f)), ArchColor);
                    }
                }
            }
        }

        /// <summary>The paved strip beyond an open edge, with a lit lip where the roof ends.</summary>
        private static void BuildAprons(Pieces pieces, TrackPath road)
        {
            if (road.Aprons.Count == 0)
            {
                return;
            }

            var paving = Begin();
            foreach (TrackApron a in road.Aprons)
            {
                for (int i = a.From; i < a.To; i++)
                {
                    const int lanes = 3;
                    for (int k = 0; k < lanes; k++)
                    {
                        float x0 = a.Width * k / lanes, x1 = a.Width * (k + 1) / lanes;
                        Color c = ((i / 3) + k) % 2 == 0 ? new Color(0.17f, 0.15f, 0.24f) : new Color(0.22f, 0.19f, 0.30f);
                        Strip(paving, TrackBuilder.ApronPoint(road, a, i, x0), TrackBuilder.ApronPoint(road, a, i, x1), TrackBuilder.ApronPoint(road, a, i + 1, x1), TrackBuilder.ApronPoint(road, a, i + 1, x0), c);
                    }

                    Vector3 e0 = TrackBuilder.ApronPoint(road, a, i, a.Width), e1 = TrackBuilder.ApronPoint(road, a, i + 1, a.Width);
                    Vector3 f0 = TrackBuilder.ApronPoint(road, a, i, a.Width - 0.5f), f1 = TrackBuilder.ApronPoint(road, a, i + 1, a.Width - 0.5f);
                    Vector3 up = Vector3.Up * 0.03f, down = Vector3.Down * 1.6f;
                    Strip(paving, f0 + up, e0 + up, e1 + up, f1 + up, BrakeColor * 1.4f);
                    Strip(paving, e0, e0 + down, e1 + down, e1, new Color(0.10f, 0.09f, 0.15f));
                }
            }

            pieces.City.AddChild(new MeshInstance3D { Name = "RoofPaving", Mesh = paving.Commit(), MaterialOverride = Neon(1.0f), CastShadow = Off });
        }

        // ---- Round a tower -----------------------------------------------

        private static void BuildRoundTower(Pieces pieces, TrackPath road, CityFeature f)
        {
            // The centre of the circle the road follows.
            Vector2 P(int i) { Vector3 v = road.Point(i); return new Vector2(v.X, v.Z); }
            Vector2 a = P(f.From + 10), b = P((f.From + f.To) / 2), c = P(f.To - 10);
            float d = 2.0f * (a.X * (b.Y - c.Y) + b.X * (c.Y - a.Y) + c.X * (a.Y - b.Y));
            float a2 = a.LengthSquared(), b2 = b.LengthSquared(), c2 = c.LengthSquared();
            var centre = new Vector2((a2 * (b.Y - c.Y) + b2 * (c.Y - a.Y) + c2 * (a.Y - b.Y)) / d, (a2 * (c.X - b.X) + b2 * (a.X - c.X) + c2 * (b.X - a.X)) / d);
            float top = 0.0f, widest = 0.0f;
            for (int i = f.From; i <= f.To; i++)
            {
                top = Mathf.Max(top, road.Points[i].Y);
                widest = Mathf.Max(widest, road.HalfWidth(i));
            }

            float radius = centre.DistanceTo(b) - widest - f.Setback;
            float height = top + f.Above;
            pieces.Blocks.Add(new Block { Centre = centre, Along = Vector2.Right, HalfLength = radius, HalfDepth = radius, Y0 = 0, Y1 = height });
            ShaderMaterial material = TowerMaterial();
            material.SetShaderParameter("round_radius", radius);
            var cylinder = new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 1.0f, RadialSegments = 48, Rings = 1 };
            Transform3D Disc(float r, float h, float y) { return Box(new Vector3(centre.X, y, centre.Y), new Vector3(r * 2.0f, h, r * 2.0f)); }
            AddMulti(pieces.City, "RoundTower", cylinder, new List<Transform3D> { Disc(radius, height, height * 0.5f) }, new List<Color> { new Color(0.7f, 0.3f, 0) }, material);

            // Halos: lit rings up the tower, closer together toward the top.
            var rings = new List<Transform3D>();
            var ringColors = new List<Color>();
            for (int n = 0; n < 9; n++)
            {
                float y = height * (1.0f - Mathf.Pow(1.0f - (n + 1) / 9.0f, 1.35f)) - 1.0f;
                rings.Add(Disc(radius + 0.7f, 0.9f, y));
                ringColors.Add(n % 2 == 0 ? new Color(0.25f, 0.4f, 1.0f) : ArchColor);
            }

            AddMulti(pieces.City, "Halos", cylinder, rings, ringColors, Neon(1.35f));

            // Arms from the tower to the underside of the road.
            for (int i = f.From; i <= f.To; i += 12)
            {
                Vector3 p = road.Points[i];
                Vector3 inward = new Vector3(centre.X - p.X, 0, centre.Y - p.Z);
                float reach = inward.Length();
                inward /= reach;
                float inner = reach - radius + 1.0f, outer = -road.HalfWidth(i) * 0.6f; // from inside the tower to under the outer lane
                Vector3 mid = p + inward * (inner + outer) * 0.5f + Vector3.Down * 4.2f;
                pieces.Props.Add(new Transform3D(new Basis(inward * (inner - outer), Vector3.Up * 1.8f, inward.Cross(Vector3.Up) * 1.6f), mid));
                pieces.PropColors.Add(new Color(0.18f, 0.18f, 0.28f));
            }
        }

        // ---- Shared bits -------------------------------------------------

        private static Color NeonColor(Pieces pieces)
        {
            // Never amber, red or mint: those mean something on the road.
            var colors = new[] { new Color(1.0f, 0.12f, 0.55f), new Color(0.15f, 0.75f, 1.0f), new Color(0.55f, 0.25f, 1.0f), new Color(0.25f, 0.4f, 1.0f) };
            return colors[pieces.Random.Next(colors.Length)];
        }

        private static void AddRoofTrim(Pieces pieces, Block b, Color color)
        {
            var frame = new Transform3D(new Basis(new Vector3(b.Along.X, 0, b.Along.Y), Vector3.Up, new Vector3(-b.Along.Y, 0, b.Along.X)), new Vector3(b.Centre.X, b.Y1, b.Centre.Y));
            foreach (int s in new[] { -1, 1 })
            {
                pieces.AddNeon(frame * Box(new Vector3(0, 0, s * b.HalfDepth), new Vector3(b.HalfLength * 2.0f + 0.6f, 0.6f, 0.6f)), color);
                pieces.AddNeon(frame * Box(new Vector3(s * b.HalfLength, 0, 0), new Vector3(0.6f, 0.6f, b.HalfDepth * 2.0f + 0.6f)), color);
            }
        }

        /// <summary>True where something other than a pylon holds the road up.</summary>
        private static bool Held(TrackPath path, int i)
        {
            foreach (CityFeature f in path.Features)
            {
                if (f.Kind != CityFeatureKind.Canyon && f.Kind != CityFeatureKind.FoodCourt && i >= f.From - 6 && i <= f.To + 6)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool RoadBelow(TrackPath[] roads, Vector3 p, float reach)
        {
            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Count; i++)
                {
                    Vector3 q = road.Points[i];
                    if (q.Y < p.Y - 5.0f && new Vector2(q.X - p.X, q.Z - p.Z).Length() < reach + road.HalfWidth(i))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Signs for the alternate route: a warning, then one lane sign over each route at the fork, and arrows on the point between them.</summary>
        private static void BuildForkSigns(Node3D city, TrackPath path)
        {
            if (path.Branch == null)
            {
                return;
            }

            AddGantry(city, path, path.Wrap(path.BranchFrom - 105), 8.5f, AlternateColor, "ALTERNATE ROUTE  >", 200);
            int i = path.Wrap(path.SplitMain - 22);
            Transform3D t = path.SpawnTransform(i, 0.0f);
            float half = path.HalfWidth(i) + 0.5f, middle = half - path.Branch.HalfWidth(0) * 2.0f;
            const float height = 8.5f;
            var frame = new Node3D { Transform = t };
            var panel = new Color(0.06f, 0.06f, 0.10f);
            var boxes = new List<Transform3D>
            {
                Box(new Vector3(-half, height * 0.5f, 0), new Vector3(0.5f, height, 0.5f)), Box(new Vector3(half, height * 0.5f, 0), new Vector3(0.5f, height, 0.5f)),
                Box(new Vector3((middle - half) * 0.5f, height + 1.4f, 0), new Vector3(middle + half, 2.8f, 0.2f)), Box(new Vector3((middle + half) * 0.5f, height + 1.4f, 0), new Vector3(half - middle, 2.8f, 0.2f)),
                Box(new Vector3((middle - half) * 0.5f, height, 0), new Vector3(middle + half - 0.4f, 0.25f, 0.5f)), Box(new Vector3((middle + half) * 0.5f, height, 0), new Vector3(half - middle - 0.4f, 0.25f, 0.5f)),
            };
            AddBoxes(frame, "ForkFrame", boxes, new List<Color> { EdgeColor, AlternateColor, panel, panel, EdgeColor, AlternateColor }, Neon(1.5f));
            for (int side = 0; side < 2; side++)
            {
                frame.AddChild(new Label3D
                {
                    Text = side == 0 ? "MAIN" : "ALT  >", FontSize = 230, PixelSize = 0.0085f, OutlineSize = 0, Shaded = false,
                    Modulate = (side == 0 ? EdgeColor : AlternateColor).Lerp(Colors.White, 0.2f),
                    Position = new Vector3(side == 0 ? (middle - half) * 0.5f : (middle + half) * 0.5f, height + 1.4f, 0.15f),
                });
            }

            city.AddChild(frame);
        }

        private const int BarrierEase = 12; // samples over which a barrier rises beside a fork or join

        /// <summary>How much of the barrier stands at sample i: 0 where the wall between two routes begins or ends, 1 a little further on.</summary>
        private static float BarrierShare(TrackPath main, TrackPath path, int side, int i)
        {
            foreach (TrackLedge ledge in path.Ledges)
            {
                // It sinks away at both edges of a jump too.
                int off = i <= ledge.Lip ? ledge.Lip - i : i - ledge.Land;
                if (off < BarrierEase)
                {
                    return Mathf.SmoothStep(0.0f, 1.0f, off / (float)BarrierEase);
                }
            }

            if (main.Branch == null || side != (path == main ? 1 : -1))
            {
                return 1.0f; // only the main road's right wall and the branch's left wall stand between the routes
            }

            int from = path == main ? main.SplitMain : main.SplitBranch, to = path == main ? main.MeetMain : main.MeetBranch;
            if (i < from || i > to)
            {
                return 1.0f;
            }

            return Mathf.SmoothStep(0.0f, 1.0f, Mathf.Min(i - from, to - i) / (float)BarrierEase);
        }

        /// <summary>
        /// The island between the two routes at the fork and at the join: a wedge
        /// whose kerbs carry on from the walls either side to a point, and a lid
        /// over the narrow gap behind it. The fork's point is taller and red, so
        /// it is the first thing you see if you haven't picked a side.
        /// </summary>
        private static void BuildIslands(Node3D city, TrackPath path)
        {
            if (path.Branch == null)
            {
                return;
            }

            TrackPath branch = path.Branch;
            var solid = Begin();
            var lit = Begin();
            var spill = Begin();
            for (int end = 0; end < 2; end++)
            {
                bool fork = end == 0;
                (Vector3 tip, Vector3 main, Vector3 side, Vector3 up, float _) = path.Nose(fork);
                int m = fork ? path.SplitMain : path.MeetMain, k = fork ? path.SplitBranch : path.MeetBranch, on = fork ? 1 : -1;
                float tall = fork ? 2.4f : KerbHeight; // at the point; both faces come down to the kerb where the walls start
                for (int face = 0; face < 2; face++)
                {
                    Vector3 to = face == 0 ? main : side;
                    Vector3 toUp = face == 0 ? path.Ups[m] : branch.Ups[k];
                    Vector3 onto = face == 0 ? -path.Rights[m] : branch.Rights[k]; // toward the lane this face looks at
                    Color color = fork ? BrakeColor : (face == 0 ? EdgeColor : AlternateColor);
                    Strip(solid, tip, to, to + toUp * KerbHeight, tip + up * tall, new Color(0.20f, 0.20f, 0.29f));
                    Strip(lit, tip + up * tall, to + toUp * KerbHeight, to + toUp * (KerbHeight + 0.32f), tip + up * (tall + 0.32f), color);
                    Vector3 lift = up * 0.05f;
                    Strip(lit, tip + lift, to + lift, to + onto * 0.5f + lift, tip + onto * 0.08f + lift, color);
                    Fade(spill, tip + lift, to + onto * 0.5f + lift, tip + onto * 0.6f + lift, to + onto * 1.6f + lift, new Color(color, 0.62f), new Color(color, 0.24f), 0.2f);
                    Fade(spill, tip + onto * 0.6f + lift, to + onto * 1.6f + lift, tip + onto * 1.5f + lift, to + onto * 5.5f + lift, new Color(color, 0.24f), new Color(color, 0.0f), 0.2f);
                }

                // The lid, back from the wedge until the routes are well apart.
                Strip(solid, tip + up * tall, main + path.Ups[m] * KerbHeight, side + branch.Ups[k] * KerbHeight, tip + up * tall, new Color(0.15f, 0.14f, 0.22f));
                Vector3 a = main + path.Ups[m] * KerbHeight, b = side + branch.Ups[k] * KerbHeight;
                for (int n = 1; n <= 30; n++)
                {
                    Vector3 a1 = Edge(path, path.Wrap(m + on * n), 1, path.HalfWidth(m + on * n), KerbHeight), b1 = Edge(branch, branch.Wrap(k + on * n), -1, branch.HalfWidth(k + on * n), KerbHeight);
                    bool last = a1.DistanceTo(b1) > 6.0f || Mathf.Abs(a1.Y - b1.Y) > 1.3f || n == 30;
                    Strip(solid, a, a1, b1, b, (n / 2) % 2 == 0 ? new Color(0.15f, 0.14f, 0.22f) : new Color(0.24f, 0.22f, 0.34f));
                    a = a1;
                    b = b1;
                    if (last)
                    {
                        Strip(solid, a, b, b + Vector3.Down * 3.4f, a + Vector3.Down * 3.4f, new Color(0.11f, 0.10f, 0.16f));
                        break;
                    }
                }
            }

            StandardMaterial3D see = Neon(1.0f);
            see.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
            see.BlendMode = BaseMaterial3D.BlendModeEnum.Add;
            city.AddChild(new MeshInstance3D { Name = "Islands", Mesh = solid.Commit(), MaterialOverride = Neon(1.0f), CastShadow = Off });
            city.AddChild(new MeshInstance3D { Name = "IslandLights", Mesh = lit.Commit(), MaterialOverride = Neon(1.75f), CastShadow = Off });
            city.AddChild(new MeshInstance3D { Name = "IslandSpill", Mesh = spill.Commit(), MaterialOverride = see, CastShadow = Off });
        }

        /// <summary>Boxes with a little shading by which way each face points, for roof clutter and brackets.</summary>
        private static Material PropMaterial()
        {
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, shadows_disabled;
" + Daylight + @"
varying vec3 face;
varying vec3 tint;
void vertex() { face = NORMAL; tint = COLOR.rgb; }
void fragment() {
    float light = face.y > 0.5 ? 1.0 : (abs(face.x) > 0.5 ? 0.62 : 0.42);
    ALBEDO = pow(tint, vec3(2.2)) * light * 1.6 + by_day(vec3(0.05) + pow(tint, vec3(2.2)) * 2.5, normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz));
}" } };
        }

        /// <summary>
        /// Inside walls. Style 0 is a street of lit shop fronts with a second
        /// storey over them; style 1 a parking garage with pillars and strip
        /// lights. All worked out from distance and height, so no textures.
        /// </summary>
        private static Material LiningMaterial(int style)
        {
            string body = style == 0 ? @"
    float bay = 9.0;
    float n = floor(UV.x / bay);
    float x = fract(UV.x / bay) * bay;
    float y = UV.y;
    vec3 tone = palette(hash(vec2(n, kind < 0.2 ? 3.0 : 11.0)));
    if (kind > 0.9) {
        c = mix(vec3(0.030, 0.026, 0.045), vec3(0.055, 0.045, 0.08), step(0.5, fract(UV.x / 3.0)));
        c += tone * 0.10 * smoothstep(0.0, 4.0, UV.y);
    } else if (kind > 0.6) {
        c = vec3(0.014, 0.012, 0.026);
        float bar = box(x, 4.0, 5.0, aa.x);
        c += vec3(0.62, 0.78, 1.0) * bar * 1.15 * step(abs(UV.y), 9.0);
        c += vec3(1.0, 0.12, 0.5) * box(abs(UV.y), 10.0, 10.5, aa.y) * 1.2;
    } else {
        float shade = 0.55 + 0.45 * hash(vec2(n, 5.0));
        c = vec3(0.020, 0.017, 0.034);
        float glass = box(x, 0.9, 8.1, aa.x) * box(y, 0.8, 4.3, aa.y);
        // Lit from the top, with window bars and the dark shapes of what's on show.
        float col = floor(UV.x / 0.6);
        float goods = 0.9 + 1.7 * hash(vec2(col, 61.0)) * step(0.3, hash(vec2(col, 17.0)));
        float shelf = mix(0.30, 1.0, smoothstep(0.8, 4.3, y)) * mix(1.0, 0.22, (1.0 - smoothstep(goods - aa.y, goods + aa.y, y)));
        shelf *= 1.0 - 0.8 * box(fract(x / 2.4) * 2.4, 0.0, 0.14, aa.x);
        shelf = mix(shelf, 0.55, clamp(aa.x * 1.2 - 0.2, 0.0, 1.0));
        c += tone * glass * shelf * shade * 0.75;
        c += tone * box(x, 1.4, 7.6, aa.x) * box(y, 4.9, 5.9, aa.y) * 1.35 * step(0.25, hash(vec2(n, 23.0)));
        c += vec3(0.25, 0.4, 1.0) * box(y, 6.9, 7.15, aa.y) * 1.2;
        float up = floor((y - 7.8) / 3.0);
        float room = step(0.35, hash(vec2(floor(UV.x / 3.0), up + 40.0)));
        float window = box(fract(UV.x / 3.0) * 3.0, 0.4, 2.6, aa.x) * box(fract((y - 7.8) / 3.0) * 3.0, 0.7, 2.4, aa.y);
        c += vec3(1.0, 0.70, 0.42) * room * window * 0.30 * step(7.8, y);
    }" : @"
    float bay = 8.0;
    float x = fract(UV.x / bay) * bay;
    float y = UV.y;
    vec3 mint = vec3(0.10, 1.0, 0.45);
    if (kind > 0.9) {
        c = vec3(0.035, 0.04, 0.045);
    } else if (kind > 0.6) {
        c = vec3(0.022, 0.026, 0.032);
        c += vec3(0.75, 1.0, 0.92) * box(x, 3.6, 4.4, aa.x) * step(abs(UV.y), 5.0) * 1.25;
        c += vec3(0.03, 0.045, 0.045) * smoothstep(3.0, 0.0, abs(x - 4.0));
    } else {
        float glow = smoothstep(4.0, 0.0, abs(x - 4.0)) * smoothstep(-2.0, 9.0, y);
        c = vec3(0.055, 0.066, 0.078) + vec3(0.14, 0.19, 0.18) * glow;
        c = mix(c, vec3(0.15, 0.165, 0.18), box(x, 0.0, 0.9, aa.x));
        c += mint * box(y, 1.5, 1.95, aa.y) * 0.9;
        float stripe = step(0.5, fract((UV.x + y * 1.2) / 1.6));
        c = mix(c, mix(vec3(0.02), mint * 0.32, stripe), box(x, 0.0, 0.9, aa.x) * box(y, 2.2, 4.6, aa.y));
    }";
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
varying float kind;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float box(float v, float a, float b, float soft) { return smoothstep(a - soft, a + soft, v) * (1.0 - smoothstep(b - soft, b + soft, v)); }
vec3 palette(float h) {
    if (h < 0.22) return vec3(1.0, 0.16, 0.50);
    if (h < 0.45) return vec3(0.18, 0.65, 1.0);
    if (h < 0.65) return vec3(0.52, 0.24, 1.0);
    if (h < 0.85) return vec3(1.0, 0.78, 0.55);
    return vec3(0.75, 0.88, 1.0);
}
void vertex() { kind = COLOR.r; }
void fragment() {
    vec2 aa = clamp(fwidth(UV) * 0.7, vec2(0.01), vec2(3.0));
    vec3 c = vec3(0.0);
" + body + @"
    ALBEDO = c;
}" } };
        }
    }
}
