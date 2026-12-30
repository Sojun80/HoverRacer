using Godot;

namespace HoverRacer
{
    public static partial class TrackDefinitions
    {
        /// <summary>
        /// Not driven any more: the game uses tracks/redbark.track, and this stays only to compare with (-- laid=code) until Sojun has driven that.
        /// Redbark Hollow: a clockwise lap through a forest of giant redwoods. In order: the
        /// sawmill straight, a sweep into the trees, the Weave (four linked slides, left, right,
        /// left, right, all uphill), a drive through a hollow log and a long right to the fork.
        /// The main route drops to the creek and slides through four bends with water on the
        /// road; the alternate route, the High Walk, is a narrow wooden road that stays up in
        /// the treetops and crosses over the creek road twice, with nothing along its edges.
        /// They meet for two hairpins, a jump over a gully, the long drop back to the mill
        /// and one long slide round the mill pond.
        /// </summary>
        public static TrackPath RedbarkHollow()
        {
            const int left = -1, right = 1;
            const float mill = 40.0f, creek = 34.0f, top = 72.0f;
            var m = new RedbarkMarks();
            Vector2 solved = TrackPathBuilder.SolveLengths((x, y) => RedbarkMain(x, y, m).Position, Vector2.Zero);
            TrackPathBuilder b = RedbarkMain(solved.X, solved.Y, m);
            float lip = At(m.Lip) * TrackPath.Step, landing = lip + 36.0f;
            b.Grade(0.0f, mill, 60.0f).Grade(m.Sweep, mill + 1.0f, 80.0f).Grade(m.Weave, mill + 12.0f, 80.0f)
                .Grade(m.Weave4End, top - 2.0f, 100.0f).Grade(m.LogEnd - 40.0f, top + 1.0f, 90.0f).Grade(m.Fork + 74.0f, top, 80.0f)
                .Grade(m.Creek2End - 6.0f, creek + 3.0f, 110.0f).Grade(m.Creek3 + 40.0f, creek, 80.0f).Grade(m.Creek4, creek + 1.0f, 70.0f)
                .Grade(m.Join - 84.0f, creek + 15.0f, 80.0f).Grade(m.Hair, creek + 18.0f, 60.0f).Grade(m.HairEnd, creek + 26.0f, 60.0f)
                .Grade(m.Hair2, creek + 42.0f, 60.0f).Grade(m.Hair2End + 15.0f, creek + 48.0f, 60.0f)
                .Grade(lip - 60.0f, creek + 56.0f, 60.0f).Grade(lip, creek + 65.0f, 0.0f).Grade(landing, creek + 60.0f, 0.0f)
                .Grade(landing + 190.0f, creek + 34.0f, 100.0f).Grade(m.DownEnd + 30.0f, mill + 6.0f, 110.0f).Grade(m.Pond, mill, 60.0f).Grade(m.End - 40.0f, mill, 60.0f);
            b.RoadWidth(0.0f, 26.0f).RoadWidth(m.Sweep, 24.0f).RoadWidth(m.SweepEnd, 20.0f).RoadWidth(m.Weave, 18.0f)
                .RoadWidth(m.Weave4End, 18.0f).RoadWidth(m.Log, 16.0f).RoadWidth(m.Log + 60.0f, 16.0f).RoadWidth(m.LogEnd, 22.0f)
                .RoadWidth(m.Fork, 30.0f).RoadWidth(m.Fork + 20.0f, 30.0f).RoadWidth(m.Creek2, 20.0f).RoadWidth(m.Creek4End, 20.0f)
                .RoadWidth(m.Join - 35.0f, 29.0f).RoadWidth(m.Join, 29.0f).RoadWidth(m.Hair, 24.0f).RoadWidth(m.HairEnd, 24.0f)
                .RoadWidth(m.HairEnd + 50.0f, 17.0f).RoadWidth(m.Hair2 - 40.0f, 17.0f).RoadWidth(m.Hair2, 24.0f).RoadWidth(m.Hair2End, 24.0f)
                .RoadWidth(m.Hair2End + 60.0f, 18.0f).RoadWidth(lip, 21.0f).RoadWidth(landing - 2.0f, 30.0f).RoadWidth(landing + 60.0f, 28.0f)
                .RoadWidth(m.Down, 21.0f).RoadWidth(m.Pond - 50.0f, 21.0f).RoadWidth(m.Pond, 27.0f).RoadWidth(m.PondEnd, 27.0f).RoadWidth(m.End + 10.0f, 26.0f);
            BankCorner(b, m.Sweep, m.SweepEnd, -6.0f, 35.0f);
            BankCorner(b, m.Weave, m.WeaveEnd, 8.0f, 17.0f);
            BankCorner(b, m.Weave2, m.Weave2End, -8.0f, 17.0f);
            BankCorner(b, m.Weave3, m.Weave3End, 8.0f, 17.0f);
            BankCorner(b, m.Weave4, m.Weave4End, -8.0f, 17.0f);
            BankCorner(b, m.LogBend, m.LogEnd, -6.0f, 30.0f);
            BankCorner(b, m.Creek, m.CreekEnd, 6.0f, 22.0f);
            BankCorner(b, m.Creek2, m.Creek2End, -8.0f, 22.0f);
            BankCorner(b, m.Creek3, m.Creek3End, 7.0f, 22.0f);
            BankCorner(b, m.Creek4, m.Creek4End, -8.0f, 22.0f);
            BankCorner(b, m.Hair, m.HairEnd, 9.0f, 26.0f);
            BankCorner(b, m.Hair2, m.Hair2End, -9.0f, 26.0f);
            BankCorner(b, m.Down, m.DownEnd, 6.0f, 26.0f);
            BankCorner(b, m.Pond, m.PondEnd, -10.0f, 32.0f);
            b.Bank(m.End + 10.0f, 0.0f);
            b.Ledge(lip, landing, 170.0f, m.Hair2End + 6.0f, 130);
            TrackPath path = b.Build("Redbark Hollow", 22.0f, 0.0f, 1);
            path.Forest = true;
            path.OffRoad = true;
            path.Checkpoints = new[] { 0, At(m.SweepEnd), At(m.WeaveEnd), At(m.Weave2End), At(m.Weave3End), At(m.Weave4End), At(m.LogEnd), At(m.Fork - 20.0f),
                At(m.Creek2End), At(m.Creek3End), At(m.Join + 10.0f), At(m.HairEnd), At(m.Hair2End), At(landing + 60.0f), At(m.DownEnd), At(m.PondEnd) };
            AddCorner(path, m.Sweep, m.SweepEnd, right, false);
            AddCorner(path, m.Weave, m.WeaveEnd, left, false);
            AddCorner(path, m.Weave2, m.Weave2End, right, false);
            AddCorner(path, m.Weave3, m.Weave3End, left, false);
            AddCorner(path, m.Weave4, m.Weave4End, right, false);
            AddCorner(path, m.LogBend, m.LogEnd, right, false);
            AddCorner(path, m.Creek, m.CreekEnd, left, false);
            AddCorner(path, m.Creek2, m.Creek2End, right, false);
            AddCorner(path, m.Creek3, m.Creek3End, left, false);
            AddCorner(path, m.Creek4, m.Creek4End, right, false);
            AddCorner(path, m.Hair, m.HairEnd, left, true);
            AddCorner(path, m.Hair2, m.Hair2End, right, true);
            AddCorner(path, m.Down, m.DownEnd, left, false);
            AddCorner(path, m.Pond, m.PondEnd, right, false);
            path.BrakeBoards.Add(At(m.Hair));
            path.BrakeBoards.Add(At(m.Hair2));

            // Water on the creek road: two fords right across it, on the straights under the High
            // Walk, and puddles that leave a dry line past them.
            float ford1 = m.Creek3 - 36.0f, ford2 = m.Creek4 - 46.0f;
            AddPatch(path, ford1 - 8.0f, ford1 + 8.0f, 0.0f, 0.0f, true);
            AddPatch(path, ford2 - 8.0f, ford2 + 8.0f, 0.0f, 0.0f, true);
            AddPatch(path, m.Creek2 + 46.0f, m.Creek2End - 24.0f, -5.0f, 8.0f, true);  // outside of the first big bend
            AddPatch(path, m.Creek4 + 40.0f, m.Creek4End - 20.0f, 5.5f, 7.0f, true);   // inside of the last one

            ForestMarks f = path.Woods;
            f.Lip = At(lip);
            f.Land = At(landing);
            f.LogFrom = At(m.Log);
            f.LogTo = At(m.Log + 54.0f);
            f.Pond = At(m.Pond);
            f.PondEnd = At(m.PondEnd);
            f.Mill = (At(m.PondEnd + 60.0f), At(m.Sweep - 30.0f));
            f.Creek = (At(m.CreekEnd), At(ford1), At(ford2), At(m.Creek4End + 20.0f));
            AddGiants(f, m);
            AddHighWalk(path, b, m, top, creek + 16.0f);
            return path;
        }

