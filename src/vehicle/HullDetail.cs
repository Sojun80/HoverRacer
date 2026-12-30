using Godot;
using MeshPart = HoverRacer.CraftModel.MeshPart;

namespace HoverRacer
{
    // Extra geometry goes into the existing hull surfaces. No additional draw calls
    // or per-frame work. Dimensions are metres except for normalized ring radii.
    internal static class HullDetail
    {
        private static readonly Color Carbon = new Color("#101827");
        private static readonly Color Titanium = new Color("#536681");
        private static readonly Color Edge = new Color("#bacfdb");
        private static readonly Color Bronze = new Color("#cd7542");

        public static void Build(CarShape shape, MeshPart paint, MeshPart lines, MeshPart panels)
        {
            for (int j = 0; j < shape.Jets.Length; j++)
            {
                Basis b = shape.JetOrientation(j, paint.Detail);
                var ring = new Ring(shape.JetMount(j, paint.Detail), b.X * shape.JetRadius, b.Z * shape.JetRadius, b.Y);
                LiftFan(ring, paint, lines, j % 2 == 0 ? 1 : -1);
            }
            foreach (CarNozzle n in shape.Nozzles)
            {
                var ring = new Ring(n.Centre, Vector3.Right * n.Radius * n.Stretch.X,
                    Vector3.Up * n.Radius * n.Stretch.Y, Vector3.Back);
                Afterburner(ring, paint, panels);
            }
        }

        // Same tool for a tilted fan, an elliptical exhaust and a round intake.
        private readonly record struct Ring(Vector3 Origin, Vector3 X, Vector3 Y, Vector3 Axis)
        {
            public Vector3 Radial(float angle) => X * Mathf.Cos(angle) + Y * Mathf.Sin(angle);

            public Vector3 Point(float angle, float radius, float depth)
            {
                return Origin + Radial(angle) * radius + Axis * depth;
            }

            public void Band(MeshPart part, Color color, int count, float r0, float z0, float r1, float z1)
            {
                for (int i = 0; i < count; i++)
                {
                    float a = Mathf.Tau * i / count;
                    float b = Mathf.Tau * (i + 1) / count;
                    Vector3 facing = Radial(a) * (z1 - z0) + Axis * (r0 - r1);
                    part.Quad(Point(a, r0, z0), Point(b, r0, z0), Point(b, r1, z1), Point(a, r1, z1), facing, color);
                }
            }
        }

        private static void LiftFan(Ring ring, MeshPart p, MeshPart light, int turn)
        {
            int n = p.Sides(12);
            ring.Band(p, Carbon, n, 1.19f, 0.006f, 1.12f, 0.039f);
            ring.Band(p, Edge, n, 1.12f, 0.039f, 1.04f, 0.039f);
            ring.Band(p, Titanium, n, 1.04f, 0.039f, 0.94f, 0.014f);
            ring.Band(p, Titanium, n, 0.31f, 0.007f, 0.23f, 0.038f);
            ring.Band(p, Edge, n, 0.23f, 0.038f, 0.0f, 0.05f);

            // Keep the disc visible between swept blades so steering input still reads.
            float step = Mathf.Tau / (n / 3) * turn;
            for (int i = 0; i < n / 3; i++)
            {
                float a = i * step;
                Vector3 root = ring.Point(a, 0.25f, 0.02f);
                Vector3 tip = ring.Point(a + step * 0.72f, 0.98f, 0.012f);
                Vector3 edge = ring.Point(a + step * 1.01f, 0.98f, 0.022f);
                p.Quad(root, ring.Point(a + step * 0.62f, 0.25f, 0.03f), edge, tip, ring.Axis, Titanium);
                if (p.Detail < 2) continue;
                p.Tri(root, edge, ring.Point(a + step * 1.15f, 0.98f, 0.012f), ring.Axis, Edge);
                if (i % 2 == 0)
                {
                    light.Quad(ring.Point(a, 1.13f, 0.037f), ring.Point(a + step * 0.84f, 1.13f, 0.037f),
                        ring.Point(a + step * 0.84f, 1.19f, 0.024f), ring.Point(a, 1.19f, 0.024f),
                        ring.Axis, Colors.White);
                }
            }
            if (p.Detail == 3)
            {
                ring.Band(p, Carbon, n, 0.19f, 0.044f, 0.105f, 0.051f);
                ring.Band(light, Colors.White, n, 0.105f, 0.051f, 0, 0.054f);
            }
        }

