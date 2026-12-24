using Godot;

namespace HoverRacer
{
    public static partial class TrackDefinitions
    {
        /// <summary>
        /// Riviera Keys: a sunny clockwise lap of a small island, a step easier
        /// than Midnight Skyway. In order: the harbour front, five linked slides
        /// up through the old town, the switchback, through the Grand Hotel on the
        /// hilltop, a clifftop sweeper with an open edge, a tunnel falling through
        /// the headland, and a drop off a terrace onto the beach strip to the fork.
        /// The main route hops over the sea on a long bridge and jumps its raised
        /// drawbridge; the alternate route winds through a glass tunnel under the
        /// lagoon. They meet before the lighthouse, where the last corner is a
        /// drift most of the way round its rock.
        /// </summary>
        public static TrackPath RivieraKeys()
        {
            const int left = -1, right = 1;
            const float sea = 30.0f; // height of the water; the sea bed lies below it, for the tunnel
            const float quay = sea + 5.0f, hotel = sea + 74.0f, beach = sea + 6.0f;

            var m = new RivieraMarks();
            Vector2 solved = TrackPathBuilder.SolveLengths((x, y) => RivieraMain(x, y, m).Position, Vector2.Zero);
            TrackPathBuilder b = RivieraMain(solved.X, solved.Y, m);

            // The beach drop: the road comes out of the headland on a raised terrace and falls off its end.
            float drop = m.EmergeEnd + 50.0f;
            // The raised drawbridge: a ramp to a lip, a gap over the ship channel and a lower landing.
            float lip = At(m.BridgeEnd + 90.0f) * TrackPath.Step, landing = lip + 20.0f;

            // Heights. Crests are gentle enough that a flat-out car only skims.
            b.Grade(0.0f, quay, 60.0f)
                .Grade(m.HarbourEnd - 20.0f, quay, 80.0f)
                .Grade(m.Hairpin - 6.0f, sea + 25.0f, 50.0f)
                .Grade(m.HairpinEnd + 8.0f, sea + 32.0f, 50.0f)
                .Grade(m.Terrace, sea + 54.0f, 70.0f)
                .Grade(m.Hotel - 30.0f, hotel, 110.0f)
                .Grade(m.Cliff - 10.0f, hotel, 110.0f)
                .Grade(m.CliffEnd - 50.0f, sea + 55.0f, 110.0f)
                .Grade(m.TunnelEnd - 30.0f, beach + BeachDrop, 130.0f)
                .Grade(drop, beach + BeachDrop, 4.0f)
                .Grade(drop + 26.0f, beach, 16.0f)
                .Grade(m.Fork + 115.0f, beach, 110.0f)
                .Grade(m.BridgeTurn + 80.0f, sea + 46.0f, 170.0f)
                .Grade(m.BridgeEnd - 60.0f, sea + 11.0f, 130.0f)
                .Grade(lip - 50.0f, sea + 13.0f, 40.0f)
                .Grade(lip, sea + 18.0f, 0.0f)
                .Grade(landing, sea + 15.0f, 0.0f)
                .Grade(landing + 110.0f, sea + 13.0f, 90.0f)
                .Grade(m.Dogleg + 10.0f, sea + 28.0f, 120.0f)
                .Grade(m.DoglegEnd - 30.0f, sea + 7.0f, 100.0f)
                .Grade(m.Light, sea + 7.0f, 60.0f)
                .Grade(m.LightEnd, sea + 7.0f, 60.0f)
                .Grade(m.End - 60.0f, quay, 50.0f);

            // Widths: open where it is fast, close where it winds between houses.
            b.RoadWidth(0.0f, 26.0f).RoadWidth(m.Harbour - 40.0f, 26.0f)
                .RoadWidth(m.HarbourEnd, 21.0f).RoadWidth(m.Town1, 20.0f).RoadWidth(m.Town5End, 20.0f)
                .RoadWidth(m.Hairpin + 10.0f, 24.0f).RoadWidth(m.HairpinEnd, 24.0f)
                .RoadWidth(m.HairpinEnd + 60.0f, 16.0f).RoadWidth(m.Terrace - 10.0f, 17.0f)
                .RoadWidth(m.Terrace + 50.0f, 22.0f).RoadWidth(m.TerraceEnd, 22.0f)
                .RoadWidth(m.Hotel - 10.0f, 18.0f).RoadWidth(m.HotelEnd + 10.0f, 18.0f)
                .RoadWidth(m.Cliff, 24.0f).RoadWidth(m.CliffEnd, 24.0f)
                .RoadWidth(m.Tunnel + 40.0f, 18.0f).RoadWidth(m.TunnelEnd - 30.0f, 18.0f)
                .RoadWidth(m.TunnelEnd + 80.0f, 28.0f).RoadWidth(m.Fork - 60.0f, 28.0f)
                .RoadWidth(m.Fork, 30.0f).RoadWidth(m.Fork + 20.0f, 30.0f)
                .RoadWidth(m.Fork + 110.0f, 20.0f).RoadWidth(m.BridgeEnd - 40.0f, 20.0f)
                .RoadWidth(lip, 21.0f).RoadWidth(landing - 2.0f, 28.0f).RoadWidth(landing + 60.0f, 26.0f)
                .RoadWidth(m.Dogleg - 40.0f, 17.0f).RoadWidth(m.Join - 90.0f, 17.0f)
                .RoadWidth(m.Join - 15.0f, 28.0f).RoadWidth(m.Join + 4.0f, 28.0f)
                .RoadWidth(m.Light, 26.0f).RoadWidth(m.LightEnd, 26.0f).RoadWidth(m.End + 10.0f, 26.0f);

            BankCorner(b, m.Quay, m.Quay2, 4.0f, 25.0f);
            BankCorner(b, m.Quay3, m.QuayEnd, -4.0f, 25.0f);
            BankCorner(b, m.Harbour, m.HarbourEnd, -9.0f, 30.0f);
            BankCorner(b, m.Town1, m.Town1End, 6.0f, 9.0f);
            BankCorner(b, m.Town2, m.Town2End, -7.0f, 11.0f);
            BankCorner(b, m.Town3, m.Town3End, 7.0f, 11.0f);
            BankCorner(b, m.Town4, m.Town4End, -7.0f, 11.0f);
            BankCorner(b, m.Town5, m.Town5End, 6.0f, 9.0f);
            BankCorner(b, m.Hairpin, m.HairpinEnd, 10.0f, 22.0f);
            BankCorner(b, m.Terrace, m.TerraceEnd, -11.0f, 35.0f);
            BankCorner(b, m.Kink, m.KinkEnd, 6.0f, 25.0f);
            BankCorner(b, m.Cliff, m.CliffEnd, -8.0f, 45.0f);
            BankCorner(b, m.Tunnel, m.TunnelEnd, 9.0f, 40.0f);
            BankCorner(b, m.Emerge, m.EmergeEnd, -8.0f, 35.0f);
            BankCorner(b, m.Bridge, m.BridgeLeft, 5.0f, 18.0f);
            BankCorner(b, m.BridgeTurn, m.BridgeEnd, -9.0f, 45.0f);
            BankCorner(b, m.Dogleg, m.DoglegEnd - 45.0f, 7.0f, 30.0f);
            BankCorner(b, m.Light, m.LightEnd, -11.0f, 35.0f);
            b.Bank(m.End + 10.0f, 0.0f);

            float openFrom = m.Cliff + 40.0f, openTo = m.CliffEnd - 50.0f;
            float sandFrom = m.EmergeEnd + 50.0f, sandTo = m.Fork - 90.0f;
            b.Fence(0.0f, m.End - 1.0f, 8.0f)
                .Fence(m.Hairpin - 30.0f, m.HairpinEnd + 40.0f, 11.0f)
                .Fence(m.Fork + 60.0f, m.Join, 13.0f)
                .Fence(m.Light - 20.0f, m.LightEnd + 60.0f, 13.0f)
                .SideWall(openFrom, openTo, left, 0.0f)
                .SideWall(sandFrom, sandTo, left, 0.0f);

            b.Ledge(lip, landing, 120.0f, lip - 70.0f, 100);

            TrackPath path = b.Build("Riviera Keys", 24.0f, 0.0f, 1);
            path.Coast = true;
            path.OffRoad = true; // drive on the land beside the road; barriers only round buildings, at sharp turns and into tunnels
            path.WallSharpTurns = true;
            path.WallTunnelEntries = true;
            path.WaterLevel = sea;
            path.Checkpoints = new[]
            {
                0, At(m.HarbourEnd + 6.0f), At(m.Town2End), At(m.Town4End), At(m.HairpinEnd + 20.0f), At(m.TerraceEnd), At(m.HotelEnd + 20.0f), At(m.Cliff + 10.0f), At(m.CliffEnd - 20.0f),
                At(m.TunnelEnd + 10.0f), At(m.EmergeEnd + 90.0f), At(m.Fork - 40.0f), At(m.BridgeTurn + 60.0f), At(m.BridgeEnd), At(m.Join + 30.0f),
            };
            AddCorner(path, m.Harbour, m.HarbourEnd, right, false);
            AddCorner(path, m.Town1, m.Town1End, left, false);
            AddCorner(path, m.Town2, m.Town2End, right, false);
            AddCorner(path, m.Town3, m.Town3End, left, false);
            AddCorner(path, m.Town4, m.Town4End, right, false);
            AddCorner(path, m.Town5, m.Town5End, left, false);
            AddCorner(path, m.Hairpin, m.HairpinEnd, left, true);
            AddCorner(path, m.Terrace, m.TerraceEnd, right, false);
            AddCorner(path, m.Kink, m.KinkEnd, left, false);
            AddCorner(path, m.Cliff, openFrom, right, false);
            AddCorner(path, m.Tunnel, m.TunnelEnd, left, false);
            AddCorner(path, m.Emerge, m.EmergeEnd, right, false);
            AddCorner(path, m.BridgeTurn, m.BridgeEnd, right, false);
            AddCorner(path, m.Dogleg, m.DoglegEnd, left, false);
            AddCorner(path, m.Light, m.LightEnd, right, true);
            path.BrakeBoards.Add(At(m.Light));

            // Somewhere to slide onto at the open edges: a paved lookout, and the sand.
            path.Aprons.Add(new TrackApron { From = At(openFrom) - 2, To = At(openTo) + 2, Side = left, Width = 8.0f, Drop = 0.25f });
            path.Aprons.Add(new TrackApron { From = At(sandFrom) - 2, To = At(sandTo) + 2, Side = left, Width = 26.0f, Drop = 0.25f });

            // A few patches on the road, each leaving a clean line past it.
            AddPatch(path, m.Harbour - 150.0f, m.Harbour - 95.0f, 6.5f, 9.0f, true);       // puddle on the marina straight, right side
            AddPatch(path, m.HotelEnd + 12.0f, m.HotelEnd + 40.0f, 3.5f, 7.0f, true);      // fountain spill leaving the hotel
            AddPatch(path, m.EmergeEnd + 140.0f, m.EmergeEnd + 210.0f, -8.0f, 11.0f, false); // sand blown onto the beach strip, beach side
            AddPatch(path, m.LightEnd + 15.0f, m.LightEnd + 55.0f, -6.0f, 9.0f, true);     // sea spray past the lighthouse, outside

            AddLagoon(path, b, m, beach);
            AddPlace(path, CoastKind.Quay, "", m.LightEnd + 30.0f - m.End, m.Harbour - 10.0f);
            AddPlace(path, CoastKind.Village, "", m.Harbour + 40.0f, m.Hotel - 14.0f);
            AddPlace(path, CoastKind.GrandHotel, "GRAND RIVIERA", m.Hotel, m.HotelEnd);
            AddPlace(path, CoastKind.Lookout, "", openFrom, openTo);
            AddPlace(path, CoastKind.Tunnel, "HEADLAND TUNNEL", m.Tunnel + 34.0f, m.TunnelEnd - 36.0f);
            AddPlace(path, CoastKind.Beach, "", m.EmergeEnd - 10.0f, m.Fork - 20.0f);
            AddPlace(path, CoastKind.Bridge, "", m.Fork + 120.0f, m.DoglegEnd - 40.0f);
            // Driven through and under. Small places inside the bigger ones above.
            AddPlace(path, CoastKind.TownGate, "PORTO VECCHIO", m.HarbourEnd + 2.0f, m.HarbourEnd + 10.0f);
            AddPlace(path, CoastKind.OverHouse, "", m.Town5End + 10.0f, m.Town5End + 18.0f);
            AddPlace(path, CoastKind.OverHouse, "", m.HairpinEnd + 44.0f, m.HairpinEnd + 54.0f);
            AddPlace(path, CoastKind.Aqueduct, "", m.Town4End + 4.0f, m.HairpinEnd + 82.0f);
            AddPlace(path, CoastKind.BigWheel, "", m.EmergeEnd + 190.0f, m.EmergeEnd + 192.0f);
            AddBoulders(path, m);
            AddPlace(path, CoastKind.Lighthouse, "", m.Light, m.LightEnd);
            return path;
        }

