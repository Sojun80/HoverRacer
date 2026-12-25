using Godot;

namespace HoverRacer
{
    public static partial class TrackDefinitions
    {
        // Distances are metres on the flat centreline. The scenery is aligned to this plan.
        // Keep each lip and landing on the two-metre sample grid.
        public static TrackPath RustfallCanyon()
        {
            var b = new TrackPathBuilder(Vector2.Zero, 0f) { SmoothKeys = true, BankAboutCentre = true };
            b.Straight(460f);
            b.Arc(100f, 90f);
            b.Straight(920f);
            b.Arc(78f, 135f);
            b.Straight(105f);
            b.Arc(75f, -90f);
            b.Straight(85f);
            b.Arc(65f, 135f);
            b.Straight(230f);
            b.Arc(53f, -180f);
            b.Straight(210f);
            b.Arc(86f, 90f);
            b.Straight(364.965f);
            b.Arc(112f, 90f);
            b.Arc(90f, 30f);
            b.Straight(60f);
            b.Arc(80f, -60f);
            b.Straight(60f);
            b.Arc(90f, 30f);
            b.Straight(583.18f);
            b.Arc(59f, 140f);
            b.Straight(110f);
            b.Arc(84f, -100f);
            b.Straight(160f);
            b.Arc(100f, 50f);
            b.Straight(110.445f);

            b.Grade(0f, 50f, 50f);
            b.Grade(154f, 50f, 58f);
            b.Grade(228f, 58.14f, 0f);
            b.Grade(262f, 53.64f, 0f);
            b.Grade(410f, 53.64f, 72f);
            b.Grade(620f, 70f, 80f);
            b.Grade(928f, 70f, 80f);
            b.Grade(984f, 71.4f, 42f);
            b.Grade(1044f, 81f, 0f);
            b.Grade(1098f, 73f, 0f);
            b.Grade(1250f, 73f, 78f);
            b.Grade(1320f, 70f, 56f);
            b.Grade(1500f, 70f, 90f);
            b.Grade(1820f, 39f, 116f);
            b.Grade(2080f, 56f, 90f);
            b.Grade(2410f, 38f, 96f);
            b.Grade(2600f, 44f, 80f);
            b.Grade(2900f, 65f, 84f);
            b.Grade(3230f, 65f, 90f);
            b.Grade(3500f, 88f, 100f);
            b.Grade(3800f, 69f, 98f);
            b.Grade(4010f, 51f, 116f);
            b.Grade(4108f, 52f, 48f);
            b.Grade(4168f, 59.2f, 0f);
            b.Grade(4206f, 54.2f, 0f);
            b.Grade(4370f, 54.2f, 82f);
            b.Grade(4620f, 36f, 90f);
            b.Grade(4890f, 50f, 84f); // The closed loop returns to the zero key here.

            b.RoadWidth(0f, 24f);
            b.RoadWidth(162f, 24f);
            b.RoadWidth(228f, 22f);
            b.RoadWidth(262f, 24f);
            b.RoadWidth(358f, 22f);
            b.RoadWidth(460f, 22f);
            b.RoadWidth(610f, 22f);
            b.RoadWidth(708f, 28f);
            b.RoadWidth(764f, 28f);
            b.RoadWidth(922f, 22f);
            b.RoadWidth(1044f, 22f);
            b.RoadWidth(1098f, 22f);
            b.RoadWidth(1210f, 22f);
            b.RoadWidth(1360f, 28f);
            b.RoadWidth(1430f, 28f);
            b.RoadWidth(1540f, 22f);
            b.RoadWidth(1780f, 21f);
            b.RoadWidth(2028f, 19f);
            b.RoadWidth(2220f, 22f);
            b.RoadWidth(2410f, 26f);
            b.RoadWidth(2580f, 26f);
            b.RoadWidth(2820f, 22f);
            b.RoadWidth(3360f, 22f);
            b.RoadWidth(3510f, 19f);
            b.RoadWidth(3762f, 19f);
            b.RoadWidth(3950f, 23f);
            b.RoadWidth(4168f, 23f);
            b.RoadWidth(4206f, 20f);
            b.RoadWidth(4310f, 22f);
            b.RoadWidth(4420f, 23f);
            b.RoadWidth(4620f, 21f);
            b.RoadWidth(4920f, 24f);
            b.RoadWidth(5104f, 24f);

            b.Ledge(228f, 262f, 196f, 34f, 165);
            b.Ledge(1044f, 1098f, 228f, 822f, 200);
            b.Ledge(4168f, 4206f, 172f, 3900f, 175);

            var bends = new (float Start, float End, float Bank, bool Brake)[]
            {
                (460f, 617.08f, -5f, false),
                (1537.08f, 1720.863f, -8f, false),
                (1825.863f, 1943.673f, 8f, false),
                (2028.673f, 2181.825f, -8f, true),
                (2411.825f, 2578.33f, 10f, true),
                (2788.33f, 2923.418f, -8f, false),
                (3288.383f, 3511.436f, -5f, false),
                (3571.436f, 3655.212f, 8f, false),
                (3715.212f, 3762.336f, -5f, false),
                (4345.516f, 4489.68f, -10f, true),
                (4599.68f, 4746.288f, 8f, false),
                (4906.288f, 4993.554f, -5f, false),
            };
            TrackPath road = FinishRustfall(b, "Rustfall Waste City", 24f, bends);

            road.Checkpoints = new[]
            {
                0, At(34), At(438), At(618), At(704), At(822), At(1310), At(1444),
                At(1722), At(1944), At(2182), At(2352), At(2580), At(2790), At(2924),
                At(3170), At(3464), At(3656), At(3900), At(4344), At(4490), At(4746), At(4994)
            };

            // Long left, short right. The left lane needs enough speed to clear the runoff.
            RustPad(road, 200, -6, 7);
            RustPad(road, 298, 6, 8);
            RustPad(road, 342, -7, 8);
            RustPad(road, 628, 3, 8);
            RustPad(road, 1006, -5, 8);
            RustPad(road, 1180, 6, 8);
            RustPad(road, 1450, -6, 8);
            RustPad(road, 1738, 4, 7);
            RustPad(road, 2230, -4, 8);
            RustPad(road, 2670, 4, 7);
            RustPad(road, 2970, -5, 8);
            RustPad(road, 3140, 4, 8);
            RustPad(road, 3870, 4, 7);
            RustPad(road, 4136, -6, 7);
            RustPad(road, 4532, -4, 8);
            RustPad(road, 5000, 4, 7);
            RustSpill(road, 266, 320, -6, 9);
            RustSpill(road, 1102, 1138, 6, 9);
            RustSpill(road, 1202, 1240, -6, 8);
            RustSpill(road, 3040, 3110, -6, 8);
            RustSpill(road, 4210, 4262, -5, 8);
            RustSpill(road, 4282, 4324, 6, 8);

            // Raised streets. A dock is slower but recoverable. Everywhere else is a drop.
            road.OpenJunctions = true;
            road.Aprons.Add(new TrackApron { From = At(1710), To = At(1816), Side = -1, Width = 7f, Drop = 0.12f });
            road.Aprons.Add(new TrackApron { From = At(2960), To = At(3110), Side = 1, Width = 8f, Drop = 0.12f });
            road.AttachBranch(SmelterRun(b));
            return road;
        }

