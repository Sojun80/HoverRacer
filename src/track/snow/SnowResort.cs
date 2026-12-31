using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The ski resort on the hill inside the lap: groomed runs down its three sides with skiers and
    /// chairlifts, the grand hotel over the village, a ski jump by the hairpins, lodges, an ice rink and
    /// chalets up the slopes. Places are metres on the map (x, z), so if the road moves, look at them again.
    /// </summary>
    public partial class SnowProps
    {
        private static readonly Color Dark = new Color(0.22f, 0.14f, 0.09f), Red = new Color(0.85f, 0.16f, 0.14f), Blue = new Color(0.10f, 0.42f, 0.82f);
        private int _runs;

        private void Resort(SurfaceTool glass, List<Vector3> faces)
        {
            _crowd.Define("Hotel", AlpineHouses.Hotel(true), AlpineHouses.Hotel(false), Crafted, 330.0f, 0.0f, 1.0f);
            _crowd.Define("Lodge", AlpineHouses.Lodge(true), AlpineHouses.Lodge(false), Crafted, 190.0f, 900.0f, 1.0f);
            _crowd.Define("LiftHouse", AlpineHouses.LiftHouse(true), AlpineHouses.LiftHouse(false), Crafted, 150.0f, 900.0f, 1.0f);
            _crowd.Define("Gate", WinterThings.Gate(true), WinterThings.Gate(false), Crafted, 60.0f, 400.0f, 60.0f, false, 0.5f);
            _crowd.Define("Parasol", WinterThings.Parasol(true), WinterThings.Parasol(false), Crafted, 80.0f, 300.0f, 30.0f);
            _crowd.Define("SkiRack", WinterThings.SkiRack(true), WinterThings.SkiRack(false), Crafted, 80.0f, 260.0f, 30.0f, false);
            _crowd.Define("SnowCat", WinterThings.SnowCat(true), WinterThings.SnowCat(false), Crafted, 120.0f, 450.0f, 1.0f);

            // Down to the village, down to the home bend, and down to the lake.
            var village = Run(new[] { new Vector2(276, -212), new Vector2(236, -226), new Vector2(185, -205), new Vector2(135, -214), new Vector2(88, -190) }, 17.0f, 16, Blue);
            var home = Run(new[] { new Vector2(306, -190), new Vector2(322, -140), new Vector2(300, -85), new Vector2(312, -35), new Vector2(296, 12) }, 16.0f, 14, Red);
            var lake = Run(new[] { new Vector2(352, -232), new Vector2(420, -240), new Vector2(470, -228), new Vector2(505, -195), new Vector2(548, -178), new Vector2(565, -134) }, 15.0f, 12, new Color(0.10f, 0.10f, 0.12f));
            Lift("VillageLift", new Vector2(98, -244), new Vector2(270, -256), 7, 24);
            Lift("HomeLift", new Vector2(346, 8), new Vector2(338, -192), 7, 26);
            Lift("LakeLift", new Vector2(590, -156), new Vector2(362, -266), 8, 30);

            // Village side: the hotel looks down the start straight over the chalets.
            Transform3D hotel = Stand("Hotel", 100, -58, new Vector2(-1, 0), 27.0f, new Vector3(52, 24, 17));
            _parent.AddChild(new Label3D { Name = "HotelName", Text = "HOTEL ICEFALL", FontSize = 128, PixelSize = 0.0115f, OutlineSize = 0, Shaded = false, Modulate = new Color(1.0f, 0.86f, 0.55f), Transform = hotel * new Transform3D(Basis.Identity, new Vector3(0.0f, 19.2f, 10.15f)), VisibilityRangeEnd = 420.0f });
            Terrace(82, -152, new Vector2(1, -0.4f), 5);
            // On the hilltop, where the lifts come out.
            Terrace(312, -268, new Vector2(-0.3f, 1), 4);
            // Home bend side, with the rink.
            Terrace(262, 4, new Vector2(0.9f, -0.5f), 5);
            Rink(new Vector2(228, 22), 15.0f);
            AddFence(Points((206, 47), (222, 49), (240, 50), (260, 50), (280, 49), (300, 49), (320, 49), (340, 48), (358, 46), (372, 42)), glass, faces);
            // Lake side.
            Terrace(530, -108, new Vector2(0.5f, -1), 4);
            AddFence(Points((500, -72), (516, -78), (532, -84), (548, -90), (564, -96), (580, -102), (594, -110)), glass, faces);

            SkiJump(new Vector2(252, -352), new Vector2(-1, 0.10f), 34.0f, 58.0f);
            Chalets();
            foreach (var (x, z, turn) in new[] { (205f, -190f, 0.4f), (326f, -100f, 2.6f), (490f, -214f, 1.9f) })
            {
                _crowd.Add("SnowCat", new Transform3D(new Basis(Vector3.Up, turn), Ground(new Vector2(x, z)) + Vector3.Up * 0.1f), Colors.White);
            }

            foreach (List<Vector3> run in new[] { village, home, lake })
            {
                // People waiting and watching where the run comes out.
                Vector3 end = run[^1];
                for (int n = 0; n < 16; n++)
                {
                    var p = new Vector2(end.X, end.Z) + Vector2.FromAngle(_resort.Randf() * Mathf.Tau) * _resort.RandfRange(4.0f, 15.0f);
                    Person(new Transform3D(new Basis(Vector3.Up, _resort.Randf() * Mathf.Tau), Ground(p) + Vector3.Up * 0.1f), Coat());
                }
            }
        }

        // Its own dice, so the village and stadium stay as they were.
        private readonly RandomNumberGenerator _resort = new RandomNumberGenerator { Seed = 412 };

        private Color Coat() => new[] { new Color(0.95f, 0.18f, 0.15f), Blue, new Color(1.0f, 0.78f, 0.12f), new Color(0.15f, 0.72f, 0.42f), new Color(0.75f, 0.25f, 0.75f) }[_resort.RandiRange(0, 4)];

        private List<Vector3> Points(params (float X, float Z)[] at)
        {
            var list = new List<Vector3>();
            foreach (var p in at) list.Add(Ground(new Vector2(p.X, p.Z)));
            return list;
        }

        private Transform3D Facing(Vector2 at, Vector2 way, float size = 1.0f)
        {
            Vector3 z = new Vector3(way.X, 0.0f, way.Y).Normalized();
            return new Transform3D(new Basis(Vector3.Up.Cross(z) * size, Vector3.Up * size, z * size), Ground(at));
        }

        /// <summary>A building with its lights: solid, and with room kept round it. Returns where it stands.</summary>
        private Transform3D Stand(string kind, float x, float z, Vector2 way, float room, Vector3 solid, float size = 1.0f)
        {
            var at = new Vector2(x, z);
            Transform3D t = Facing(at, way, size);
            // Stands on the highest ground under it; the walls go down far enough to meet the rest.
            for (int k = 0; k < 8; k++)
            {
                Vector3 p = t * (new Vector3(Mathf.Cos(k * 0.785f) * solid.X, 0.0f, Mathf.Sin(k * 0.785f) * solid.Z) * 0.42f);
                t.Origin = new Vector3(t.Origin.X, Mathf.Max(t.Origin.Y, _land.Height(p.X, p.Z) - 0.3f), t.Origin.Z);
            }

            _crowd.Add(kind == "Chalet" ? ChaletAt(t.Origin) : kind, t, Shutters(t.Origin), Dice(t.Origin, 3));
            Bank(t, solid.X, solid.Z, kind == "Lodge");
            _solid.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = (solid + Vector3.Up * 8.0f) * size }, Transform = new Transform3D(t.Basis.Orthonormalized(), t.Origin + Vector3.Up * (solid.Y * 0.5f - 4.0f) * size) });
            _taken.Add((at, room));
            return t;
        }

        // ---- The runs ------------------------------------------------------------

        /// <summary>A groomed run through these points from the top down, with poles along both sides, a start gate and skiers. Returns its middle line.</summary>
        private List<Vector3> Run(Vector2[] through, float half, int skiers, Color poles)
        {
            var middle = new List<Vector3>();
            Vector2 At(int k) => through[Mathf.Clamp(k, 0, through.Length - 1)];
            for (int k = 0; k < through.Length - 1; k++)
            {
                int parts = Mathf.CeilToInt(At(k).DistanceTo(At(k + 1)) / 3.0f);
                for (int n = 0; n < parts; n++) middle.Add(Ground(At(k).CubicInterpolate(At(k + 1), At(k - 1), At(k + 2), n / (float)parts)));
            }

            middle.Add(Ground(through[^1]));
            var st = CoastKit.Begin();
            const int across = 10;
            Vector3 Side(int k) { Vector3 d = CoastKit.Flat(middle[Mathf.Min(k + 1, middle.Count - 1)] - middle[Mathf.Max(k - 1, 0)]); return new Vector3(-d.Z, 0.0f, d.X); }
            float Half(int k) => half * Mathf.Min(1.0f, 0.55f + Mathf.Min(k, middle.Count - 1 - k) * 0.09f);
            void Point(int k, int j)
            {
                float f = j / (float)across * 2.0f - 1.0f;
                Vector3 p = middle[k] + Side(k) * Half(k) * f;
                float edge = Mathf.Abs(f) > 0.99f ? -0.35f : 0.22f; // the edges dip under the loose snow
                st.SetNormal(_land.Normal(p.X, p.Z));
                st.SetUV(new Vector2(f * Half(k), k * 3.0f));
                st.AddVertex(new Vector3(p.X, _land.Height(p.X, p.Z) + edge, p.Z));
            }

            for (int k = 0; k < middle.Count - 1; k++)
            {
                for (int j = 0; j < across; j++)
                {
                    Point(k, j); Point(k + 1, j); Point(k + 1, j + 1);
                    Point(k, j); Point(k + 1, j + 1); Point(k, j + 1);
                }
            }

            CoastKit.Show(_parent, "Run" + _runs++, st, SnowScenery.GroomedMaterial());
            for (int k = 0; k < middle.Count; k += 3)
            {
                _taken.Add((new Vector2(middle[k].X, middle[k].Z), half + 2.0f));
                if (k % 9 != 0) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 p = middle[k] + Side(k) * side * Half(k);
                    _crowd.Add("Gate", new Transform3D(new Basis(Vector3.Up, _resort.Randf() * 6.0f), OnLand(p)), poles);
                }
            }

            _parent.AddChild(Skiers.Build(middle, half, skiers, _land, 40 + _runs));
            return middle;
        }

        private Vector3 OnLand(Vector3 p) => new Vector3(p.X, _land.Height(p.X, p.Z), p.Z);

        private void Lift(string name, Vector2 foot, Vector2 top, int towers, int chairs)
        {
            Vector2 way = (top - foot).Normalized();
            _parent.AddChild(Ropeway.Build(name, _land, Ground(foot), Ground(top), towers, 9.5f, 4.4f, Blue, WinterThings.Chair, chairs, 3.2f));
            Stand("LiftHouse", foot.X - way.X * 3.0f, foot.Y - way.Y * 3.0f, way, 9.0f, new Vector3(9, 8, 10));
            Stand("LiftHouse", top.X + way.X * 3.0f, top.Y + way.Y * 3.0f, -way, 9.0f, new Vector3(9, 8, 10));
            for (float d = 8.0f; d < foot.DistanceTo(top); d += 8.0f)
            {
                Vector2 p = foot + way * d;
                _taken.Add((p, 4.5f));
            }
        }

        // ---- Round the lodges --------------------------------------------------

        /// <summary>A lodge with tables under parasols out in front, ski racks and a few guests.</summary>
        private void Terrace(float x, float z, Vector2 way, int wide)
        {
            Stand("Lodge", x, z, way, 17.0f, new Vector3(24, 8, 12));
            Transform3D t = Facing(new Vector2(x, z), way);
            _taken.Add((new Vector2(x, z) + way.Normalized() * 15.0f, 12.0f));
            for (int k = 0; k < wide; k++)
            {
                for (int row = 0; row < 2; row++)
                {
                    Vector3 p = OnLand(t * new Vector3((k - (wide - 1) * 0.5f) * 4.6f, 0.0f, 11.0f + row * 5.0f));
                    _crowd.Add("Parasol", new Transform3D(Basis.Identity, p), Coat());
                    for (int n = 0; n < 3; n++)
                    {
                        if (_resort.Randf() < 0.4f) continue;
                        Vector3 q = OnLand(p + Vector3.Right.Rotated(Vector3.Up, n * 2.1f + k) * 1.7f);
                        Person(new Transform3D(new Basis(Vector3.Up, _resort.Randf() * Mathf.Tau), q), Coat());
                    }
                }
            }

            for (int k = -1; k <= 1; k += 2) _crowd.Add("SkiRack", new Transform3D(t.Basis, OnLand(t * new Vector3(k * 14.5f, 0.0f, 8.0f))), Colors.White);
        }

        /// <summary>A round ice rink with a low blue and white wall, lamps and people skating round.</summary>
        private void Rink(Vector2 at, float radius)
        {
            float level = -1e9f;
            for (int k = 0; k < 16; k++) { Vector2 p = at + Vector2.FromAngle(k * Mathf.Tau / 16.0f) * radius; level = Mathf.Max(level, _land.Height(p.X, p.Y)); }
            level += 0.15f;
            Vector3 P(int k, float r, float y) { Vector2 p = at + Vector2.FromAngle(k * Mathf.Tau / 32.0f) * r; return new Vector3(p.X, level + y, p.Y); }
            SurfaceTool ice = SnowScenery.BeginIce(), wall = CoastKit.Begin();
            var solid = new List<Vector3>();
            for (int k = 0; k < 32; k++)
            {
                Vector3 centre = new Vector3(at.X, level, at.Y);
                SnowScenery.IceQuad(ice, centre, P(k, radius, 0), P(k + 1, radius, 0), centre, Vector3.Up, k, 0.0f, 0.35f);
                Color c = k % 2 == 0 ? Blue : White;
                CoastKit.Quad(wall, P(k, radius, -6), P(k, radius, 1.1f), P(k + 1, radius, 1.1f), P(k + 1, radius, -6), c);
                CoastKit.Quad(wall, P(k, radius + 0.3f, -6), P(k, radius + 0.3f, 1.1f), P(k + 1, radius + 0.3f, 1.1f), P(k + 1, radius + 0.3f, -6), c);
                CoastKit.Quad(wall, P(k, radius, 1.1f), P(k, radius + 0.3f, 1.1f), P(k + 1, radius + 0.3f, 1.1f), P(k + 1, radius, 1.1f), White);
                SnowScenery.AddFace(solid, P(k, radius + 0.3f, -6), P(k, radius + 0.3f, 2.8f), P(k + 1, radius + 0.3f, 2.8f), P(k + 1, radius + 0.3f, -6));
            }

            CoastKit.Show(_parent, "Rink", ice, SnowScenery.IceMaterial(false));
            CoastKit.Show(_parent, "RinkWall", wall, CoastKit.Paint(), true);
            SnowScenery.AddBody(_parent, "RinkBody", solid, TrackBuilder.WallLayer, null, 0.05f);
            for (int k = 0; k < 18; k++)
            {
                float a = _resort.Randf() * Mathf.Tau, r = _resort.RandfRange(3.0f, radius - 2.0f);
                Person(new Transform3D(new Basis(Vector3.Up, -a), new Vector3(at.X + Mathf.Cos(a) * r, level, at.Y + Mathf.Sin(a) * r)), Coat());
            }

            for (int k = 0; k < 8; k++) _crowd.Add("Flag", new Transform3D(new Basis(Vector3.Up, k), P(k * 4, radius + 1.5f, 0.0f)), Coat());
            _taken.Add((at, radius + 5.0f));
        }

        /// <summary>Chalets climbing the slope behind the village and on the shelf over the Bobsled run.</summary>
        private void Chalets()
        {
            foreach (var (x, z, wx, wz) in new[]
            {
                (-86f, -330f, 1f, 0.3f), (-104f, -262f, 1f, 0f), (-84f, -214f, 1f, 0.2f), (-108f, -150f, 1f, -0.1f), (-88f, -96f, 1f, 0.1f), (-112f, -44f, 1f, 0f), (-90f, 12f, 1f, -0.2f), (-106f, 70f, 1f, 0f), (-88f, 128f, 1f, 0.2f),
                (128f, 4f, -0.6f, 0.8f), (150f, 34f, 0f, 1f), (160f, -20f, -0.4f, 0.9f), (128f, -118f, -1f, 0f), (148f, -86f, -1f, 0.2f),
                (408f, 10f, 0.3f, 1f), (432f, -22f, 0.8f, 0.6f), (396f, -34f, 0.2f, 1f),
                (548f, -458f, 0.2f, -1f), (520f, -434f, -0.2f, -1f), (580f, -440f, 0.4f, -1f), (478f, -430f, -0.5f, -1f), (612f, -468f, 0.5f, -1f),
            })
            {
                float size = _resort.RandfRange(0.9f, 1.2f);
                Stand("Chalet", x, z, new Vector2(wx, wz), 11.0f * size, new Vector3(11, 9, 9), size);
            }
        }

        // ---- The ski jump ----------------------------------------------------------

        /// <summary>A jumping hill: a tower, the run-in on trestles, the lip, and a groomed landing slope with a judges' tower.</summary>
        private void SkiJump(Vector2 top, Vector2 way, float tall, float run)
        {
            way = way.Normalized();
            Vector3 along = new Vector3(way.X, 0.0f, way.Y), side = new Vector3(-way.Y, 0.0f, way.X), head = Ground(top);
            Vector2 lip = top + way * run;
            float lipY = _land.Height(lip.X, lip.Y) + 5.0f, headY = head.Y + tall;
            var s = new Shape();
            const int parts = 14;
            const float wide = 3.4f;
            Vector3 P(int k, float right, float up)
            {
                // Steep off the tower, flat at the lip.
                float f = k / (float)parts, y = Mathf.Lerp(headY, lipY, 1.0f - Mathf.Pow(1.0f - f, 1.9f));
                Vector3 p = head + along * (run * f) + side * right;
                return new Vector3(p.X, y + up, p.Z);
            }

            var steel = new Color(0.78f, 0.82f, 0.88f);
            for (int k = 0; k < parts; k++)
            {
                s.Quad(P(k, -wide, 0), P(k, wide, 0), P(k + 1, wide, 0), P(k + 1, -wide, 0), White);
                s.Quad(P(k + 1, -wide, -0.9f), P(k + 1, wide, -0.9f), P(k, wide, -0.9f), P(k, -wide, -0.9f), Dark);
                foreach (float e in new[] { -wide, wide })
                {
                    s.Quad(P(k, e, -0.9f), P(k, e, 1.0f), P(k + 1, e, 1.0f), P(k + 1, e, -0.9f), k % 2 == 0 ? Red : White);
                    if (k % 2 == 1) continue;
                    Vector3 up = P(k, e * 0.85f, -0.9f), foot = OnLand(up) + Vector3.Down * 2.0f;
                    if (up.Y - foot.Y < 3.0f) continue;
                    s.Bar(foot, up, 0.55f, steel);
                    Vector3 next = P(Mathf.Min(k + 2, parts), e * 0.85f, -0.9f);
                    s.Bar(foot + Vector3.Up * 2.5f, next, 0.28f, steel);
                }

                if (k % 2 == 0) s.Bar(P(k, -wide * 0.85f, -1.4f), P(k, wide * 0.85f, -1.4f), 0.35f, steel);
            }

            // The tower and the start house on it, and the judges beside the lip.
            Basis turn = new Basis(side, Vector3.Up, side.Cross(Vector3.Up));
            s.At = new Transform3D(turn, head);
            s.Frustum(new Vector3(0, -6.0f, 5.0f), 8.0f, 6.0f, 5.5f, 4.5f, tall + 6.0f, Vector3.Zero, steel);
            s.Box(new Vector3(0, tall + 3.0f, 4.5f), new Vector3(11.0f, 6.0f, 8.0f), Red);
            s.Box(new Vector3(0, tall + 3.4f, 4.5f), new Vector3(11.1f, 1.8f, 8.1f), new Color(0.16f, 0.26f, 0.36f));
            s.Box(new Vector3(0, tall + 6.4f, 4.5f), new Vector3(12.2f, 0.9f, 9.2f), White);
            Vector3 judges = Ground(lip + way * 16.0f + new Vector2(side.X, side.Z) * 21.0f);
            s.At = new Transform3D(turn, judges);
            s.Box(new Vector3(0, 6.0f, 0), new Vector3(5.0f, 20.0f, 7.0f), new Color(0.52f, 0.36f, 0.23f));
            s.Box(new Vector3(0, 13.2f, 0), new Vector3(5.6f, 2.0f, 7.6f), new Color(0.16f, 0.26f, 0.36f));
            s.Box(new Vector3(0, 16.4f, 0), new Vector3(6.4f, 0.9f, 8.4f), White);
            s.At = Transform3D.Identity;
            _parent.AddChild(new MeshInstance3D { Name = "SkiJump", Mesh = s.Done(), MaterialOverride = CoastKit.Paint() });
            _solid.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(9, 30, 9) }, Transform = new Transform3D(turn, head + Vector3.Up * 10.0f) });
            _solid.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(6, 24, 8) }, Transform = new Transform3D(turn, judges + Vector3.Up * 8.0f) });
            _taken.Add((new Vector2(judges.X, judges.Z), 7.0f));
            for (float d = 0.0f; d < run; d += 6.0f) _taken.Add((top + way * d, 9.0f));
            Run(new[] { lip + way * 5.0f, lip + way * 28.0f, lip + way * 54.0f, lip + way * 76.0f }, 11.0f, 3, Red);
        }

        /// <summary>From the village up over the hairpins to the ridge.</summary>
        private static Ropeway CableCar(TrackPath path, SnowTerrain land)
        {
            SnowMarks s = path.Snowfields;
            int low = path.Wrap(s.Village.To - 40);
            Vector3 a = path.Points[low] - CoastKit.Flat(path.Rights[low]) * 62.0f, b = path.Points[s.Lip - 70] - CoastKit.Flat(path.Rights[s.Lip - 70]) * 48.0f;
            return Ropeway.Build("CableCar", land, a, b, 6, 24.0f, 6.0f, Red, WinterThings.Cabin, 12, 5.0f);
        }
    }
}
