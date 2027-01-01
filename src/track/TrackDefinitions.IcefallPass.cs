using Godot;

namespace HoverRacer
{
    public static partial class TrackDefinitions
    {
        /// <summary>
        /// Icefall Pass: a clockwise winter lap over a mountain. In order: the village
        /// straight, a climb through the pines, two drift hairpins, a ridge with a jump
        /// over a crevasse, then the Chute, an ice run of three linked bends whose walls
        /// you ride up. It spills out at a fork. The main route sweeps across a frozen
        /// lake, all ice; the alternate route is a second, tighter ice run through a cave
        /// under the glacier. They meet for the climb over the moraine, and the lap ends
        /// in the Bowl, one long ice wall round the ski stadium.
        /// </summary>
        public static TrackPath IcefallPass()
        {
            const int left = -1, right = 1;
            const float village = 50.0f, lake = 42.0f;

            var m = new IcefallMarks();
            Vector2 solved = TrackPathBuilder.SolveLengths((x, y) => IcefallMain(x, y, m).Position, Vector2.Zero);
            TrackPathBuilder b = IcefallMain(solved.X, solved.Y, m);

            // The jump: off the end of the ridge, over the crevasse, on to the slope that runs
            // down into the Chute. The slope falls about as fast as a flying craft does.
            float lip = At(m.Jump + 46.0f) * TrackPath.Step, landing = lip + CrevasseGap;
            const float kick = 0.16f, slope = -0.12f, edge = village + 68.0f;

            b.Grade(0.0f, village, 60.0f)
                .Grade(m.Pines + 10.0f, village + 1.0f, 60.0f)
                .Grade(m.Hairpin - 20.0f, village + 20.0f, 60.0f)
                .Grade(m.HairpinEnd + 10.0f, village + 28.0f, 50.0f)
                .Grade(m.Hairpin2 - 10.0f, village + 44.0f, 50.0f)
                .Grade(m.Hairpin2End + 10.0f, village + 50.0f, 50.0f)
                .Grade(lip - 60.0f, edge - kick * 60.0f, 70.0f)
                .Grade(lip, edge, 0.0f)
                .Grade(landing, edge - 5.0f, 0.0f)
                .Grade(m.Chute - 60.0f, edge - 5.0f + slope * (m.Chute - 60.0f - landing), 60.0f)
                .Grade(m.ChuteEnd + 60.0f, lake + 2.0f, 160.0f)
                .Grade(m.ChuteEnd + 120.0f, lake, 60.0f)
                .Grade(m.Join + 40.0f, lake, 70.0f)
                .Grade(m.Moraine3 - 10.0f, lake + 21.0f, 120.0f)
                .Grade(m.Moraine3End + 40.0f, lake + 19.0f, 60.0f)
                .Grade(m.Dogleg + 10.0f, village + 4.0f, 90.0f)
                .Grade(m.Bowl, village + 2.0f, 60.0f)
                .Grade(m.End - 40.0f, village, 60.0f);

            b.RoadWidth(0.0f, 26.0f).RoadWidth(m.Pines - 40.0f, 24.0f)
                .RoadWidth(m.PinesEnd, 19.0f).RoadWidth(m.Hairpin - 50.0f, 18.0f)
                .RoadWidth(m.Hairpin + 10.0f, 25.0f).RoadWidth(m.HairpinEnd, 25.0f)
                .RoadWidth(m.HairpinEnd + 50.0f, 18.0f).RoadWidth(m.Hairpin2 - 45.0f, 18.0f)
                .RoadWidth(m.Hairpin2 + 10.0f, 25.0f).RoadWidth(m.Hairpin2End, 25.0f)
                .RoadWidth(m.Hairpin2End + 60.0f, 18.0f).RoadWidth(lip - 60.0f, 18.0f)
                .RoadWidth(lip, 22.0f).RoadWidth(landing - 2.0f, 32.0f).RoadWidth(landing + 50.0f, 32.0f)
                .RoadWidth(m.Chute - 80.0f, 24.0f).RoadWidth(m.ChuteEnd + 110.0f, 24.0f)
                .RoadWidth(m.Fork, 30.0f).RoadWidth(m.Fork + 20.0f, 30.0f)
                .RoadWidth(m.Lake + 20.0f, 34.0f).RoadWidth(m.LakeMid, 32.0f).RoadWidth(m.LakeTurn, 27.0f).RoadWidth(m.LakeEnd, 27.0f)
                .RoadWidth(m.Join - 15.0f, 30.0f).RoadWidth(m.Join + 6.0f, 30.0f)
                .RoadWidth(m.Moraine, 20.0f).RoadWidth(m.Moraine2, 18.0f).RoadWidth(m.Moraine2End, 18.0f)
                .RoadWidth(m.Moraine3End, 17.0f).RoadWidth(m.Dogleg, 18.0f).RoadWidth(m.DoglegEnd, 20.0f)
                .RoadWidth(m.Bowl - 60.0f, 22.0f).RoadWidth(m.BowlEnd + 100.0f, 26.0f).RoadWidth(m.End + 10.0f, 26.0f);

            BankCorner(b, m.Pines, m.PinesEnd, -6.0f, 25.0f);
            BankCorner(b, m.Hairpin, m.HairpinEnd, 9.0f, 26.0f);
            BankCorner(b, m.Hairpin2, m.Hairpin2End, -9.0f, 26.0f);
            BankCorner(b, m.Lake, m.LakeMid, -3.0f, 45.0f);
            BankCorner(b, m.LakeTurn + 8.0f, m.LakeEnd, -5.0f, 24.0f);
            BankCorner(b, m.Moraine, m.MoraineEnd, 5.0f, 22.0f);
            BankCorner(b, m.Moraine2, m.Moraine2End, -8.0f, 22.0f);
            BankCorner(b, m.Moraine3, m.Moraine3End, 5.0f, 20.0f);
            BankCorner(b, m.Dogleg, m.DoglegEnd, 6.0f, 22.0f);
            b.Bank(m.End + 10.0f, 0.0f);

            // The Chute. The outside wall of each bend ends about where it is upright, a little
            // above where a clean line runs, and there is nothing over it: too fast without
            // steering in, a slide the wrong way or a push up the wall, and you fly off. The inside
            // one is low. It stays up well past each bend, since the craft needs a moment to come down.
            const float high = 100.0f, low = 38.0f, both = 72.0f, bowl = 96.0f;
            b.Tube(m.Chute - 82.0f, 12.0f, 0.0f, 0.0f)
                .Tube(m.Chute - 28.0f, 4.5f, both, both)
                .Tube(m.Chute + 12.0f, 4.0f, high, low)
                .Tube(m.Bend1End + 4.0f, 4.0f, high, both)
                .Tube(m.Bend2 + 8.0f, 4.0f, both, high)
                .Tube(m.Bend2 + 40.0f, 4.0f, low, high)
                .Tube(m.Bend2End + 4.0f, 4.0f, both, high)
                .Tube(m.Bend3 + 8.0f, 4.0f, high, both)
                .Tube(m.Bend3 + 40.0f, 4.0f, high, low)
                .Tube(m.ChuteEnd + 40.0f, 4.0f, high, low)
                .Tube(m.ChuteEnd + 80.0f, 4.0f, 88.0f, 40.0f)
                .Tube(m.ChuteEnd + 106.0f, 5.0f, 45.0f, 40.0f)
                .Tube(m.ChuteEnd + 130.0f, 12.0f, 0.0f, 0.0f);

            // The Bowl: one wall, all the way round the outside, and as open at the top.
            b.Tube(m.Bowl - 62.0f, 11.0f, 0.0f, 0.0f)
                .Tube(m.Bowl - 14.0f, 6.0f, 65.0f, 12.0f)
                .Tube(m.Bowl + 22.0f, 5.5f, bowl, 12.0f)
                .Tube(m.BowlEnd + 40.0f, 5.5f, bowl, 12.0f)
                .Tube(m.BowlEnd + 80.0f, 5.5f, 82.0f, 10.0f)
                .Tube(m.BowlEnd + 124.0f, 5.5f, 45.0f, 30.0f)
                .Tube(m.BowlEnd + 158.0f, 13.0f, 0.0f, 0.0f);

            b.Ledge(lip, landing, 190.0f, m.Hairpin2End + 6.0f, 130);

            TrackPath path = b.Build("Icefall Pass", 22.0f, 0.0f, 1);
            path.Snow = true;
            path.OffRoad = true;
            path.OpenRuns = true;
            path.OutOfPlay = p => false; // no fence line, but quick help for a car that is lost off the road
            path.Checkpoints = new[]
            {
                0, At(m.PinesEnd), Middle(m.Hairpin, m.HairpinEnd), At(m.HairpinEnd), Middle(m.Hairpin2, m.Hairpin2End), At(m.Hairpin2End), At(landing + 60.0f), At(m.Bend1End), At(m.Bend2End), At(m.ChuteEnd + 40.0f), At(m.Fork - 20.0f),
                Middle(m.LakeTurn, m.LakeEnd), At(m.Join + 40.0f), At(m.Moraine2 + 40.0f), At(m.Moraine3End), At(m.DoglegEnd), At(m.BowlEnd),
            };
            // The middle of each of these bends has to be driven round: clip the inside, but don't cut across.
            path.TightGates.AddRange(new[] { Middle(m.Hairpin, m.HairpinEnd), Middle(m.Hairpin2, m.Hairpin2End), Middle(m.LakeTurn, m.LakeEnd) });
            AddCorner(path, m.Pines, m.PinesEnd, right, false);
            AddCorner(path, m.Hairpin, m.HairpinEnd, left, true);
            AddCorner(path, m.Hairpin2, m.Hairpin2End, right, true);
            AddCorner(path, m.Lake, m.LakeMid, right, false);
            AddCorner(path, m.LakeTurn, m.LakeEnd, right, false);
            path.Corners[^1] = path.Corners[^1] with { Arrows = true };
            AddCorner(path, m.Moraine, m.MoraineEnd, left, false);
            AddCorner(path, m.Moraine2, m.Moraine2End, right, false);
            AddCorner(path, m.Moraine3, m.Moraine3End, left, false);
            AddCorner(path, m.Dogleg, m.DoglegEnd, left, false);
            path.BrakeBoards.Add(At(m.Hairpin));
            path.BrakeBoards.Add(At(m.Hairpin2));
            path.BrakeBoards.Add(At(m.LakeTurn));

            // Slick ice: the whole of the lake, and patches elsewhere that leave a dry line past them.
            AddIce(path, m.Fork + 72.0f, m.LakeEnd + 70.0f, 0.0f, 0.0f);
            AddIce(path, m.Pines + 12.0f, m.PinesEnd + 6.0f, 4.5f, 10.0f);          // inside of the bend through the pines
            AddIce(path, m.HairpinEnd + 25.0f, m.HairpinEnd + 85.0f, 3.5f, 9.0f);   // where a wide exit from the first hairpin ends up
            AddIce(path, m.Moraine2 + 30.0f, m.Moraine2End - 6.0f, -3.5f, 9.0f);    // outside of the moraine's big bend
            AddIce(path, m.Dogleg - 45.0f, m.DoglegEnd - 5.0f, -4.0f, 9.0f);        // inside of the dogleg

            // Boost pads up the walls. In the lane between the red and the blue line a pad early in a
            // bend is on everyone's way up; the later ones are for those who steer in and hold the lane.
            AddPad(path, m.Chute + 80.0f, left * BankLane);
            AddPad(path, m.Chute + 138.0f, left * BankLane);
            AddPad(path, m.Bend2 + 86.0f, right * BankLane);
            AddPad(path, m.Bend3 + 104.0f, left * BankLane);
            // The Bowl's wall throws a fast car above the blue line, so its middle pad waits up there.
            AddPad(path, m.Bowl + 56.0f, left * BankLane);
            AddPad(path, m.Bowl + 116.0f, left * HighLane);
            AddPad(path, m.BowlEnd + 52.0f, left * BankLane, 3.8f, 24.0f); // on to the village straight

            path.Snowfields.Lip = At(lip);
            path.Snowfields.Land = At(landing);
            path.Snowfields.LakeFrom = At(m.Fork + 10.0f);
            path.Snowfields.LakeTo = At(m.LakeEnd + 80.0f);
            path.Snowfields.LakeLevel = lake;
            path.Snowfields.Village = (At(m.End - 216.0f), At(m.Pines - 20.0f));
            path.Snowfields.Stadium = (At(m.Bowl - 20.0f), At(m.BowlEnd + 60.0f));
            path.Snowfields.Pines = (At(m.Pines - 60.0f), At(m.Hairpin2End + 80.0f));
            path.Snowfields.Snowmen = new[] { (At(m.Pines - 122.0f), 4, 32.0f), (At(m.Lake + 150.0f), 6, 54.0f) };
            // Over the road, high up and only for show: both where the road is even and a car stays down on it.
            path.Snowfields.Jumps = new[]
            {
                new SnowJump { Sample = At(m.Hairpin) - 60, Side = left, Count = 7, RunIn = 66.0f, RunOut = 74.0f },
                new SnowJump { Sample = At(m.LakeEnd + 110.0f), Side = left, Sleds = true, Count = 5, RunIn = 96.0f, RunOut = 92.0f },
            };
            path.Snowfields.Tight = (At(m.Hairpin) - 16, At(m.Hairpin2End) + 41); // no cutting across the hairpins
            path.Snowfields.Frame = new Rect2(-99.192055f, -727.39435f, 1077.8043f, 1021.3833f);
            // Closed to a straight run across: ridges with rocks and trees between the two legs of each hairpin.
            path.Snowfields.Ridges = new[]
            {
                new SnowRidge { Bend = Middle(m.Hairpin, m.HairpinEnd), From = 30, To = 46, Tall = 7.0f },
                new SnowRidge { Bend = Middle(m.Hairpin2, m.Hairpin2End), From = 27, To = 78, Tall = 9.0f },
                new SnowRidge { Bend = Middle(m.LakeTurn, m.LakeEnd), From = 34, To = 60, Tall = 3.0f },
            };
            // A trial, on the first hairpin only: no wall on the outside, and snow banked up level with the road.
            path.SideBanks.Add(new SideBank { From = At(m.Hairpin) - 30, To = At(m.HairpinEnd) + 26, Side = right, Width = 24.0f });
            // Behind the wall round the second hairpin: a ramp to jump back on for a car caught outside.
            path.WallRamps.Add(new WallRamp { From = At(m.Hairpin2) - 15, To = At(m.Hairpin2End) + 10, Side = left });
            path.ForkSigns = true;
            path.OpenMeet = true;
            AddGlacierCave(path, b, m, lake);
            return path;
        }

