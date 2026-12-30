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

        /// <summary>What stands in for a track file with a mistake in it when there is nothing else to drive: the oval.</summary>
        public static TrackPath MissingTrack()
        {
            TrackPath path = Oval();
            path.Name = "Track file";
            return path;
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
        /// Midnight Skyway: a 4.4 km clockwise night-city circuit for drivers who
        /// already know the car. In order: main straight through the Gate tower,
        /// a banked plunge to street level, five linked slides between buildings, a
        /// 270-degree climb round a tower that crosses back over the street, then a
        /// fork on the rooftops. The main route takes a bend with an open edge, a
        /// steep drop through a hotel, four linked slides, a tight left, the food
        /// court hairpin and four more slides. The alternate route stays up on the
        /// roofs and comes down last, through a parking garage. They meet again
        /// before the arcade, a big jump, a pair of esses and the last corner.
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
                .Grade(m.Drop + 236.0f, plaza, 160.0f)
                .Grade(m.Plaza[3], plaza, 50.0f)
                .Grade(m.Tight, plaza - 4.0f, 50.0f)
                .Grade(m.Hairpin, plaza + 5.0f, 50.0f)
                .Grade(m.HairpinEnd + 20.0f, plaza + 5.0f, 60.0f)
                .Grade(m.MarketEnd[2], back, 90.0f)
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
                .RoadWidth(m.Alley[0] - 10.0f, 19.0f).RoadWidth(m.AlleyEnd[4], 19.0f)
                .RoadWidth(m.Cork - 20.0f, 20.0f).RoadWidth(m.CorkEnd, 20.0f)
                .RoadWidth(m.CorkEnd + 60.0f, 16.0f).RoadWidth(m.Climb + 20.0f, 16.0f)
                .RoadWidth(m.Fork - 75.0f, 17.0f).RoadWidth(m.Fork, 30.0f).RoadWidth(m.Fork + 20.0f, 30.0f)
                .RoadWidth(m.Fork + 85.0f, 22.0f).RoadWidth(m.Drop, 22.0f)
                .RoadWidth(m.Drop + 80.0f, 17.0f).RoadWidth(m.Plaza[0] - 60.0f, 18.0f).RoadWidth(m.Plaza[0], 21.0f)
                .RoadWidth(m.HairpinStart, 21.0f).RoadWidth(m.HairpinStart + 40.0f, 24.0f).RoadWidth(m.HairpinEnd, 24.0f)
                .RoadWidth(m.HairpinEnd + 60.0f, 20.0f).RoadWidth(m.Join - 85.0f, 19.0f)
                .RoadWidth(m.Join - 15.0f, 28.0f).RoadWidth(m.Join, 28.0f).RoadWidth(m.Join + 70.0f, 18.0f)
                .RoadWidth(m.ArcadeEnd - 10.0f, 18.0f).RoadWidth(m.ArcadeEnd + 60.0f, 22.0f)
                .RoadWidth(lip, 22.0f).RoadWidth(landing - 2.0f, 34.0f).RoadWidth(landing + 20.0f, 34.0f).RoadWidth(lip + 174.0f, 26.0f)
                .RoadWidth(m.Ess - 50.0f, 20.0f).RoadWidth(m.Ess, 18.0f).RoadWidth(m.Ess2End, 18.0f)
                .RoadWidth(m.Last - 10.0f, 22.0f).RoadWidth(m.LastEnd, 22.0f).RoadWidth(m.End - 60.0f, 26.0f).RoadWidth(m.End + 10.0f, 26.0f);

            BankCorner(b, m.Plunge, m.PlungeEnd, -16.0f, 55.0f);
            for (int k = 0; k < 5; k++) BankCorner(b, m.Alley[k], m.AlleyEnd[k], k % 2 == 0 ? 7.0f : -7.0f, 11.0f);
            BankCorner(b, m.Cork, m.CorkEnd, 14.0f, 35.0f);
            BankCorner(b, m.Climb, m.ClimbEnd, 12.0f, 40.0f);
            BankCorner(b, m.Edge, m.Drop, -4.0f, 40.0f);
            for (int k = 0; k < 4; k++) BankCorner(b, m.Plaza[k], m.PlazaEnd[k], k % 2 == 0 ? 8.0f : -8.0f, 12.0f);
            BankCorner(b, m.Tight, m.TightEnd, 7.0f, 16.0f);
            BankCorner(b, m.Hairpin, m.HairpinEnd, -11.0f, 34.0f);
            for (int k = 0; k < 4; k++) BankCorner(b, m.Market[k], m.MarketEnd[k], k % 2 == 0 ? 8.0f : -8.0f, 12.0f);
            BankCorner(b, m.Ess, m.EssEnd, 12.0f, 30.0f);
            BankCorner(b, m.Ess2, m.Ess2End, -12.0f, 30.0f);
            BankCorner(b, m.Last, m.LastEnd, -14.0f, 40.0f);
            b.Bank(m.End + 10.0f, 0.0f);

            // Energy barriers all round, too tall to be thrown over, except along
            // the outside of the rooftop bend, which opens onto a strip of roof.
            float openFrom = m.Edge + 20.0f, openTo = m.Drop - 6.0f;
            b.Fence(0.0f, m.End - 1.0f, 8.0f)
                .Fence(m.Cork - 30.0f, m.CorkEnd + 60.0f, 11.0f)
                .Fence(m.Drop + 20.0f, m.HairpinEnd + 40.0f, 13.0f)
                .Fence(lip - 70.0f, lip, 11.0f)
                .Fence(landing, lip + 234.0f, 22.0f)
                .Ledge(lip, landing, 230.0f, m.Join - 90.0f, 200)
                .Fence(m.Last - 20.0f, m.LastEnd + 60.0f, 13.0f)
                .SideWall(openFrom, openTo, left, 0.0f);

            TrackPath path = b.Build("Midnight Skyway", 22.0f, 0.0f, 1);
            path.NightCity = true;
            path.Checkpoints = new[]
            {
                0, At(m.Plunge + 60.0f), At(m.PlungeEnd + 30.0f), At(m.AlleyEnd[2]), At(m.Cork - 40.0f), At(m.CorkEnd + 30.0f), At(m.ClimbEnd),
                At(m.Fork - 20.0f), At(m.Drop - 10.0f), At(m.Plaza[0] - 20.0f), At(m.PlazaEnd[2]), At(m.HairpinEnd + 15.0f), At(m.Join + 60.0f),
                At(m.ArcadeEnd + 30.0f), At(m.Ess - 20.0f), At(m.Last - 40.0f),
            };
            AddCorner(path, m.Plunge, m.PlungeEnd, right, false);
            for (int k = 0; k < 5; k++) AddCorner(path, m.Alley[k], m.AlleyEnd[k], k % 2 == 0 ? left : right, false);
            AddCorner(path, m.Cork, m.CorkEnd, left, true);
            AddCorner(path, m.Climb, m.ClimbEnd, left, false);
            AddCorner(path, m.Edge, openFrom, right, false);
            for (int k = 0; k < 4; k++) AddCorner(path, m.Plaza[k], m.PlazaEnd[k], k % 2 == 0 ? left : right, false);
            AddCorner(path, m.Tight, m.TightEnd, left, true);
            AddCorner(path, m.Hairpin, m.HairpinEnd, right, true);
            for (int k = 0; k < 4; k++) AddCorner(path, m.Market[k], m.MarketEnd[k], k % 2 == 0 ? left : right, false);
            AddCorner(path, m.Ess, m.EssEnd, left, false);
            AddCorner(path, m.Ess2, m.Ess2End, right, false);
            AddCorner(path, m.Last, m.LastEnd, right, false);
            path.BrakeBoards.Add(At(m.Cork));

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

            // More of the city to drive through: a hotel on the way down, and a hall before the last corner.
            AddFeature(path, CityFeatureKind.Passage, "LUMA HOTEL", m.Drop + 142.0f, m.Drop + 190.0f, 4.0f, 14.0f, 60.0f, 14.0f);
            CityFeature market = AddFeature(path, CityFeatureKind.Canyon, "", m.Plaza[0] - 40.0f, m.Tight - 12.0f, 3.5f, 0.0f, 80.0f, 0.0f);
            market.Shops = true;
            AddFeature(path, CityFeatureKind.Canyon, "", m.HairpinEnd + 60.0f, m.BendEnd, 4.0f, 0.0f, 75.0f, 0.0f);
            AddFeature(path, CityFeatureKind.Passage, "VERTEX HALL", m.Ess2End + 44.0f, m.Last - 34.0f, 5.0f, 14.0f, 70.0f, 18.0f);
            AddFeature(path, CityFeatureKind.Canyon, "", m.LastEnd + 30.0f, m.End - 40.0f, 9.0f, 0.0f, 95.0f, 0.0f);

            AddStacks(path, b, m, roof, back);
            return path;
        }

        /// <summary>
        /// The alternate route, the High Line: right at the fork on the roofs, and it
        /// stays up there while the main road falls to the plaza. Four linked slides
        /// from roof to roof, through a penthouse, then a long fall and a tight turn
        /// down through a parking garage to the arcade. Narrower than the main route,
        /// with no room to recover a bad slide.
        /// </summary>
        private static void AddStacks(TrackPath path, TrackPathBuilder main, SkywayMarks m, float top, float bottom)
        {
            const float width = 14.0f, link = 8.0f, peak = 8.0f; // the High Line rises a little above the fork
            (Vector2 start, float startHeading) = main.Pose(m.Fork + 6.0f, 8.0f);
            (Vector2 end, float endHeading) = main.Pose(m.Join, 7.0f);
            float turn = Mathf.PosMod(endHeading - startHeading, 360.0f);

            const int garageTurn = 10;
            float[] from = new float[garageTurn + 1], to = new float[garageTurn + 1]; // bends, right and left in turn: off the roof, four linked, the corner, four linked on the way down, the garage
            float finish = 0.0f;
            TrackPathBuilder Layout(float x, float y)
            {
                var b = new TrackPathBuilder(start, startHeading) { SmoothKeys = true, BankAboutCentre = true, Open = true };
                void Bend(int k, float straight, float radius, float degrees) { from[k] = b.Straight(straight).Distance; to[k] = b.Arc(radius, degrees).Distance; }
                b.Arc(140.0f, 22.0f);
                Bend(0, 6.0f, 46.0f, 113.0f);
                Bend(1, 40.0f, 46.0f, -46.0f);
                Bend(2, link, 46.0f, 92.0f);
                Bend(3, link, 46.0f, -92.0f);
                Bend(4, link, 46.0f, 46.0f);
                Bend(5, y, 48.0f, -125.0f);
                Bend(6, 24.0f, 50.0f, 38.0f);
                Bend(7, link, 50.0f, -76.0f);
                Bend(8, link, 50.0f, 76.0f);
                Bend(9, link, 50.0f, -38.0f);
                Bend(garageTurn, x, 32.0f, turn - 22.0f - 113.0f + 125.0f - 15.0f);
                b.Straight(60.0f).Arc(140.0f, 15.0f).Straight(6.0f);
                finish = b.Distance;
                return b;
            }

            Vector2 solved = TrackPathBuilder.SolveLengths((x, y) => Layout(x, y).Position, end);
            TrackPathBuilder branch = Layout(solved.X, solved.Y);
            branch.Grade(0.0f, top, 10.0f).Grade(to[0], top, 60.0f)
                .Grade(from[2], top + peak, 60.0f).Grade(from[5] - 30.0f, top + peak, 70.0f)
                .Grade(from[garageTurn] - 20.0f, bottom + 5.0f, 90.0f).Grade(to[garageTurn] + 10.0f, bottom, 40.0f).Grade(finish + 5.0f, bottom, 10.0f);
            branch.RoadWidth(0.0f, width).RoadWidth(from[0], width).RoadWidth(from[0] + 25.0f, 17.0f).RoadWidth(to[4], 17.0f)
                .RoadWidth(to[4] + 30.0f, width).RoadWidth(from[6] - 20.0f, width).RoadWidth(from[6], 17.0f)
                .RoadWidth(to[garageTurn] - 10.0f, 17.0f).RoadWidth(to[garageTurn] + 30.0f, width).RoadWidth(finish + 5.0f, width);
            for (int k = 0; k <= garageTurn; k++)
            {
                bool right = k % 2 == 0, linked = (k >= 1 && k <= 4) || (k >= 6 && k <= 9);
                BankCorner(branch, from[k], to[k], right ? -8.0f : 8.0f, linked ? 11.0f : 18.0f);
            }

            branch.Bank(finish + 5.0f, 0.0f);
            branch.Fence(0.0f, finish + 4.0f, 10.0f);

            TrackPath high = branch.Build("The High Line", width, 0.0f, 1);
            high.NightCity = true;
            path.AttachBranch(high);
            for (int k = 0; k <= garageTurn; k++) AddCorner(high, from[k], to[k], k % 2 == 0 ? 1 : -1, k == 0 || k == 5 || k == garageTurn);
            // In through a parking garage on the roofs, as the route began before it stayed up here.
            CityFeature entry = AddFeature(high, CityFeatureKind.Passage, "ROOF PARK", from[0] + 10.0f, to[0] - 14.0f, 1.6f, 9.0f, 20.0f, 2.0f);
            entry.Style = 1;
            AddFeature(high, CityFeatureKind.Rooftop, "", to[0] - 10.0f, to[4], 6.0f, 0.0f, 0.0f, 0.0f);
            AddFeature(high, CityFeatureKind.Passage, "CLOUD NINE", to[4] + 14.0f, from[5] - 14.0f, 3.0f, 11.0f, 24.0f, 12.0f);
            AddFeature(high, CityFeatureKind.Canyon, "", from[6] - 30.0f, to[9] + 4.0f, 3.5f, 0.0f, 60.0f, 0.0f);
            CityFeature garage = AddFeature(high, CityFeatureKind.Passage, "THE STACKS", from[garageTurn] - 70.0f, to[garageTurn] + 20.0f, 1.6f, 9.0f, 26.0f, 12.0f);
            garage.Style = 1;
        }

        private const float JumpGap = 82.0f; // metres of nothing after the lip; about 200 km/h clears it

        /// <summary>Distances round Midnight Skyway where each part starts and ends.</summary>
        private class SkywayMarks
        {
            public float Gate, Plunge, PlungeEnd, Cork, CorkEnd, Climb, ClimbEnd, Edge, Drop, Fork;
            public float Tight, TightEnd, HairpinStart, Hairpin, HairpinEnd, BendEnd, Join, Arcade, ArcadeEnd, Ess, EssEnd, Ess2, Ess2End, Last, LastEnd, End;
            // The linked slides, one entry per bend: in the street, over the plaza, and out of the food court.
            public readonly float[] Alley = new float[5], AlleyEnd = new float[5], Plaza = new float[4], PlazaEnd = new float[4], Market = new float[4], MarketEnd = new float[4];
        }

        private static TrackPathBuilder SkywayMain(float mainStraight, float backStraight, SkywayMarks m)
        {
            var b = new TrackPathBuilder(new Vector2(0.0f, 0.0f), 0.0f) { SmoothKeys = true, BankAboutCentre = true };
            m.Plunge = b.Straight(mainStraight).Distance;
            m.Gate = m.Plunge - 100.0f;
            m.PlungeEnd = b.Arc(150.0f, 90.0f).Distance;         // banked, falling to the street
            float link = 8.0f;                                   // the alleys: five linked slides between the buildings
            m.Alley[0] = b.Straight(75.0f).Distance;
            m.AlleyEnd[0] = b.Arc(46.0f, -50.0f).Distance;
            m.Alley[1] = b.Straight(link).Distance;
            m.AlleyEnd[1] = b.Arc(46.0f, 80.0f).Distance;
            m.Alley[2] = b.Straight(link).Distance;
            m.AlleyEnd[2] = b.Arc(46.0f, -80.0f).Distance;
            m.Alley[3] = b.Straight(link).Distance;
            m.AlleyEnd[3] = b.Arc(46.0f, 80.0f).Distance;
            m.Alley[4] = b.Straight(link).Distance;
            m.AlleyEnd[4] = b.Arc(46.0f, -30.0f).Distance;
            m.Cork = b.Straight(80.0f).Distance;                 // round the Halo tower
            m.CorkEnd = b.Arc(42.0f, -270.0f).Distance;
            m.Climb = b.Straight(100.0f).Distance;               // back over the street, still climbing
            m.ClimbEnd = b.Arc(110.0f, -110.0f).Distance;
            m.Fork = m.ClimbEnd + 50.0f;
            m.Edge = b.Straight(125.0f).Distance;                // across the roofs, where the routes part
            m.Drop = b.Arc(170.0f, 60.0f).Distance;
            m.Plaza[0] = b.Straight(250.0f).Distance;            // off the last roof, and four linked slides over the plaza
            m.PlazaEnd[0] = b.Arc(62.0f, -32.0f).Distance;
            m.Plaza[1] = b.Straight(link).Distance;
            m.PlazaEnd[1] = b.Arc(62.0f, 64.0f).Distance;
            m.Plaza[2] = b.Straight(link).Distance;
            m.PlazaEnd[2] = b.Arc(62.0f, -64.0f).Distance;
            m.Plaza[3] = b.Straight(link).Distance;
            m.PlazaEnd[3] = b.Arc(62.0f, 32.0f).Distance;
            m.Tight = b.Straight(34.0f).Distance;
            m.TightEnd = b.Arc(30.0f, -92.0f).Distance;
            m.HairpinStart = m.TightEnd;
            m.Hairpin = b.Straight(75.0f).Distance;
            m.HairpinEnd = b.Arc(34.0f, 197.0f).Distance;
            m.Market[0] = b.Straight(66.0f).Distance;            // out of the food court: four more, swinging round to the west
            m.MarketEnd[0] = b.Arc(60.0f, -30.0f).Distance;
            m.Market[1] = b.Straight(link).Distance;
            m.MarketEnd[1] = b.Arc(56.0f, 68.0f).Distance;
            m.Market[2] = b.Straight(link).Distance;
            m.MarketEnd[2] = b.Arc(56.0f, -64.0f).Distance;
            m.Market[3] = b.Straight(link).Distance;
            m.MarketEnd[3] = b.Arc(56.0f, 61.0f).Distance;
            m.BendEnd = m.MarketEnd[3];
            m.Join = m.BendEnd + 115.0f;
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
