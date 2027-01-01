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
        // The divider: how tall behind its round nose and at its back, and the samples from the parting where it starts and ends.
        public const float FrontTall = 3.4f, BackTall = 5.0f;
        public const int StartAt = 2, BackAt = 8;
        private const float Round = 0.7f;               // radius of the rounding along its top
        private const int BoardAt = StartAt + 1;
        private const int Arc = 12;                     // flat pieces round the nose
        private const float Lift = 0.07f;               // of the painted arrows, as for boost pads
        private const float Long = 13.0f, Turn = 2.6f;  // of an arrow on the road: metres, and how far its head swings over
        private static readonly int[] ArrowsBefore = { 49, 32, 15 }; // samples before the parting where they start
        private static readonly Color White = new Color(0.95f, 0.96f, 1.0f), Post = new Color(0.16f, 0.13f, 0.12f);

        /// <summary>The divider's outline on the ground and its height there: up the main road's side from the back, round the nose, and back along the branch.</summary>
        private static List<(Vector3 foot, float tall)> Outline(TrackPath path)
        {
            var line = new List<(Vector3, float)>();
            float Tall(int n) => Mathf.Lerp(FrontTall, BackTall, (n - StartAt) / (float)(BackAt - StartAt));
            for (int n = BackAt; n >= StartAt; n--) line.Add((Edge(path, n, true), Tall(n)));
            (Vector3 middle, Vector3 half, Vector3 front) = Nose(path);
            for (int n = 1; n < Arc; n++)
            {
                float a = Mathf.Pi * n / Arc;
                line.Add((middle - half * Mathf.Cos(a) + front * Mathf.Sin(a), FrontTall));
            }

            for (int n = StartAt; n <= BackAt; n++) line.Add((Edge(path, n, false), Tall(n)));
            return line;
        }

        /// <summary>The road edge that the divider stands on, n samples from the parting.</summary>
        private static Vector3 Edge(TrackPath path, int n, bool main)
        {
            int m = path.Wrap(path.SplitMain + n), k = path.Branch.Wrap(path.SplitBranch + n);
            return main ? path.Points[m] + path.Rights[m] * path.HalfWidth(m) : path.Branch.Points[k] - path.Branch.Rights[k] * path.Branch.HalfWidth(k);
        }

        /// <summary>The round nose: its middle, half its width to the right, and from the middle to the very front.</summary>
        public static (Vector3 middle, Vector3 half, Vector3 front) Nose(TrackPath path)
        {
            Vector3 a = Edge(path, StartAt, true), b = Edge(path, StartAt, false), half = (b - a) * 0.5f;
            return (a + half, half, CoastKit.Flat(Vector3.Up.Cross(half)) * Mathf.Sign(-Vector3.Up.Cross(half).Dot(path.Tangents[path.SplitMain])) * half.Length() * 1.25f);
        }

        /// <summary>The divider as a solid block, for TrackBuilder.</summary>
        public static Vector3[] Solid(TrackPath path)
        {
            var points = new List<Vector3>();
            foreach (var (foot, tall) in Outline(path)) { points.Add(foot + Vector3.Down); points.Add(foot + Vector3.Up * tall); }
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

            Divider(parent, glow, paint, path, main, branch);
            parent.AddChild(new ForkGuide(path));
            CoastKit.Show(parent, "ForkSigns", glow, CoastKit.Glow());
            CoastKit.Show(parent, "ForkBoard", paint, CoastKit.Paint(), true);
        }

        /// <summary>Painted, and lit a little from inside, so it shows at night too and still looks round.</summary>
        private static ShaderMaterial Look() => new ShaderMaterial
        {
            Shader = new Shader
            {
                Code = @"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap;
void fragment() {
    vec3 c = pow(COLOR.rgb, vec3(2.2));
    if (!FRONT_FACING) NORMAL = -NORMAL;
    ALBEDO = c;
    EMISSION = c * 0.22;
    ROUGHNESS = 0.6;
}",
            },
        };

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

        private static void Divider(Node3D parent, SurfaceTool glow, SurfaceTool paint, TrackPath path, Color main, Color branch)
        {
            var line = Outline(path);
            int count = line.Count;
            SurfaceTool body = CoastKit.Begin();
            Vector3 Out(int n)
            {
                Vector3 way = line[Mathf.Min(n + 1, count - 1)].foot - line[Mathf.Max(n - 1, 0)].foot;
                return CoastKit.Flat(Vector3.Up.Cross(way)) * (Vector3.Up.Cross(way).Dot(line[n].foot - Nose(path).middle - path.Tangents[path.SplitMain] * 4.0f) < 0.0f ? -1.0f : 1.0f);
            }

            // Upright to just under the top, then rounded over: point and the way it faces, r = 0 at the foot.
            const int rings = 6;
            (Vector3 at, Vector3 face) On(int n, int r)
            {
                Vector3 out_ = Out(n);
                if (r == 0) return (line[n].foot + Vector3.Down * 0.3f, out_);
                float a = Mathf.Pi * 0.5f * (r - 1) / (rings - 1);
                return (line[n].foot - out_ * Round * (1.0f - Mathf.Cos(a)) + Vector3.Up * (line[n].tall - Round * (1.0f - Mathf.Sin(a))), out_ * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a));
            }

            void Put((Vector3 at, Vector3 face) p, Color c) { body.SetNormal(p.face); body.SetColor(c); body.AddVertex(p.at); }
            int middle_ = count / 2;
            for (int n = 0; n + 1 < count; n++)
            {
                bool left = n < middle_;
                // Stripes of each route's colour and white, 2 m along the sides and as wide round the nose.
                int from = BackAt - StartAt, stripe = n < from ? n : (n < from + Arc ? from + (n - from) * 4 / Arc : n - Arc + 4);
                Color side = (left ? stripe : 2 * from + 3 - stripe) % 2 == 1 ? (left ? main : branch) : White;
                for (int r = 0; r < rings; r++)
                {
                    Color c = r < 2 ? side : White; // snow over the top
                    Put(On(n, r), c); Put(On(n, r + 1), c); Put(On(n + 1, r + 1), c);
                    Put(On(n, r), c); Put(On(n + 1, r + 1), c); Put(On(n + 1, r), c);
                }
            }

            for (int n = 0; n < count / 2; n++)
            {
                int m = count - 1 - n;
                Vector3 a = On(n, rings).at, b = On(n + 1, rings).at, c = On(m - 1, rings).at, d = On(m, rings).at;
                foreach (Vector3 p in new[] { a, b, c, a, c, d }) Put((p, Vector3.Up), White);
            }

            Vector3 back = CoastKit.Flat(path.Tangents[path.SplitMain]);
            for (int r = 0; r < rings; r++) foreach (Vector3 p in new[] { On(0, r).at, On(0, r + 1).at, On(count - 1, r + 1).at, On(0, r).at, On(count - 1, r + 1).at, On(count - 1, r).at }) Put((p, back), White);
            CoastKit.Show(parent, "ForkDivider", body, Look(), true);

            // The board: half for each route, over the cars' heads and square to the road.
            Vector3 along = CoastKit.Flat(path.Tangents[path.Wrap(path.SplitMain - 4)]), right = along.Cross(Vector3.Up), middle = (Edge(path, BoardAt, true) + Edge(path, BoardAt, false)) * 0.5f; // its posts stand in the divider, behind the nose
            const float under = 4.9f, wide = 6.4f, tall = 4.0f;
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
    /// A car heading straight for the divider's nose would stop dead on it. This eases it over to the nearer side on the
    /// last few metres, just far enough that it brushes along instead.
    /// </summary>
    public partial class ForkGuide : Node3D
    {
        private const float Before = 30.0f; // metres ahead of the divider's nose
        private readonly float _wide;         // to each side of it
        private readonly Vector3 _tip, _along, _right;

        public ForkGuide(TrackPath path)
        {
            Name = "ForkGuide";
            (Vector3 middle, Vector3 half, Vector3 front) = ForkSigns.Nose(path);
            _tip = middle + front;
            _wide = half.Length() + 1.9f; // and half a car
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
                if (Mathf.Abs(lands) >= _wide) continue;
                float side = lands < 0.0f ? -1.0f : 1.0f, more = (side * _wide - lands) / time;
                car.Shove(_right * Mathf.Clamp(more, -14.0f, 14.0f) * Mathf.Min(1.0f, 12.0f * (float)delta));
            }
        }
    }
}
