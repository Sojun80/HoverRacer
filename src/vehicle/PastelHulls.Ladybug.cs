using Godot;
using static HoverRacer.HullKit;
using MeshPart = HoverRacer.CraftModel.MeshPart;

namespace HoverRacer
{
    internal static partial class PastelHulls
    {
        private static readonly Color Cherry = new("#ed1746");
        private static readonly Color Onyx = new("#160f24");

        public static readonly CarShape Ladybug = new()
        {
            HalfSpan = 1.29f, WidestZ = 0.95f, RearZ = 1.83f,
            Accent = new("#ffb6d1"), Flame = new("#ff749c"),
            Jets = Mounts(0.94f, 0.49f, -0.82f, 0.96f, 0.51f, 0.96f), JetRadius = 0.135f,
            Nozzles = new[] { new CarNozzle(new(0, 0.05f, 1.83f), 0.19f, new(1.57f, 1), 0.78f) },
            Hull = (p, g, l, e) => Compact(p, g, l, e, Ladybug),
            Glitter = true
        };

        private static void LadybugCanopy(MeshPart p, MeshPart g)
        {
            // Tinted windshield tucked under a spotted red shell.
            Section[] windshield =
            {
                new(-1.08f, 0, 0.5f, 0.44f, 0.19f), new(-0.74f, 0, 0.75f, 0.79f, 0.19f),
                new(-0.33f, 0, 0.81f, 1.04f, 0.2f), new(0.16f, 0, 0.78f, 1.045f, 0.2f),
                new(0.52f, 0, 0.7f, 0.8f, 0.18f)
            };
            HullLoft.Body(g, System.Array.ConvertAll(windshield, s => s.Row()), true, (_, _) => new Color("#272241"), 0.5f);
            Section[] shell =
            {
                new(-0.31f, 0, 0.794f, 1.025f, 0.192f), new(-0.20f, 0, 0.848f, 1.098f, 0.18f),
                new(0.22f, 0, 0.87f, 1.15f, 0.18f), new(0.72f, 0, 0.83f, 1.04f, 0.18f),
                new(1.12f, 0, 0.74f, 0.77f, 0.18f), new(1.45f, 0, 0.49f, 0.38f, 0.12f)
            };
            var rows = System.Array.ConvertAll(shell, s => s.Row());
            var dome = HullLoft.Body(p, rows, true, (i, _) => i == 0 ? Onyx : Cherry, 0.5f);
            // Interpolate the same triangles on the faceted low-detail roof.
            Vector3 At(float row, float edge)
            {
                if (dome != null) return dome.At(row, edge);
                int i = Mathf.Min((int)row, rows.Length - 2), k = (int)edge;
                float t = row - i, f = edge - k;
                Vector3 a = rows[i][k], c = rows[i + 1][k + 1];
                return a.Lerp(c, Mathf.Min(f, t)) + (f > t ? (rows[i][k + 1] - a) * (f - t) : (rows[i + 1][k] - a) * (t - f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                p.Side = side;
                int n = 8 * (1 + p.Detail);
                for (int i = 0; i < n; i++)
                {
                    float a = 1 + 4f * i / n, b = 1 + 4f * (i + 1) / n;
                    Vector3 lift = Vector3.Up * 0.009f;
                    p.Quad(At(a, 0) + lift, At(a, 0.09f) + lift, At(b, 0.09f) + lift, At(b, 0) + lift, Vector3.Up, Onyx);
                }
                Spot(p, At, 1.93f, 1.03f, 0.33f, 0.49f);
                Spot(p, At, 2.34f, 2.91f, 0.35f, 0.67f);
                Spot(p, At, 3.16f, 1.66f, 0.42f, 0.68f);
                Spot(p, At, 3.74f, 3.26f, 0.27f, 0.59f);
                Spot(p, At, 4.21f, 0.98f, 0.27f, 0.55f);
            }
            p.Side = 1;
        }

        // Follow the curved panel so the spots wrap around its shoulders.
        private static void Spot(MeshPart p, System.Func<float, float, Vector3> at, float row, float edge, float length, float width)
        {
            int n = 14 + 6 * p.Detail;
            Vector3 centre = at(row, edge);
            Vector3 normal = (at(row + 0.01f, edge) - centre).Cross(at(row, edge + 0.01f) - centre).Normalized();
            Vector3 lift = normal * 0.009f;
            Vector3 Point(int i, float scale)
            {
                float a = Mathf.Tau * i / n;
                return at(row + length * Mathf.Cos(a) * scale, edge + width * Mathf.Sin(a) * scale) + lift;
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 a = Point(i, 0.52f), b = Point(i + 1, 0.52f);
                p.Tri(centre + lift, a, b, normal, Onyx);
                p.Quad(a, b, Point(i + 1, 1), Point(i, 1), normal, Onyx);
            }
        }

        private static void LadybugDetails(MeshPart p, HullLoft body, HullLoft front, HullLoft rear)
        {
            if (body != null)
            {
                Spot(p, body.At, 1.79f, 1.22f, 0.185f, 0.33f);
                Spot(p, front.At, 1.56f, 2.53f, 0.242f, 0.78f);
                Spot(p, front.At, 2.71f, 2.8f, 0.178f, 0.61f);
                Spot(p, rear.At, 2.68f, 2.13f, 0.275f, 0.82f);
                Spot(p, rear.At, 1.22f, 2.86f, 0.232f, 0.69f);
            }

            Vector3 start = new(0.29f, 0.905f, -0.22f);
            Vector3 tip = new(0.56f, 1.365f, -0.39f);
            int n = 6 + 3 * p.Detail;
            Vector3 Stem(float t) => start.BezierInterpolate(new(0.32f, 1.18f, -0.23f), new(0.42f, 1.34f, -0.32f), tip, t);
            Vector3 StemRim(float t, int k)
            {
                Vector3 axis = (Stem(t + 0.001f) - Stem(t - 0.001f)).Normalized();
                Vector3 x = axis.Cross(Vector3.Back).Normalized() * 0.023f, y = axis.Cross(x);
                return x * Mathf.Cos(Mathf.Tau * k / 8) + y * Mathf.Sin(Mathf.Tau * k / 8);
            }
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n, next = (float)(i + 1) / n;
                Vector3 a = Stem(t), b = Stem(next);
                for (int k = 0; k < 8; k++)
                {
                    Vector3 u = StemRim(t, k), v = StemRim(t, k + 1);
                    p.Quad(a + u, a + v, b + StemRim(next, k + 1), b + StemRim(next, k), u + v, Onyx);
                }
            }
            Vector3[] RingAt(float z, float radius) => Ring(tip.X, tip.Y, tip.Z + z, radius, radius, 10);
            HullLoft.Body(p, new[] { RingAt(-0.078f, 0.014f), RingAt(-0.052f, 0.062f), RingAt(0, 0.083f),
                RingAt(0.052f, 0.062f), RingAt(0.078f, 0.014f) }, true, (_, _) => Blush);
        }

        private static void Lashes(MeshPart p, Vector3 eye, Vector3 axis)
        {
            Vector3 x = Vector3.Right.Slide(axis).Normalized(), y = x.Cross(axis);
            Vector3 face = eye + axis * 0.037f;
            Vector3 Up(float angle) => x * Mathf.Sin(angle) + y * Mathf.Cos(angle);
            void Ribbon(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                p.Quad(a, b, c, d, axis, Onyx);
                p.Quad(a, b, c, d, -axis, Onyx);
            }
            int n = 10 + 6 * p.Detail;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = Up(-1.08f + 2.56f * i / n), b = Up(-1.08f + 2.56f * (i + 1) / n);
                Ribbon(face + a * 0.173f, face + b * 0.173f, face + b * 0.219f, face + a * 0.219f);
            }
            for (int k = 0; k < 3; k++)
            {
                float angle = 0.12f + 0.43f * k;
                Vector3 radial = Up(angle), tangent = radial.Cross(axis).Normalized();
                Vector3 root = face + radial * 0.192f;
                Vector3 Curl(float t) => root + radial * (0.151f * t) + x * (0.077f * t * t) + axis * (0.048f * t * t);
                Vector3 Width(float t) => tangent * (0.031f * (1 - t) + 0.003f);
                for (int i = 0; i < n; i++)
                {
                    float a = (float)i / n, b = (float)(i + 1) / n;
                    Ribbon(Curl(a) - Width(a), Curl(a) + Width(a), Curl(b) + Width(b), Curl(b) - Width(b));
                }
            }
            Vector3 shine = face + axis * 0.011f + y * 0.043f - x * 0.034f;
            for (int i = 0; i < n; i++)
            {
                p.Tri(shine, shine + Up(Mathf.Tau * i / n) * 0.032f, shine + Up(Mathf.Tau * (i + 1) / n) * 0.032f, axis, Pearl);
            }
        }
    }
}