        /// <summary>Boulders in the corner cuts: each makes the short way a choice of gaps. The lighthouse has its own.</summary>
        private static void AddBoulders(TrackPath path, RivieraMarks m)
        {
            const int left = -1, right = 1;
            void Boulder(float at, int side, float past, float size) => path.Boulders.Add(new CoastBoulder { At = At(at), Side = side, Out = past, Size = size });
            Boulder((m.Harbour + m.HarbourEnd) * 0.5f - 16.0f, right, 10.0f, 5.2f);
            Boulder((m.Harbour + m.HarbourEnd) * 0.5f + 14.0f, right, 8.0f, 4.4f);
            Boulder((m.Town2 + m.Town2End) * 0.5f, right, 9.0f, 4.8f);
            Boulder((m.Town3 + m.Town3End) * 0.5f, left, 9.5f, 5.0f);
            Boulder((m.Town4 + m.Town4End) * 0.5f, right, 9.0f, 4.6f);
            Boulder((m.Hairpin + m.HairpinEnd) * 0.5f, left, 9.0f, 5.0f);
            Boulder((m.Terrace + m.TerraceEnd) * 0.5f - 20.0f, right, 10.0f, 5.4f);
            Boulder((m.Terrace + m.TerraceEnd) * 0.5f + 18.0f, right, 9.0f, 4.6f);
            Boulder((m.Emerge + m.EmergeEnd) * 0.5f, right, 12.0f, 5.6f);
        }