        private static void Afterburner(Ring ring, MeshPart p, MeshPart power)
        {
            int n = p.Sides(16);
            ring.Band(p, Carbon, n, 1.14f, -0.12f, 1.045f, 0.045f);
            ring.Band(p, Titanium, n, 1.045f, 0.045f, 0.84f, 0.045f);
            ring.Band(p, Carbon, n, 0.84f, 0.045f, 0.80f, -0.075f);
            ring.Band(power, Colors.White, n, 0.83f, 0.018f, 0.83f, -0.015f);
            int petals = n / 2;
            for (int i = 0; i < petals; i++)
            {
                float step = Mathf.Tau / petals;
                float a = step * i, b = a + step * 0.87f;
                Vector3 normal = ring.Radial(a);
                Vector3 u = ring.Point(a, 1.055f, 0.051f);
                Vector3 v = ring.Point(b, 1.055f, 0.051f);
                p.Quad(u, v, ring.Point(b, 0.91f, 0.052f), ring.Point(a, 0.91f, 0.052f),
                    ring.Axis, i % 4 == 0 ? Bronze : Edge);
                p.Quad(u, v, ring.Point(b, 1.20f, -0.11f), ring.Point(a, 1.20f, -0.11f),
                    normal, i % 2 == 0 ? Titanium : Carbon);
                if (p.Detail < 2) continue;
                p.Quad(ring.Point(a, 1.20f, -0.11f), ring.Point(b, 1.20f, -0.11f),
                    ring.Point(b, 1.08f, -0.16f), ring.Point(a, 1.08f, -0.16f), normal, Titanium);
                float l = a + 0.20f * step, r = a + 0.62f * step;
                power.Quad(ring.Point(l, 1.18f, -0.078f), ring.Point(r, 1.18f, -0.078f),
                    ring.Point(r, 1.113f, 0.0f), ring.Point(l, 1.113f, 0.0f), normal, Colors.White);
                if (p.Detail == 3)
                {
                    p.Quad(ring.Point(l, 0.85f, 0.046f), ring.Point(r, 0.85f, 0.046f),
                        ring.Point(r + step * 0.4f, 0.69f, -0.05f), ring.Point(l, 0.69f, -0.05f),
                        ring.Axis, Bronze);
                }
            }
        }

        // A dark frame with a narrow highlight along the crown.
        public static void Rail(MeshPart p, Vector3 a, Vector3 b, Vector3 facing, float width = 0.022f)
        {
            if (p.Detail < 2) return;
            Vector3 side = (b - a).Cross(facing).Normalized() * width;
            Vector3 lift = facing.Normalized() * width;
            Vector3 l = lift * 0.72f - side * 0.34f, r = lift * 0.72f + side * 0.34f;
            p.Quad(a - side, b - side, b + l, a + l, facing, Carbon);
            p.Quad(a + side, b + side, b + r, a + r, facing, Carbon);
            p.Quad(a + l, b + l, b + r, a + r, facing, p.Detail == 3 ? Edge : Titanium);
        }