        /// <summary>
        /// The lone giants. Each makes a corner cut a choice of gaps. To take them all away or put
        /// a fence round them, see GiantsInCuts and FenceGiants in ForestMarks.
        /// </summary>
        private static void AddGiants(ForestMarks f, RedbarkMarks m)
        {
            const int left = -1, right = 1;
            void Giant(float at, int side, float past, float radius) => f.Giants.Add(new ForestGiant { At = At(at), Side = side, Out = past, Radius = radius });
            Giant((m.Sweep + m.SweepEnd) * 0.5f - 24.0f, right, 13.0f, 3.4f);
            Giant((m.Sweep + m.SweepEnd) * 0.5f + 30.0f, right, 16.0f, 3.0f);
            Giant((m.Weave + m.WeaveEnd) * 0.5f, left, 14.0f, 3.4f);
            Giant((m.Weave2 + m.Weave2End) * 0.5f - 12.0f, right, 13.0f, 3.0f);
            Giant((m.Weave2 + m.Weave2End) * 0.5f + 26.0f, right, 15.0f, 3.5f);
            Giant((m.Weave3 + m.Weave3End) * 0.5f, left, 14.0f, 3.6f);
            Giant((m.Weave4 + m.Weave4End) * 0.5f + 8.0f, right, 13.0f, 3.2f);
            Giant((m.LogBend + m.LogEnd) * 0.5f, right, 15.0f, 3.6f);
            Giant((m.Creek2 + m.Creek2End) * 0.5f, right, 15.0f, 3.6f);
            Giant((m.Creek3 + m.Creek3End) * 0.5f, left, 14.0f, 3.2f);
            Giant((m.Creek4 + m.Creek4End) * 0.5f, right, 16.0f, 3.4f);
            Giant((m.Hair + m.HairEnd) * 0.5f, left, 13.0f, 3.0f);
            Giant((m.Hair2 + m.Hair2End) * 0.5f, right, 14.0f, 3.2f);
        }

