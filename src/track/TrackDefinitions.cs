using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The tracks, as segment lists. Distances are metres; arcs are (radius,
    /// degrees) with negative degrees turning left. Height and Bank keyframes are
    /// distances along the path from where the builder starts.
    /// </summary>
    public static partial class TrackDefinitions
    {
        /// <summary>
        /// Short NASCAR-style oval: two 250 m straights and two banked 180° turns
        /// of 75 m radius, run anticlockwise (left turns). About 970 m a lap.
        /// </summary>
        public static TrackPath Oval()
        {
            const float straight = 250.0f;
            const float radius = 75.0f;
            const float bank = 18.0f;
            float turn = Mathf.Pi * radius;
            var b = new TrackPathBuilder(new Vector2(0.0f, 0.0f), 0.0f)
                .Straight(straight * 0.5f)
                .Arc(radius, -180.0f)
                .Straight(straight)
                .Arc(radius, -180.0f)
                .Straight(straight * 0.5f);

            float t1 = straight * 0.5f;
            float t2 = t1 + turn + straight;
            const float ease = 40.0f;
            b.Bank(0.0f, 0.0f)
                .Bank(t1 - ease, 0.0f).Bank(t1 + ease, bank).Bank(t1 + turn - ease, bank).Bank(t1 + turn + ease, 0.0f)
                .Bank(t2 - ease, 0.0f).Bank(t2 + ease, bank).Bank(t2 + turn - ease, bank).Bank(t2 + turn + ease, 0.0f)
                .Bank(t2 + turn + straight, 0.0f);
            return b.Build("Oval", 24.0f, 0.0f, 4);
        }

        /// <summary>
        /// Figure 8, about 1.5 km. The north end is a tight hairpin (26 m radius,
        /// a 150° turn between two long straights that close in toward it); the
        /// south end is one smooth, wide 270° sweeper (100 m radius). At the
        /// crossing the south-to-north leg jumps over the other one, and the road
        /// runs dead straight for 100 m after the crossing so a fast jump lands
        /// on road that is still pointing the way you flew.
        /// </summary>
        public static TrackPath Figure8()
        {
            const float hairpin = 26.0f;
            const float hairpinTurn = 150.0f;           // near-180: the straights close in at 15° each
            const float bendRadius = 60.0f;
            const float bendTurn = (270.0f - hairpinTurn) / 2.0f; // 60° each side
            const float leg = 100.0f;                   // straight after (and before) the crossing
            const float sweep = 100.0f;

            // Length of the north straights that brings the hairpin back onto the
            // centre line, so the north lobe is symmetric and the track closes.
            float phi = Mathf.DegToRad(45.0f - bendTurn); // heading of the north straights
            float c45 = Mathf.Cos(Mathf.Pi / 4.0f);
            float offset = leg * Mathf.Sin(Mathf.Pi / 4.0f) + bendRadius * (Mathf.Cos(phi) - c45) - hairpin * Mathf.Cos(phi);
            float northStraight = offset / Mathf.Sin(-phi);

            // Start at the crossing heading north-east (45°).
            var b = new TrackPathBuilder(new Vector2(0.0f, 0.0f), 45.0f)
                .Straight(leg)
                .Arc(bendRadius, -bendTurn)
                .Straight(northStraight)
                .Arc(hairpin, -hairpinTurn)
                .Straight(northStraight)
                .Arc(bendRadius, -bendTurn)
                .Straight(leg)
                .Straight(sweep)
                .Arc(sweep, 270.0f)
                .Straight(sweep);

            float bendLength = bendRadius * Mathf.DegToRad(bendTurn);
            float hairpinStart = leg + bendLength + northStraight;
            float hairpinLength = hairpin * Mathf.DegToRad(hairpinTurn);
            float sweepStart = 2.0f * (leg + bendLength + northStraight) + hairpinLength + sweep;
            float sweepLength = sweep * 1.5f * Mathf.Pi;

            // Jump at the crossing (distance 0): a 10° ramp up to a 7.4 m lip, a
            // 26 m gap over the other road, then a long gentle landing ramp. You
            // need about 140 km/h to clear it; come up short and you drop onto
            // the lower road and get put back at the last checkpoint.
            b.Height(-95.0f, 0.0f).Height(-55.0f, 0.4f).Height(-13.0f, 7.4f)
                .Height(13.0f, 4.6f).Height(110.0f, 0.2f).Height(130.0f, 0.0f)
                .GapBetween(-13.0f, 13.0f)
                // Tall catch fences after the jump and through the bend beyond it.
                .Fence(13.0f, 190.0f, 10.0f)
                // Taller walls round the raised sweeper and its exit, so a boosted
                // craft can't hop the wall there and drop to the ground.
                .Fence(sweepStart - 10.0f, sweepStart + sweepLength + 70.0f, 4.0f);

            b.Bank(0.0f, 0.0f)
                .Bank(hairpinStart - 15.0f, 0.0f).Bank(hairpinStart + 20.0f, 10.0f)
                .Bank(hairpinStart + hairpinLength - 20.0f, 10.0f).Bank(hairpinStart + hairpinLength + 15.0f, 0.0f)
                .Bank(sweepStart - 30.0f, 0.0f).Bank(sweepStart + 40.0f, -12.0f)
                .Bank(sweepStart + sweepLength - 40.0f, -12.0f).Bank(sweepStart + sweepLength + 30.0f, 0.0f)
                .Bank(b.Distance + 1000.0f, 0.0f);

            // Start line partway up the first north straight, well clear of the jump.
            float start = leg + bendLength + 60.0f;
            return b.Build("Figure 8", 22.0f, start, 5);
        }

        /// <summary>
        /// Midnight Skyway: a 4.1 km clockwise night-city circuit for drivers who
        /// already know the car. In order: main straight through the Gate tower,
        /// a banked plunge to street level, a narrow run between buildings, a
        /// 270-degree climb round a tower that crosses back over the street, a
        /// rooftop bend with an open edge, a steep drop, then a fork. The main
        /// route brakes for a tight left and a hairpin; the alternate route
        /// switchbacks down through a parking garage. They meet again before the
        /// arcade, a big jump, a pair of esses and the last corner.
        /// </summary>
        public static TrackPath MidnightSkyway()
        {
            const int left = -1, right = 1;
            const float home = 60.0f, street = 7.0f, roof = 116.0f, plaza = 50.0f, back = 28.0f;

            // The two straights that close the loop are worked out here, so any
            // other length, radius or angle below can be changed freely.
            var m = new SkywayMarks();
            Vector2 solved = TrackPathBuilder.SolveLengths((x, y) => SkywayMain(x, y, m).Position, Vector2.Zero);
            TrackPathBuilder b = SkywayMain(solved.X, solved.Y, m);

            // The jump: a climb out of the arcade twice as high as the hill that was here,
            // cut off at the lip. There is no road under it: it takes about 200 km/h at the
            // lip to reach the far edge. From there the road falls away about as fast as a
            // craft does, so a quick one flies further and still lands softly.
            float lip = At(m.ArcadeEnd + 140.0f) * TrackPath.Step, landing = lip + JumpGap;
            const float kick = 0.24f; // slope at the lip

            // Heights: home, street, roof, plaza, hairpin, back stretch, jump, home.
            b.Grade(0.0f, home, 60.0f)
                .Grade(m.Plunge + 5.0f, home, 90.0f)
                .Grade(m.PlungeEnd - 15.0f, street, 110.0f)
                .Grade(m.Cork + 8.0f, street, 50.0f)
                .Grade(m.CorkEnd, street + 38.0f, 60.0f)
                .Grade(m.Climb, street + 51.0f, 60.0f)
                .Grade(m.ClimbEnd + 10.0f, roof, 110.0f)
                .Grade(m.Drop + 45.0f, roof, 72.0f)
                .Grade(m.Drop + 240.0f, plaza, 130.0f)
                .Grade(m.Brake + 40.0f, plaza, 50.0f)
                .Grade(m.Tight, plaza - 4.0f, 50.0f)
                .Grade(m.Hairpin, plaza + 5.0f, 50.0f)
                .Grade(m.HairpinEnd + 20.0f, plaza + 5.0f, 60.0f)
                .Grade(m.Bend + 40.0f, back, 90.0f)
                .Grade(m.ArcadeEnd + 15.0f, back, 70.0f)
                .Grade(lip - 45.0f, back + 40.0f - kick * 45.0f, 60.0f)
                .Grade(lip, back + 40.0f, 0.0f)
                .Grade(landing, back + 31.0f, 0.0f)
                .Grade(lip + 189.0f, back + 14.0f, 90.0f)
                .Grade(m.Ess, back + 14.0f, 60.0f)
                .Grade(m.Ess2 + 30.0f, home + 12.0f, 100.0f)
                .Grade(m.Last, home + 12.0f, 60.0f)
                .Grade(m.LastEnd, home, 60.0f);

            // Widths: roomy where you pass or land, tight between buildings.
            b.RoadWidth(0.0f, 26.0f).RoadWidth(m.Plunge - 60.0f, 26.0f)
                .RoadWidth(m.Plunge + 40.0f, 22.0f).RoadWidth(m.PlungeEnd - 40.0f, 22.0f)
                .RoadWidth(m.PlungeEnd + 50.0f, 14.0f).RoadWidth(m.Cork - 90.0f, 14.0f)
                .RoadWidth(m.Cork - 20.0f, 20.0f).RoadWidth(m.CorkEnd, 20.0f)
                .RoadWidth(m.CorkEnd + 60.0f, 16.0f).RoadWidth(m.Climb + 20.0f, 16.0f)
                .RoadWidth(m.ClimbEnd, 20.0f).RoadWidth(m.Edge + 30.0f, 22.0f).RoadWidth(m.Drop, 22.0f)
                .RoadWidth(m.Drop + 80.0f, 17.0f).RoadWidth(m.Fork - 75.0f, 17.0f)
                .RoadWidth(m.Fork, 30.0f).RoadWidth(m.Fork + 20.0f, 30.0f).RoadWidth(m.Fork + 90.0f, 20.0f)
                .RoadWidth(m.HairpinStart, 20.0f).RoadWidth(m.HairpinStart + 40.0f, 24.0f).RoadWidth(m.HairpinEnd, 24.0f)
                .RoadWidth(m.HairpinEnd + 60.0f, 17.0f).RoadWidth(m.Join - 85.0f, 17.0f)
                .RoadWidth(m.Join - 15.0f, 28.0f).RoadWidth(m.Join, 28.0f).RoadWidth(m.Join + 70.0f, 18.0f)
                .RoadWidth(m.ArcadeEnd - 10.0f, 18.0f).RoadWidth(m.ArcadeEnd + 60.0f, 22.0f)
                .RoadWidth(lip, 22.0f).RoadWidth(landing - 2.0f, 34.0f).RoadWidth(landing + 20.0f, 34.0f).RoadWidth(lip + 174.0f, 26.0f)
                .RoadWidth(m.Ess - 50.0f, 20.0f).RoadWidth(m.Ess, 18.0f).RoadWidth(m.Ess2End, 18.0f)
                .RoadWidth(m.Last - 10.0f, 22.0f).RoadWidth(m.LastEnd, 22.0f).RoadWidth(m.End - 60.0f, 26.0f).RoadWidth(m.End + 10.0f, 26.0f);

            BankCorner(b, m.Plunge, m.PlungeEnd, -16.0f, 55.0f);
            BankCorner(b, m.Kink1, m.Kink1End, 7.0f, 20.0f);
            BankCorner(b, m.Kink2, m.Kink2End, -7.0f, 20.0f);
            BankCorner(b, m.Cork, m.CorkEnd, 14.0f, 35.0f);
            BankCorner(b, m.Climb, m.ClimbEnd, 12.0f, 40.0f);
            BankCorner(b, m.Edge, m.Drop, -4.0f, 40.0f);
            BankCorner(b, m.Tight, m.TightEnd, 7.0f, 22.0f);
            BankCorner(b, m.Hairpin, m.HairpinEnd, -11.0f, 34.0f);
            BankCorner(b, m.Bend, m.BendEnd, -8.0f, 40.0f);
            BankCorner(b, m.Ess, m.EssEnd, 12.0f, 30.0f);
            BankCorner(b, m.Ess2, m.Ess2End, -12.0f, 30.0f);
            BankCorner(b, m.Last, m.LastEnd, -14.0f, 40.0f);
            b.Bank(m.End + 10.0f, 0.0f);

            // Energy barriers all round, too tall to be thrown over, except along
            // the outside of the rooftop bend, which opens onto a strip of roof.
            float openFrom = m.Edge + 20.0f, openTo = m.Drop - 6.0f;
            b.Fence(0.0f, m.End - 1.0f, 8.0f)
                .Fence(m.Cork - 30.0f, m.CorkEnd + 60.0f, 11.0f)
                .Fence(m.Drop + 20.0f, m.Fork - 40.0f, 12.0f)
                .Fence(m.Tight - 40.0f, m.HairpinEnd + 40.0f, 13.0f)
                .Fence(lip - 70.0f, lip, 11.0f)
                .Fence(landing, lip + 234.0f, 22.0f)
                .Ledge(lip, landing, 230.0f, m.Join - 90.0f, 200)
                .Fence(m.Last - 20.0f, m.LastEnd + 60.0f, 13.0f)
                .SideWall(openFrom, openTo, left, 0.0f);

            TrackPath path = b.Build("Midnight Skyway", 22.0f, 0.0f, 1);
            path.NightCity = true;
            path.Checkpoints = new[]
            {
                0, At(m.Plunge + 60.0f), At(m.PlungeEnd + 30.0f), At(m.Cork - 40.0f), At(m.CorkEnd + 30.0f), At(m.ClimbEnd),
                At(m.Drop - 10.0f), At(m.Fork - 40.0f), At(m.HairpinStart - 30.0f), At(m.HairpinEnd + 15.0f), At(m.Join + 60.0f),
                At(m.ArcadeEnd + 30.0f), At(m.Ess - 20.0f), At(m.Last - 40.0f),
            };
            AddCorner(path, m.Plunge, m.PlungeEnd, right, false);
            AddCorner(path, m.Kink1, m.Kink1End, left, false);
            AddCorner(path, m.Kink2, m.Kink2End, right, false);
            AddCorner(path, m.Cork, m.CorkEnd, left, true);
            AddCorner(path, m.Climb, m.ClimbEnd, left, false);
            AddCorner(path, m.Edge, openFrom, right, false);
            AddCorner(path, m.Tight, m.TightEnd, left, true);
            AddCorner(path, m.Hairpin, m.HairpinEnd, right, true);
            AddCorner(path, m.Bend, m.BendEnd, right, false);
            AddCorner(path, m.Ess, m.EssEnd, left, false);
            AddCorner(path, m.Ess2, m.Ess2End, right, false);
            AddCorner(path, m.Last, m.LastEnd, right, false);
            path.BrakeBoards.Add(At(m.Cork));
            path.BrakeBoards.Add(At(m.Tight));

            path.Aprons.Add(new TrackApron { From = At(openFrom) - 2, To = At(openTo) + 2, Side = left, Width = 9.0f, Drop = 0.25f });
            AddFeature(path, CityFeatureKind.Passage, "MERIDIAN", m.Gate, m.Gate + 44.0f, 4.0f, 13.0f, 95.0f, 20.0f);
            CityFeature canyon = AddFeature(path, CityFeatureKind.Canyon, "", m.PlungeEnd + 10.0f, m.Cork - 25.0f, 3.0f, 0.0f, 85.0f, 0.0f);
            canyon.Shops = true;
            AddFeature(path, CityFeatureKind.Tower, "HALO", m.Cork, m.CorkEnd, 4.0f, 0.0f, 105.0f, 0.0f);
            AddFeature(path, CityFeatureKind.Rooftop, "", m.ClimbEnd - 20.0f, m.Drop + 6.0f, 6.0f, 0.0f, 0.0f, 0.0f);
            AddFeature(path, CityFeatureKind.FoodCourt, "YOZORA YOKOCHO", m.HairpinStart + 14.0f, m.HairpinEnd + 40.0f, 0.0f, 0.0f, 0.0f, 0.0f);
            CityFeature arcade = AddFeature(path, CityFeatureKind.Passage, "PRISM ARCADE", m.Arcade, m.ArcadeEnd, 6.0f, 14.0f, 48.0f, 20.0f);
            arcade.Shops = true;
            AddFeature(path, CityFeatureKind.Canyon, "", m.Ess - 40.0f, m.Ess2End + 20.0f, 5.0f, 0.0f, 90.0f, 0.0f);

            AddStacks(path, b, m, plaza, back);
            return path;
        }

        /// <summary>
        /// The alternate route: right at the fork, into a parking garage, and down
        /// three tight switchbacks to street side of the arcade. Narrower than the
        /// main route, with no room to recover a bad slide.
        /// </summary>
        private static void AddStacks(TrackPath path, TrackPathBuilder main, SkywayMarks m, float top, float bottom)
        {
            const float width = 13.0f;
            const float leg = 148.0f; // length of the first switchback leg; longer makes the whole route slower
            (Vector2 start, float startHeading) = main.Pose(m.Fork + 6.0f, 8.0f);
            (Vector2 end, float endHeading) = main.Pose(m.Join, 7.0f);
            float turn = Mathf.PosMod(endHeading - startHeading, 360.0f);

            var a = new float[8];
            TrackPathBuilder Layout(float x, float y)
            {
                var b = new TrackPathBuilder(start, startHeading) { SmoothKeys = true, BankAboutCentre = true, Open = true };
                b.Arc(140.0f, 22.0f).Straight(x);
                a[0] = b.Distance;
                a[1] = b.Arc(32.0f, 96.0f).Distance;
                a[2] = b.Straight(leg).Distance;
                a[3] = b.Arc(26.0f, -178.0f).Distance;
                a[4] = b.Straight(y).Distance;
                a[5] = b.Arc(26.0f, turn - 22.0f - 96.0f + 178.0f - 15.0f).Distance;
                a[6] = b.Straight(60.0f).Distance;
                b.Arc(140.0f, 15.0f).Straight(6.0f);
                a[7] = b.Distance;
                return b;
            }

            Vector2 solved = TrackPathBuilder.SolveLengths((x, y) => Layout(x, y).Position, end);
            TrackPathBuilder branch = Layout(solved.X, solved.Y);
            branch.Grade(0.0f, top, 10.0f).Grade(a[1] - 15.0f, top, 40.0f)
                .Grade(a[2] - 12.0f, top - 17.0f, 40.0f).Grade(a[3] + 12.0f, top - 17.0f, 40.0f)
                .Grade(a[4] - 10.0f, bottom - 5.0f, 40.0f).Grade(a[5] - 25.0f, bottom - 5.0f, 40.0f)
                .Grade(a[6] - 22.0f, bottom, 40.0f).Grade(a[7] + 5.0f, bottom, 10.0f);
            branch.RoadWidth(0.0f, width).RoadWidth(a[0], width).RoadWidth(a[0] + 25.0f, 15.0f).RoadWidth(a[1], width)
                .RoadWidth(a[2] - 10.0f, width).RoadWidth(a[2] + 25.0f, 16.0f).RoadWidth(a[3] - 10.0f, 16.0f).RoadWidth(a[3] + 25.0f, width)
                .RoadWidth(a[4] - 10.0f, width).RoadWidth(a[4] + 25.0f, 16.0f).RoadWidth(a[5] - 10.0f, 16.0f).RoadWidth(a[5] + 30.0f, width)
                .RoadWidth(a[7] + 5.0f, width);
            BankCorner(branch, a[0], a[1], -8.0f, 20.0f);
            BankCorner(branch, a[2], a[3], 8.0f, 20.0f);
            BankCorner(branch, a[4], a[5], -8.0f, 20.0f);
            branch.Bank(a[7] + 5.0f, 0.0f);
            branch.Fence(0.0f, a[7] + 4.0f, 8.8f);

            TrackPath stacks = branch.Build("The Stacks", width, 0.0f, 1);
            stacks.NightCity = true;
            path.AttachBranch(stacks);
            AddCorner(stacks, a[0], a[1], 1, true);
            AddCorner(stacks, a[2], a[3], -1, true);
            AddCorner(stacks, a[4], a[5], 1, true);
            CityFeature garage = AddFeature(stacks, CityFeatureKind.Passage, "THE STACKS", a[0] - 24.0f, a[5] - 27.0f, 1.6f, 9.0f, 26.0f, 12.0f);
            garage.Style = 1;
        }

        private const float JumpGap = 82.0f; // metres of nothing after the lip; about 200 km/h clears it

        /// <summary>Distances round Midnight Skyway where each part starts and ends.</summary>
        private class SkywayMarks
        {
            public float Gate, Plunge, PlungeEnd, Kink1, Kink1End, Kink2, Kink2End, Cork, CorkEnd, Climb, ClimbEnd, Edge, Drop, Fork, Brake;
            public float Tight, TightEnd, HairpinStart, Hairpin, HairpinEnd, Bend, BendEnd, Join, Arcade, ArcadeEnd, Ess, EssEnd, Ess2, Ess2End, Last, LastEnd, End;
        }

        private static TrackPathBuilder SkywayMain(float mainStraight, float backStraight, SkywayMarks m)
        {
            var b = new TrackPathBuilder(new Vector2(0.0f, 0.0f), 0.0f) { SmoothKeys = true, BankAboutCentre = true };
            m.Plunge = b.Straight(mainStraight).Distance;
            m.Gate = m.Plunge - 100.0f;
            m.PlungeEnd = b.Arc(150.0f, 90.0f).Distance;         // banked, falling to the street
            m.Kink1 = b.Straight(120.0f).Distance;               // between the buildings
            m.Kink1End = b.Arc(160.0f, -30.0f).Distance;
            m.Kink2 = b.Straight(40.0f).Distance;
            m.Kink2End = b.Arc(160.0f, 30.0f).Distance;
            m.Cork = b.Straight(120.0f).Distance;                // round the Halo tower
            m.CorkEnd = b.Arc(42.0f, -270.0f).Distance;
            m.Climb = b.Straight(100.0f).Distance;               // back over the street, still climbing
            m.ClimbEnd = b.Arc(110.0f, -110.0f).Distance;
            m.Edge = b.Straight(90.0f).Distance;                 // across the roofs
            m.Drop = b.Arc(170.0f, 60.0f).Distance;
            m.Fork = b.Straight(300.0f).Distance;                // off the last roof
            m.Brake = b.Straight(90.0f).Distance;
            m.Tight = b.Straight(105.0f).Distance;
            m.TightEnd = b.Arc(30.0f, -92.0f).Distance;
            m.HairpinStart = m.TightEnd;
            m.Hairpin = b.Straight(75.0f).Distance;
            m.HairpinEnd = b.Arc(34.0f, 197.0f).Distance;
            m.Bend = b.Straight(190.0f).Distance;
            m.BendEnd = b.Arc(220.0f, 35.0f).Distance;
            m.Join = m.BendEnd + 90.0f;
            m.Arcade = m.Join + 60.0f;
            m.ArcadeEnd = m.Arcade + 150.0f;
            m.Ess = b.Straight(backStraight).Distance;
            m.EssEnd = b.Arc(85.0f, -64.0f).Distance;            // the esses: sharp enough that a slide pays
            m.Ess2 = b.Straight(60.0f).Distance;
            m.Ess2End = b.Arc(80.0f, 74.0f).Distance;
            m.Last = b.Straight(150.0f).Distance;
            m.LastEnd = b.Arc(80.0f, 80.0f).Distance;
            m.End = b.Straight(225.0f).Distance;
            return b;
        }

        private static CityFeature AddFeature(TrackPath path, CityFeatureKind kind, string name, float from, float to, float setback, float ceiling, float above, float side)
        {
            var f = new CityFeature { Kind = kind, Name = name, From = At(from), To = At(to), Setback = setback, Ceiling = ceiling, Above = above, Side = side };
            path.Features.Add(f);
            return f;
        }

        private static void BankCorner(TrackPathBuilder b, float from, float to, float degrees, float ease)
        {
            b.Bank(from - ease, 0.0f).Bank(from + ease, degrees).Bank(to - ease, degrees).Bank(to + ease, 0.0f);
        }

        private static int At(float distance) { return Mathf.RoundToInt(distance / TrackPath.Step); }

        private static void AddCorner(TrackPath path, float from, float to, int direction, bool braking)
        {
            path.Corners.Add(new TrackCorner { From = At(from), To = At(to), Direction = direction, Braking = braking });
        }
    }
}