        /// <summary>
        /// The alternate route: right at the fork, down through the aquarium and
        /// along a glass tunnel on the sea bed. Shorter than the bridge, but
        /// narrower and it winds.
        /// </summary>
        private static void AddLagoon(TrackPath path, TrackPathBuilder main, RivieraMarks m, float top)
        {
            const float width = 14.0f;
            const float sea = 30.0f, bed = 9.0f;
            (Vector2 start, float startHeading) = main.Pose(m.Fork + 6.0f, 8.0f);
            (Vector2 end, float endHeading) = main.Pose(m.Join, 7.0f);
            float turn = Mathf.PosMod(endHeading - startHeading, 360.0f);

            var a = new float[15];
            TrackPathBuilder Layout(float x, float y)
            {
                var b = new TrackPathBuilder(start, startHeading) { SmoothKeys = true, BankAboutCentre = true, Open = true };
                a[0] = b.Arc(140.0f, 20.0f).Distance;
                a[1] = b.Straight(x).Distance;
                a[2] = b.Arc(75.0f, 75.0f).Distance;
                a[3] = b.Straight(40.0f).Distance;
                a[4] = b.Arc(80.0f, -42.0f).Distance;
                a[5] = b.Straight(30.0f).Distance;
                a[6] = b.Arc(80.0f, 54.0f).Distance;
                a[11] = b.Straight(26.0f).Distance;                  // two more linked slides along the sea bed
                a[12] = b.Arc(66.0f, -66.0f).Distance;
                a[13] = b.Straight(26.0f).Distance;
                a[14] = b.Arc(66.0f, 66.0f).Distance;
                a[7] = b.Straight(y).Distance;
                a[8] = b.Arc(70.0f, turn - 20.0f - 75.0f + 42.0f - 54.0f - 15.0f).Distance;
                a[9] = b.Straight(110.0f).Distance;
                a[10] = b.Arc(140.0f, 15.0f).Straight(6.0f).Distance;
                return b;
            }

            Vector2 solved = TrackPathBuilder.SolveLengths((x, y) => Layout(x, y).Position, end);
            TrackPathBuilder branch = Layout(solved.X, solved.Y);
            branch.Grade(0.0f, top, 10.0f).Grade(a[0] + 78.0f, top, 112.0f)
                .Grade(a[4] - 6.0f, bed, 90.0f)
                .Grade(a[7] - 62.0f, bed, 100.0f)
                .Grade(a[9] - 62.0f, sea + 7.0f, 96.0f).Grade(a[10] + 5.0f, sea + 7.0f, 10.0f);
            branch.RoadWidth(0.0f, width).RoadWidth(a[10] + 5.0f, width);
            BankCorner(branch, a[1], a[2], -9.0f, 25.0f);
            BankCorner(branch, a[3], a[4], 8.0f, 18.0f);
            BankCorner(branch, a[5], a[6], -8.0f, 18.0f);
            BankCorner(branch, a[11], a[12], 8.0f, 18.0f);
            BankCorner(branch, a[13], a[14], -8.0f, 18.0f);
            BankCorner(branch, a[7], a[8], 9.0f, 25.0f);
            branch.Bank(a[10] + 5.0f, 0.0f);
            branch.Fence(0.0f, a[10] + 4.0f, 8.8f);

            TrackPath lagoon = branch.Build("The Lagoon", width, 0.0f, 1);
            lagoon.Coast = true;
            path.AttachBranch(lagoon);
            AddPlace(lagoon, CoastKind.Aquarium, "AQUARIUM", a[0] + 58.0f, a[0] + 112.0f);
            // Glass wherever the whole tunnel is under water; solid going down and coming up.
            int down = 0, up = lagoon.Count - 1;
            while (lagoon.Points[down].Y > sea - CoastTerrain.Ceiling - 2.5f) down++;
            while (lagoon.Points[up].Y > sea - CoastTerrain.Ceiling - 2.5f) up--;
            AddPlace(lagoon, CoastKind.Tunnel, "", a[0] + 112.0f, down * TrackPath.Step);
            AddPlace(lagoon, CoastKind.GlassTunnel, "", down * TrackPath.Step, up * TrackPath.Step);
            AddPlace(lagoon, CoastKind.Tunnel, "", up * TrackPath.Step, a[8] + 14.0f);
            AddCorner(lagoon, a[1], a[2], 1, false);
            AddCorner(lagoon, a[3], a[4], -1, false);
            AddCorner(lagoon, a[5], a[6], 1, false);
            AddCorner(lagoon, a[11], a[12], -1, false);
            AddCorner(lagoon, a[13], a[14], 1, false);
            AddCorner(lagoon, a[7], a[8], -1, true);
        }