        /// <summary>
        /// The alternate route: right at the fork, level through the treetops while the ground
        /// falls away, over the creek road twice, and down to meet it again. Shorter, but it is
        /// narrow and has open edges.
        /// </summary>
        private static void AddHighWalk(TrackPath path, TrackPathBuilder main, RedbarkMarks m, float top, float bottom)
        {
            const float width = 13.0f;
            (Vector2 start, float h0) = main.Pose(m.Fork, 8.0f);
            (Vector2 end, float h1) = main.Pose(m.Join - 20.0f, 8.0f);
            float turn = Mathf.PosMod(h1 - h0, 360.0f);
            var a = new float[12];
            TrackPathBuilder Layout(float x, float y)
            {
                var b = new TrackPathBuilder(start, h0) { SmoothKeys = true, BankAboutCentre = true, Open = true };
                a[0] = b.Arc(130.0f, 22.0f).Distance;
                a[1] = b.Straight(30.0f).Distance;
                a[2] = b.Arc(48.0f, -45.0f).Distance;
                a[3] = b.Straight(x).Distance;
                a[4] = b.Arc(48.0f, 120.0f).Distance;
                a[5] = b.Straight(36.0f).Distance;
                a[6] = b.Arc(48.0f, -90.0f).Distance;
                a[7] = b.Straight(y).Distance;
                a[8] = b.Arc(48.0f, turn - 22.0f + 45.0f - 120.0f + 90.0f - 18.0f).Distance;
                a[9] = b.Straight(50.0f).Distance;
                a[10] = b.Arc(130.0f, 18.0f).Straight(6.0f).Distance;
                return b;
            }
            Vector2 solved = TrackPathBuilder.SolveLengths((x, y) => Layout(x, y).Position, end);
            TrackPathBuilder branch = Layout(solved.X, solved.Y);
            branch.Grade(0.0f, top, 10.0f).Grade(a[3], top - 6.0f, 60.0f).Grade(a[6], top - 9.0f, 60.0f).Grade(a[9] - 20.0f, bottom, 80.0f).Grade(a[10] + 5.0f, bottom, 10.0f);
            branch.RoadWidth(0.0f, width).RoadWidth(a[10] + 5.0f, width);
            BankCorner(branch, a[1], a[2], 6.0f, 18.0f);
            BankCorner(branch, a[3], a[4], -7.0f, 20.0f);
            BankCorner(branch, a[5], a[6], 6.0f, 16.0f);
            BankCorner(branch, a[7], a[8], -7.0f, 20.0f);
            branch.Bank(a[10] + 5.0f, 0.0f);
            TrackPath walk = branch.Build("The High Walk", width, 0.0f, 1);
            walk.Forest = true;
            walk.FallPutsBack = true; // false: a car that falls off drives on from the forest floor
            path.AttachBranch(walk);
            path.Woods.WalkFrom = path.SplitBranch + 3;
            path.Woods.WalkTo = path.MeetBranch - 3;
            AddCorner(walk, a[1], a[2], -1, false);
            AddCorner(walk, a[3], a[4], 1, false);
            AddCorner(walk, a[5], a[6], -1, false);
            AddCorner(walk, a[7], a[8], 1, false);
        }