        private const float CrevasseGap = 34.0f;

        /// <summary>The alternate route: right at the fork, down an ice run through a cave under the glacier, and back up to the lake shore.</summary>
        private static void AddGlacierCave(TrackPath path, TrackPathBuilder main, IcefallMarks m, float top)
        {
            const float width = 14.0f;
            (Vector2 start, float startHeading) = main.Pose(m.Fork, 8.0f);
            (Vector2 end, float endHeading) = main.Pose(m.Join, 8.0f);
            float turn = Mathf.PosMod(endHeading - startHeading, 360.0f);
            var a = new float[10];
            TrackPathBuilder Layout(float x, float y)
            {
                var b = new TrackPathBuilder(start, startHeading) { SmoothKeys = true, BankAboutCentre = true, Open = true };
                a[0] = b.Arc(130.0f, 30.0f).Distance;
                a[1] = b.Straight(x).Distance;
                a[2] = b.Arc(58.0f, 105.0f).Distance;
                a[3] = b.Straight(60.0f).Distance;
                a[4] = b.Arc(58.0f, -85.0f).Distance;
                a[5] = b.Straight(40.0f).Distance;
                a[6] = b.Arc(62.0f, turn - 30.0f - 105.0f + 85.0f - 30.0f).Distance;
                a[7] = b.Straight(y).Distance;
                a[8] = b.Arc(80.0f, 30.0f).Straight(6.0f).Distance;
                return b;
            }

            Vector2 solved = TrackPathBuilder.SolveLengths((x, y) => Layout(x, y).Position, end);
            TrackPathBuilder branch = Layout(solved.X, solved.Y);
            branch.Grade(0.0f, top, 10.0f).Grade(a[0] + 40.0f, top, 50.0f)
                .Grade(a[2] + 30.0f, top - 16.0f, 100.0f).Grade(a[4], top - 16.0f, 100.0f)
                .Grade(a[6] + 20.0f, top, 70.0f).Grade(a[8] + 5.0f, top, 10.0f);
            branch.RoadWidth(0.0f, width).RoadWidth(a[8] + 5.0f, width);
            const float high = 110.0f, low = 40.0f, both = 70.0f;
            branch.Tube(a[0] + 22.0f, width * 0.5f, 0.0f, 0.0f)
                .Tube(a[1] - 4.0f, 3.5f, both, 50.0f)
                .Tube(a[1] + 26.0f, 3.5f, high, low)
                .Tube(a[2] + 6.0f, 3.5f, high, both)
                .Tube(a[3] + 8.0f, 3.5f, both, high)
                .Tube(a[4], 3.5f, both, high)
                .Tube(a[5] + 6.0f, 3.5f, high, both)
                .Tube(a[6] + 6.0f, 3.5f, high, low)
                .Tube(a[6] + 26.0f, 3.5f, high, 25.0f)
                .Tube(a[6] + 52.0f, 3.5f, 85.0f, 20.0f)
                .Tube(a[7] - 38.0f, 3.5f, 40.0f, 20.0f)
                .Tube(a[7] - 10.0f, width * 0.5f, 0.0f, 0.0f); // plain road before it meets the main one, so nothing lies on top of anything
            TrackPath cave = branch.Build("The Glacier Cave", width, 0.0f, 1);
            cave.Snow = true;
            // Only the first bend of the cave: with more speed than that its last bend throws the car out.
            AddPad(cave, a[1] + 66.0f, -BankLane);
            path.AttachBranch(cave);
            path.Snowfields.CaveFrom = At(a[1] - 6.0f);
            path.Snowfields.CaveTo = At(a[6] + 2.0f);
        }