        private static TrackPath SmelterRun(TrackPathBuilder main)
        {
            // The 16 m access road starts flush with the outside of the 28 m main road.
            (Vector2 start, float heading) = main.Pose(724f, 6f);
            var b = new TrackPathBuilder(start, heading) { Open = true, SmoothKeys = true, BankAboutCentre = true };
            b.Arc(110f, 32f);
            b.Straight(50f);
            b.Arc(110f, -32f);
            b.Straight(382.031f);
            b.Arc(110f, -32f);
            b.Straight(50f);
            b.Arc(110f, 32f);

            b.Grade(0f, 70f, 0f);
            b.Grade(108f, 70f, 58f);
            b.Grade(264f, 57f, 86f);
            b.Grade(478f, 57f, 84f);
            b.Grade(626f, 70f, 66f);
            b.Grade(744f, 70f, 0f);

            b.RoadWidth(0f, 16f);
            b.RoadWidth(744f, 16f);

            var bends = new (float Start, float End, float Bank, bool Brake)[]
            {
                (111.436f, 172.871f, 5f, false),
                (554.902f, 616.337f, 5f, false),
            };
            TrackPath road = FinishRustfall(b, "Smelter Run", 16f, bends);
            // Three short shields, each on the side of an exposed furnace feed pump.
            ShieldPump(road.LeftWalls, 236);
            ShieldPump(road.RightWalls, 368);
            ShieldPump(road.LeftWalls, 500);
            RustPad(road, 184, 3, 7);
            RustPad(road, 322, -3, 7);
            RustPad(road, 474, 3, 7);
            return road;
        }

        private static TrackPath FinishRustfall(TrackPathBuilder b, string name, float width,
            (float Start, float End, float Bank, bool Brake)[] bends)
        {
            foreach (var c in bends)
            {
                float ease = Mathf.Min(24f, (c.End - c.Start) * 0.31f);
                b.Bank(c.Start, 0f).Bank(c.Start + ease, c.Bank).Bank(c.End - ease, c.Bank).Bank(c.End, 0f);
            }

            TrackPath road = b.Build(name, width, 0f, 1);
            road.OffRoad = true;
            road.FallPutsBack = true;
            road.WallSharpTurns = false;
            road.WallTunnelEntries = false;
            road.WallHeight = 0f;
            for (int i = 0; i < road.Count; i++)
            {
                road.LeftWalls[i] = 0f;
                road.RightWalls[i] = 0f;
                road.WallHeights[i] = 0f;
            }

            foreach (var c in bends)
            {
                AddCorner(road, c.Start, c.End, c.Bank < 0f ? 1 : -1, c.Brake);
                if (c.Brake)
                {
                    road.BrakeBoards.Add(At(c.Start));
                }
            }
            return road;
        }

        private static void ShieldPump(System.Collections.Generic.List<float> edge, int centre)
        {
            for (int i = At(centre - 4); i <= At(centre + 4); i++)
            {
                edge[i] = 1.2f;
            }
        }

        private static void RustPad(TrackPath road, int start, int centre, int width)
        {
            road.Pads.Add(new BoostPad { From = At(start), Length = 8, Centre = centre, Width = width });
        }

        private static void RustSpill(TrackPath road, int start, int end, int centre, int width)
        {
            road.Patches.Add(new RoadPatch { From = At(start), To = At(end), Centre = centre, Width = width, Water = true });
        }
    }
}