        /// <summary>Distances round Redbark Hollow where each part starts and ends.</summary>
        private class RedbarkMarks
        {
            public float Sweep, SweepEnd, Weave, WeaveEnd, Weave2, Weave2End, Weave3, Weave3End, Weave4, Weave4End, Log, LogBend, LogEnd, Fork, Creek, CreekEnd, Creek2, Creek2End;
            public float Creek3, Creek3End, Creek4, Creek4End, Join, Hair, HairEnd, Hair2, Hair2End, Lip, Down, DownEnd, Pond, PondEnd, End;
        }

        private static TrackPathBuilder RedbarkMain(float x, float y, RedbarkMarks m)
        {
            var b = new TrackPathBuilder(Vector2.Zero, 0.0f) { SmoothKeys = true, BankAboutCentre = true };
            m.Sweep = b.Straight(150.0f).Distance;
            m.SweepEnd = b.Arc(150.0f, 60.0f).Distance;
            m.Weave = b.Straight(120.0f).Distance;
            m.WeaveEnd = b.Arc(70.0f, -75.0f).Distance;
            m.Weave2 = b.Straight(34.0f).Distance;
            m.Weave2End = b.Arc(62.0f, 100.0f).Distance;
            m.Weave3 = b.Straight(34.0f).Distance;
            m.Weave3End = b.Arc(62.0f, -100.0f).Distance;
            m.Weave4 = b.Straight(34.0f).Distance;
            m.Weave4End = b.Arc(70.0f, 85.0f).Distance;
            m.Log = m.Weave4End + 40.0f;
            m.LogBend = b.Straight(140.0f).Distance;
            m.LogEnd = b.Arc(120.0f, 95.0f).Distance;
            m.Fork = b.Straight(120.0f).Distance;
            m.Creek = b.Straight(70.0f).Distance;
            m.CreekEnd = b.Arc(80.0f, -55.0f).Distance;
            m.Creek2 = b.Straight(45.0f).Distance;
            m.Creek2End = b.Arc(58.0f, 135.0f).Distance;
            m.Creek3 = b.Straight(75.0f).Distance;
            m.Creek3End = b.Arc(55.0f, -115.0f).Distance;
            m.Creek4 = b.Straight(90.0f).Distance;
            m.Creek4End = b.Arc(60.0f, 120.0f).Distance;
            m.Join = b.Straight(x).Distance;
            m.Hair = b.Straight(70.0f).Distance;
            m.HairEnd = b.Arc(36.0f, -140.0f).Distance;
            m.Hair2 = b.Straight(120.0f).Distance;
            m.Hair2End = b.Arc(38.0f, 165.0f).Distance;
            m.Lip = b.Straight(170.0f).Distance;
            m.Down = b.Straight(230.0f).Distance;
            m.DownEnd = b.Arc(110.0f, -40.0f).Distance;
            m.Pond = b.Straight(y).Distance;
            m.PondEnd = b.Arc(48.0f, 125.0f).Distance;
            m.End = b.Straight(236.0f).Distance;
            return b;
        }
    }
}