        // A bevelled cooling cassette laid directly on a deck or wing.
        public static void Vent(MeshPart p, MeshPart light, Vector3 centre, Vector3 across, Vector3 along)
        {
            if (p.Detail == 0) return;
            Vector3 up = along.Cross(across).Normalized();
            Vector3 At(float x, float z, float height)
            {
                return centre + across * x + along * z + up * height;
            }

            Vector3[] corners =
            {
                At(-0.78f, -1, 0), At(0.78f, -1, 0), At(1, -0.73f, 0), At(1, 0.82f, 0),
                At(0.83f, 1, 0), At(-0.83f, 1, 0), At(-1, 0.82f, 0), At(-1, -0.73f, 0)
            };
            for (int k = 0; k < corners.Length; k++)
            {
                Vector3 a = corners[k], b = corners[(k + 1) % corners.Length];
                Vector3 u = a.Lerp(centre, 0.12f) + up * 0.026f;
                Vector3 v = b.Lerp(centre, 0.12f) + up * 0.026f;
                p.Quad(a - up * 0.01f, b - up * 0.01f, v, u, up, k % 2 == 0 ? Titanium : Edge);
                p.Tri(u, v, centre + up * 0.026f, up, Carbon);
            }

            int rows = 2 + p.Detail * 2;
            float pitch = 1.32f / rows;
            for (int k = 0; k < rows; k++)
            {
                float z = -0.69f + k * pitch;
                Vector3 a = At(-0.67f, z, 0.027f), b = At(0.67f, z, 0.027f);
                float rise = Mathf.Min(0.023f, along.Length() * pitch * 0.42f);
                Vector3 c = At(0.67f, z + pitch * 0.72f, 0.027f + rise), d = At(-0.67f, z + pitch * 0.72f, 0.027f + rise);
                p.Quad(a, b, c, d, up, Titanium);
                if (p.Detail < 2) continue;
                p.Quad(c, d, d - up * rise, c - up * rise, along, Titanium);
                p.Quad(c, d, d.Lerp(a, 0.18f) + up * 0.002f, c.Lerp(b, 0.18f) + up * 0.002f, up, Edge);
            }
            light.Quad(At(-0.57f, 0.68f, 0.03f), At(0.57f, 0.68f, 0.03f),
                At(0.57f, 0.79f, 0.03f), At(-0.57f, 0.79f, 0.03f), up, Colors.White);
            if (p.Detail < 3) return;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 0.75f * side;
                light.Quad(At(x, -0.6f, 0.03f), At(x * 1.1f, -0.6f, 0.03f),
                    At(x * 1.1f, 0.56f, 0.03f), At(x, 0.56f, 0.03f), up, Colors.White);
            }
        }

        // Two banks of cowl panels either side of the dorsal jet mounts.
        public static void Cowl(MeshPart p, MeshPart light, float x, float y, float radius, float start, float end, Color shell)
        {
            if (p.Detail == 0) return;
            var ring = new Ring(new Vector3(x, y, start), Vector3.Right * radius, Vector3.Up * radius, Vector3.Back);
            float length = end - start;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Point(float angle, float height, float t)
                {
                    return ring.Point(Mathf.Pi * 0.5f + side * angle, height, length * t);
                }
                void Strip(MeshPart part, float a, float b, float h0, float h1, float t0, float t1, Color color)
                {
                    Vector3 normal = ring.Radial(Mathf.Pi * 0.5f + side * (a + b) * 0.5f);
                    part.Quad(Point(a, h0, t0), Point(b, h0, t0), Point(b, h1, t1), Point(a, h1, t1), normal, color);
                }

                for (int k = 0; k < 10; k++)
                {
                    float a = 0.46f + k * 0.13f, b = a + 0.13f;
                    Strip(p, a, b, 1.029f, 1.029f, 0, 1, Carbon);
                    Strip(p, a, b, 0.99f, 1.029f, -0.03f, 0, Titanium);
                    Strip(p, a, b, 1.029f, 0.99f, 1, 1.03f, Titanium);
                    Color plate = k < 6 ? shell : Titanium;
                    float cut = 0.56f + k * 0.014f;
                    Strip(p, a, b, 1.045f, 1.045f, 0.025f, cut, plate);
                    Strip(p, a, b, 1.045f, 1.045f, cut + 0.025f, 0.97f, plate.Darkened(0.19f));
                    if (p.Detail < 2 || k > 5) continue;
                    for (int j = 0; j < 4; j++)
                    {
                        float t = cut + 0.052f + j * 0.068f;
                        Strip(p, a, b, 1.05f, 1.05f, t, t + 0.047f, Carbon);
                        if (p.Detail == 3)
                        {
                            Strip(p, a, b, 1.05f, 1.082f, t, t + 0.023f, Edge);
                            Strip(p, a, b, 1.082f, 1.05f, t + 0.023f, t + 0.037f, Titanium);
                        }
                    }
                }
                Strip(light, 1.28f, 1.35f, 1.055f, 1.055f, 0.055f, 0.94f, Colors.White);
                if (p.Detail >= 2)
                {
                    Strip(p, 0.50f, 0.57f, 1.055f, 1.055f, 0.06f, 0.51f, Edge);
                    Strip(p, 1.44f, 1.61f, 1.055f, 1.055f, 0.06f, 0.94f, Carbon);
                }
                if (p.Detail == 3)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        float t = 0.08f + i * 0.105f;
                        Strip(p, 1.475f, 1.575f, 1.067f, 1.067f, t, t + 0.07f, Bronze);
                    }
                }
            }
        }
    }
}