        private static void AddPatch(TrackPath path, float from, float to, float centre, float width, bool water)
        {
            path.Patches.Add(new RoadPatch { From = At(from), To = At(to), Centre = centre, Width = width, Water = water });
        }

        private static void AddPlace(TrackPath path, CoastKind kind, string name, float from, float to)
        {
            path.Places.Add(new CoastPlace { Kind = kind, Name = name, From = At(from), To = At(to) });
        }

        private const float BeachDrop = 7.0f; // metres the road falls at the end of the terrace, onto the beach

        /// <summary>Distances round Riviera Keys where each part starts and ends.</summary>
        private class RivieraMarks
        {
            public float Harbour, HarbourEnd, Town1, Town1End, Town2, Town2End, Town3, Town3End, Town4, Town4End, Town5, Town5End, Hairpin, HairpinEnd, Terrace, TerraceEnd, Hotel, HotelEnd, Kink, KinkEnd, Cliff, CliffEnd;
            public float Tunnel, TunnelEnd, Emerge, EmergeEnd, Fork, Bridge, BridgeEnd, Dogleg, DoglegEnd, Join, Light, LightEnd, End, Quay, Quay2, Quay3, QuayEnd, BridgeLeft, BridgeTurn;
        }

        private static TrackPathBuilder RivieraMain(float quayStraight, float bridgeStraight, RivieraMarks m)
        {
            var b = new TrackPathBuilder(new Vector2(0.0f, 0.0f), 0.0f) { SmoothKeys = true, BankAboutCentre = true };
            m.Quay = b.Straight(90.0f).Distance;
            m.Quay2 = b.Arc(230.0f, -24.0f).Distance;            // follows the marina round
            m.Quay3 = b.Straight(30.0f).Distance;
            m.QuayEnd = b.Arc(230.0f, 24.0f).Distance;
            m.Harbour = b.Straight(quayStraight).Distance;
            m.HarbourEnd = b.Arc(72.0f, 100.0f).Distance;        // off the quay and into the old town
            m.Town1 = b.Straight(12.0f).Distance;                // the weave: five linked slides up through the old town
            m.Town1End = b.Arc(40.0f, -36.0f).Distance;
            m.Town2 = b.Straight(8.0f).Distance;
            m.Town2End = b.Arc(40.0f, 72.0f).Distance;
            m.Town3 = b.Straight(8.0f).Distance;
            m.Town3End = b.Arc(40.0f, -72.0f).Distance;
            m.Town4 = b.Straight(8.0f).Distance;
            m.Town4End = b.Arc(40.0f, 72.0f).Distance;
            m.Town5 = b.Straight(8.0f).Distance;
            m.Town5End = b.Arc(40.0f, -36.0f).Distance;
            m.Hairpin = b.Straight(36.0f).Distance;
            m.HairpinEnd = b.Arc(33.0f, -170.0f).Distance;       // the switchback
            m.Terrace = b.Straight(115.0f).Distance;
            m.TerraceEnd = b.Arc(66.0f, 145.0f).Distance;
            m.Hotel = b.Straight(40.0f).Distance;
            m.HotelEnd = b.Straight(64.0f).Distance;             // through the Grand Hotel
            m.Kink = b.Straight(36.0f).Distance;
            m.KinkEnd = b.Arc(170.0f, -30.0f).Distance;
            m.Cliff = b.Straight(40.0f).Distance;
            m.CliffEnd = b.Arc(145.0f, 110.0f).Distance;         // round the clifftop, open to the sea
            m.Tunnel = b.Straight(40.0f).Distance;
            m.TunnelEnd = b.Arc(230.0f, -45.0f).Distance;        // down through the headland
            m.Emerge = b.Straight(40.0f).Distance;
            m.EmergeEnd = b.Arc(125.0f, 70.0f).Distance;
            m.Fork = b.Straight(300.0f).Distance;                // the beach strip
            m.Bridge = b.Straight(100.0f).Distance;
            m.BridgeLeft = b.Arc(210.0f, -25.0f).Distance;       // swings out over the ship channel...
            m.BridgeTurn = b.Straight(40.0f).Distance;
            m.BridgeEnd = b.Arc(165.0f, 140.0f).Distance;        // ...and back in a long right
            m.Dogleg = b.Straight(bridgeStraight).Distance;
            m.DoglegEnd = b.Arc(150.0f, -75.0f).Distance;
            m.Join = b.Straight(100.0f).Distance;
            m.Light = b.Straight(60.0f).Distance;
            m.LightEnd = b.Arc(44.0f, 140.0f).Distance;          // round the lighthouse
            m.End = b.Straight(120.0f).Distance;
            return b;
        }
    }
}
