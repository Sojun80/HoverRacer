using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Shows that the road splits, early enough to choose at full speed: big arrows on the road, one per route, and a tall
    /// solid divider where the routes part, each side in its route's colour, with a board of two arrows over it.
    /// For a track with TrackPath.ForkSigns. The branch always leaves to the right.
    /// </summary>
    public static class ForkSigns
    {
        // The divider's height at its tip, where the roads have parted, and at its back.
        public const float TipTall = 2.4f, SideTall = 3.4f, BackTall = 5.0f;
        public const int BackAt = 7;                    // samples from the parting to its back
        private const float Lift = 0.07f;               // of the painted arrows, as for boost pads
        private const float Long = 13.0f, Turn = 2.6f;  // of an arrow on the road: metres, and how far its head swings over
        private static readonly int[] ArrowsBefore = { 49, 32, 15 }; // samples before the parting where they start
        private static readonly Color White = new Color(0.95f, 0.96f, 1.0f), Post = new Color(0.16f, 0.13f, 0.12f);

        /// <summary>The divider's corners on the ground, from the tip: tip, main road's side, branch's side, and the two at the back.</summary>
        public static Vector3[] Foot(TrackPath path)
        {
            (Vector3 tip, Vector3 main, Vector3 side, Vector3 _, float _) = path.Nose(true);
            int m = path.Wrap(path.SplitMain + BackAt), k = path.Branch.Wrap(path.SplitBranch + BackAt);
            return new[] { tip, main, side, path.Points[m] + path.Rights[m] * path.HalfWidth(m), path.Branch.Points[k] - path.Branch.Rights[k] * path.Branch.HalfWidth(k) };
        }

        public static float TallAt(int corner) => corner == 0 ? TipTall : (corner < 3 ? SideTall : BackTall);

        /// <summary>The divider as a solid block, for TrackBuilder.</summary>
        public static Vector3[] Solid(TrackPath path)
        {
            var points = new List<Vector3>();
            Vector3[] foot = Foot(path);
            for (int n = 0; n < foot.Length; n++) { points.Add(foot[n] + Vector3.Down); points.Add(foot[n] + Vector3.Up * TallAt(n)); }
            return points.ToArray();
        }

        public static void Add(Node3D parent, TrackPath path, Color main, Color branch)
        {
            SurfaceTool glow = CoastKit.Begin(), paint = CoastKit.Begin();
            Color left = Bright(main), right = Bright(branch);
            foreach (int before in ArrowsBefore)
            {
                int i = path.SplitMain - before;
                float half = path.HalfWidth(i);
                RoadArrow(glow, path, i, -half * 0.5f, -Turn, left);
                RoadArrow(glow, path, i, half * 0.5f, Turn, right);
            }

            Divider(glow, paint, path, main, branch);
            parent.AddChild(new ForkGuide(path));
            CoastKit.Show(parent, "ForkSigns", glow, CoastKit.Glow());
            CoastKit.Show(parent, "ForkDivider", paint, CoastKit.Paint(), true);
        }

        private static Color Bright(Color c) => c.Lerp(White, 0.25f) * 1.15f;

        /// <summary>One arrow painted on the road: a shaft that bends over, and a head.</summary>
        private static void RoadArrow(SurfaceTool st, TrackPath path, int from, float centre, float turn, Color color)
        {
            Vector3 On(float ahead, float across)
            {
                int i = from + Mathf.FloorToInt(ahead / TrackPath.Step);
                float f = ahead / TrackPath.Step - Mathf.Floor(ahead / TrackPath.Step);
                return path.SurfacePoint(i, across, Lift).Lerp(path.SurfacePoint(i + 1, across, Lift), f);
            }

            // Along the bend: the middle of the arrow at u (0 to 1), and the way it goes there.
            Vector2 At(float u) => new Vector2(Long * u, centre + turn * u * u);
            Vector2 Side(float u) { var way = new Vector2(Long, 2.0f * turn * u).Normalized(); return new Vector2(-way.Y, way.X); }
            const float neck = 0.64f, shaft = 0.95f, head = 2.7f;
            const int parts = 9;
            for (int n = 0; n < parts; n++)
            {
                float u = neck * n / parts, v = neck * (n + 1) / parts;
                Vector2 a = At(u) - Side(u) * shaft, b = At(u) + Side(u) * shaft, c = At(v) + Side(v) * shaft, d = At(v) - Side(v) * shaft;
                CoastKit.Quad(st, On(a.X, a.Y), On(b.X, b.Y), On(c.X, c.Y), On(d.X, d.Y), color);
            }

            for (int n = 0; n < 4; n++)
            {
                float u = Mathf.Lerp(neck, 1.0f, n / 4.0f), v = Mathf.Lerp(neck, 1.0f, (n + 1) / 4.0f), wide = head * (1.0f - n / 4.0f), less = head * (1.0f - (n + 1) / 4.0f);
                Vector2 a = At(u) - Side(u) * wide, b = At(u) + Side(u) * wide, c = At(v) + Side(v) * less, d = At(v) - Side(v) * less;
                CoastKit.Quad(st, On(a.X, a.Y), On(b.X, b.Y), On(c.X, c.Y), On(d.X, d.Y), color);
            }
        }

        private static void Divider(SurfaceTool glow, SurfaceTool paint, TrackPath path, Color main, Color branch)
        {
            Vector3[] foot = Foot(path);
            Vector3 Top(int n) => foot[n] + Vector3.Up * TallAt(n);
            // The two sides, each in stripes of its route's colour and white.
            foreach (var (a, b, c, color) in new[] { (0, 1, 3, main), (0, 2, 4, branch) })
            {
                foreach (var (p, q, parts) in new[] { (a, b, 3), (b, c, 5) })
                {
                    for (int n = 0; n < parts; n++)
                    {
                        float f = n / (float)parts, g = (n + 1) / (float)parts;
                        CoastKit.Quad(glow, foot[p].Lerp(foot[q], f), Top(p).Lerp(Top(q), f), Top(p).Lerp(Top(q), g), foot[p].Lerp(foot[q], g), (n + (p == a ? 0 : 1)) % 2 == 0 ? Bright(color) : White);
                    }
                }
            }

            // Snow on top, and the back closed.
            CoastKit.Triangle(paint, Top(0), Top(1), Top(2), White, White, White);
            CoastKit.Quad(paint, Top(1), Top(3), Top(4), Top(2), White);
            CoastKit.Quad(paint, foot[3], Top(3), Top(4), foot[4], White);

            // The board: half for each route, over the cars' heads and square to the road.
            Vector3 along = CoastKit.Flat(path.Tangents[path.Wrap(path.SplitMain - 4)]), right = along.Cross(Vector3.Up), middle = (foot[1] + foot[2]) * 0.5f;
            const float under = 4.6f, wide = 6.4f, tall = 4.0f;
            Vector3 P(float x, float y, float off) => middle + right * x + Vector3.Up * (under + y) - along * off;
            foreach (float s in new[] { -1.0f, 1.0f })
            {
                Color color = s < 0.0f ? main : branch;
                CoastKit.Quad(glow, P(0, 0, 0), P(0, tall, 0), P(s * wide, tall, 0), P(s * wide, 0, 0), color);
                const float mid = tall * 0.5f, near = 1.0f, neck = 3.4f, tip = 5.8f;
                CoastKit.Quad(glow, P(s * near, mid - 0.55f, 0.1f), P(s * near, mid + 0.55f, 0.1f), P(s * neck, mid + 0.55f, 0.1f), P(s * neck, mid - 0.55f, 0.1f), White);
                CoastKit.Triangle(glow, P(s * neck, mid - 1.6f, 0.1f), P(s * neck, mid + 1.6f, 0.1f), P(s * tip, mid, 0.1f), White, White, White);
                SnowScenery.AddBox(paint, CoastKit.Standing(P(s * 0.7f, -under - 0.5f, -0.4f), along, 0.45f, under + tall + 0.5f, 0.45f), Post);
            }

            SnowScenery.AddBox(paint, CoastKit.Standing(P(0, tall, -0.1f), along, wide * 2.0f + 0.4f, 0.4f, 0.8f), White);
        }
    }

    /// <summary>
    /// A car heading straight for the divider's tip would stop dead on it. This eases it over to the nearer side on the
    /// last few metres, just far enough that it brushes along instead.
    /// </summary>
    public partial class ForkGuide : Node3D
    {
        private const float Before = 30.0f, Wide = 1.7f; // metres ahead of the tip, and to each side of it
        private readonly Vector3 _tip, _along, _right;

        public ForkGuide(TrackPath path)
        {
            Name = "ForkGuide";
            _tip = path.Nose(true).tip;
            _along = path.Tangents[path.Wrap(path.SplitMain - 3)];
            _right = path.Rights[path.Wrap(path.SplitMain - 3)];
        }

        public override void _PhysicsProcess(double delta)
        {
            foreach (Node node in GetTree().GetNodesInGroup(LooseItems.Cars))
            {
                if (node is not HoverCraft car) continue;
                Vector3 off = car.GlobalPosition - _tip, v = car.LinearVelocity;
                float ahead = -off.Dot(_along), x = off.Dot(_right), speed = v.Dot(_along), across = v.Dot(_right);
                if (ahead < 0.0f || ahead > Before || speed < 5.0f || Mathf.Abs(off.Y) > 4.0f) continue;
                float time = Mathf.Max(ahead - 2.0f, 1.0f) / speed, lands = x + across * time; // how far beside the tip it will be there
                if (Mathf.Abs(lands) >= Wide) continue;
                float side = lands < 0.0f ? -1.0f : 1.0f, more = (side * Wide - lands) / time;
                car.Shove(_right * Mathf.Clamp(more, -14.0f, 14.0f) * Mathf.Min(1.0f, 12.0f * (float)delta));
            }
        }
    }
}