        private static int Middle(float from, float to) { return At((from + to) * 0.5f); }

        /// <summary>Slick ice from one distance to another, `centre` metres right of the middle. No width = the whole road.</summary>
        private static void AddIce(TrackPath path, float from, float to, float centre, float width)
        {
            path.Patches.Add(new RoadPatch { From = At(from), To = At(to), Centre = centre, Width = width, Ice = true });
        }

        // Up the wall of an ice run, metres from its centre line: between the painted red line (9.4)
        // and the blue one (13.8), and just above the blue one. See SnowScenery.IceMaterial.
        private const float BankLane = 11.6f, HighLane = 16.1f;

        /// <summary>A >>> strip from this distance on, `centre` metres right of the middle along the surface.</summary>
        private static void AddPad(TrackPath path, float from, float centre, float width = 3.8f, float length = 16.0f)
        {
            path.Pads.Add(new BoostPad { From = At(from), Length = At(length), Centre = centre, Width = width });
        }

        /// <summary>Distances round Icefall Pass where each part starts and ends.</summary>
        private class IcefallMarks
        {
            public float Pines, PinesEnd, Hairpin, HairpinEnd, Hairpin2, Hairpin2End, Jump, Chute, Bend1End, Bend2, Bend2End, Bend3, ChuteEnd, Fork, Lake, LakeMid, LakeTurn, LakeEnd, Join;
            public float Moraine, MoraineEnd, Moraine2, Moraine2End, Moraine3, Moraine3End, Dogleg, DoglegEnd, Bowl, BowlEnd, End;
        }

