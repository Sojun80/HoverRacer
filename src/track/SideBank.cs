using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// A stretch beside the road with no wall, where the snow (or dirt, or sand) is banked up level with the road's edge
    /// and slopes away gently. Running wide costs time in the slow stuff, but you can always steer back on.
    /// Add them to TrackPath.SideBanks. Icefall Pass draws them so far.
    /// </summary>
    public struct SideBank
    {
        public int From, To;  // samples
        public int Side;      // -1 left, 1 right
        public float Width;   // metres from the road's edge to the foot of the slope
    }

    /// <summary>The boards with >> round the outside of a bend, for a bend without a wall to hang them on: they stand back on posts, high enough to drive under.</summary>
    public static class CornerArrows
    {
        private const float Back = 13.0f, Under = 3.2f, Wide = 6.4f, Tall = 2.6f; // metres
        private static readonly Color Red = new Color(0.90f, 0.08f, 0.07f), White = new Color(0.95f, 0.96f, 1.0f), Post = new Color(0.16f, 0.13f, 0.12f);

        /// <summary>Round every bend that asks for them or has a side bank on its outside.</summary>
        public static void Add(Node3D parent, TrackPath path)
        {
            SurfaceTool glow = CoastKit.Begin(), paint = CoastKit.Begin();
            foreach (TrackCorner c in path.Corners)
            {
                if (!c.Arrows && path.BankBeside((c.From + c.To) / 2, -c.Direction) == null) continue;
                for (int i = c.From - 4; i <= c.To + 4; i += 7) Board(path, i, -c.Direction, glow, paint);
            }

            CoastKit.Show(parent, "CornerArrows", glow, CoastKit.Glow());
            CoastKit.Show(parent, "CornerPosts", paint, CoastKit.Paint(), true);
        }

        private static void Board(TrackPath path, int i, int side, SurfaceTool glow, SurfaceTool paint)
        {
            Vector3 along = CoastKit.Flat(path.Tangents[i]), inward = CoastKit.Flat(path.Rights[i]) * -side, up = Vector3.Up;
            Vector3 middle = CoastKit.Beside(path, i, side * path.HalfWidth(i), 0.0f) - inward * Back + up * (Under + Tall * 0.5f);
            Vector3 P(float x, float y, float off) => middle + along * x + up * y + inward * off;
            const float w = Wide * 0.5f, h = Tall * 0.5f;
            CoastKit.Quad(glow, P(-w, -h, 0), P(-w, h, 0), P(w, h, 0), P(w, -h, 0), Red);
            for (int n = 0; n < 2; n++)
            {
                float tip = n * 2.7f + 0.3f;
                foreach (float s in new[] { 1.0f, -1.0f }) CoastKit.Quad(glow, P(tip, 0, 0.08f), P(tip - 1.3f, s * (h - 0.25f), 0.08f), P(tip - 2.4f, s * (h - 0.25f), 0.08f), P(tip - 1.1f, 0, 0.08f), White);
            }

            foreach (float x in new[] { -w + 0.5f, w - 0.5f })
            {
                Vector3 foot = P(x, -h - Under - 5.0f, -0.25f);
                SnowScenery.AddBox(paint, CoastKit.Standing(foot, along, 0.3f, Under + Tall + 5.0f, 0.3f), Post);
            }

            SnowScenery.AddBox(paint, CoastKit.Standing(P(0, h, -0.1f), along, 0.6f, 0.3f, Wide + 0.3f), White); // snow on top
        }
    }
}