        private static TrackPathBuilder IcefallMain(float villageStraight, float moraineStraight, IcefallMarks m)
        {
            var b = new TrackPathBuilder(new Vector2(0.0f, 0.0f), 0.0f) { SmoothKeys = true, BankAboutCentre = true };
            m.Pines = b.Straight(100.0f + villageStraight).Distance;
            m.PinesEnd = b.Arc(110.0f, 50.0f).Distance;
            m.Hairpin = b.Straight(110.0f).Distance;
            m.HairpinEnd = b.Arc(34.0f, -160.0f).Distance;
            m.Hairpin2 = b.Straight(150.0f).Distance;
            m.Hairpin2End = b.Arc(36.0f, 175.0f).Distance;
            m.Jump = b.Straight(150.0f).Distance;
            m.Chute = b.Straight(290.0f).Distance;
            m.Bend1End = b.Arc(75.0f, 110.0f).Distance;
            m.Bend2 = b.Straight(70.0f).Distance;
            m.Bend2End = b.Arc(65.0f, -140.0f).Distance;
            m.Bend3 = b.Straight(70.0f).Distance;
            m.ChuteEnd = b.Arc(80.0f, 95.0f).Distance;
            // The lake: a long easy bend that swings out wide, then a sharper one. The two straights are cut
            // so that the cave and everything after the lake stay where they are whatever the bends do.
            m.Fork = m.ChuteEnd + 170.0f;
            m.Lake = b.Straight(263.10881f).Distance;
            m.LakeMid = b.Arc(260.0f, 50.0f).Distance;
            m.LakeTurn = b.Straight(40.0f).Distance;
            m.LakeEnd = b.Arc(62.0f, 70.0f).Distance;
            m.Moraine = b.Straight(421.97121f).Distance;
            m.Join = m.Moraine - 40.0f;
            m.MoraineEnd = b.Arc(120.0f, -45.0f).Distance;
            m.Moraine2 = b.Straight(40.0f).Distance;
            m.Moraine2End = b.Arc(80.0f, 85.0f).Distance;
            m.Moraine3 = b.Straight(40.0f).Distance;
            m.Moraine3End = b.Arc(120.0f, -40.0f).Distance;
            m.Dogleg = b.Straight(moraineStraight).Distance;
            m.DoglegEnd = b.Arc(110.0f, -40.0f).Distance;
            m.Bowl = b.Straight(110.0f).Distance;
            m.BowlEnd = b.Arc(58.0f, 150.0f).Distance;
            m.End = b.Straight(236.0f).Distance; // long enough for the whole starting grid to stand on road
            return b;
        }
    }
}
