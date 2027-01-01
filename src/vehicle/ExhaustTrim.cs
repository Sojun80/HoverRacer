using Godot;
using MeshPart = HoverRacer.CraftModel.MeshPart;

namespace HoverRacer
{
    // The paint and the throttle-driven light share one outline at every detail level.
    internal static class ExhaustTrim
    {
        private const int Segments = 40;
        private static readonly Color Recess = new("#190d32");
        private static readonly Color Silver = new("#e5f4ff");
        private static readonly Color Steel = new("#756e9d");
        private static readonly Color Pink = new("#ff3298");
        private static readonly Color Violet = new("#392557"); // Below the glitter threshold.

        private static Vector3 Heart(int i)
        {
            // Two cubic arcs per side, from the notch over the lobe to the tip.
            float t = i * 4f / Segments;
            if (t > 2) t = 4 - t;
            Vector3 shoulder = new(1, 0.39f, 0);
            Vector3 point = t <= 1
                ? new Vector3(0, 0.37f, 0).BezierInterpolate(new(0.28f, 1.17f, 0), new(1, 1.0f, 0), shoulder, t)
                : shoulder.BezierInterpolate(new(1, -0.07f, 0), new(0.43f, -0.55f, 0), new(0, -1, 0), t - 1);
            if (i > Segments / 2) point.X = -point.X;
            return point;
        }

        private static Vector3 Star(int i)
        {
            Vector3 Corner(int k)
            {
                float a = (k % 10) * Mathf.Tau / 10;
                return new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * (k % 2 == 0 ? 1 : 0.51f);
            }
            const int steps = Segments / 10;
            int edge = i / steps;
            return Corner(edge).Lerp(Corner(edge + 1), (i % steps) / (float)steps);
        }

        // A single tapered sleeve with a narrow polished lip. The dark face sits
        // behind both layers of the illuminated star.
        private static void StarHousing(MeshPart paint, CarNozzle nozzle, bool petite)
        {
            Color sleeve = petite ? new Color("#794db3") : Violet;
            float edge = petite ? 0.92f : 0.95f;
            int sides = 24 + 12 * paint.Detail;
            Vector3 centre = nozzle.Centre;
            Vector3[] Ring(float scale, float depth)
            {
                float radius = nozzle.Radius * scale;
                return HullKit.Ring(centre.X, centre.Y, centre.Z + depth, radius, radius, sides, 0);
            }
            var root = Ring(1.08f, -0.32f);
            var shoulder = Ring(1.03f, 0.036f);
            var rim = Ring(1, 0.06f);
            var face = Ring(edge, 0.06f);
            var inset = Ring(edge, 0.04f);
            HullKit.Cap(paint, root, Vector3.Forward, Recess);
            HullKit.Cap(paint, inset, Vector3.Back, Recess);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Vector3 a = (rim[i] - centre).Slide(Vector3.Back).Normalized();
                Vector3 b = (rim[j] - centre).Slide(Vector3.Back).Normalized();
                Vector3 u = (a + Vector3.Back).Normalized(), v = (b + Vector3.Back).Normalized();
                paint.SmoothQuad(root[i], root[j], shoulder[j], shoulder[i], a, b, b, a, sleeve);
                paint.SmoothQuad(shoulder[i], shoulder[j], rim[j], rim[i], a, b, v, u, sleeve);
                paint.Quad(rim[i], rim[j], face[j], face[i], Vector3.Back, Silver);
                paint.Quad(face[i], face[j], inset[j], inset[i], -a, Recess);
            }
        }

        public static void Bezel(MeshPart paint, MeshPart power, CarShape car, CarNozzle nozzle)
        {
            bool heart = car.ExhaustStyle == NozzleStyle.Heart;
            if (!heart) StarHousing(paint, nozzle, car != PastelHulls.Starling);
            Vector3 centre = nozzle.Centre + Vector3.Back * (heart ? 0 : 0.055f);
            for (int i = 0; i < Segments; i++)
            {
                Vector3 a = (heart ? Heart(i) : Star(i)) * nozzle.Radius;
                Vector3 b = (heart ? Heart(i + 1) : Star(i + 1)) * nozzle.Radius;
                Vector3 outward = Vector3.Back.Cross(b - a).Normalized();
                void Band(float r0, float z0, float r1, float z1, Color color)
                {
                    Vector3 root = centre + Vector3.Back * z0, lip = centre + Vector3.Back * z1;
                    Vector3 facing = outward * (z1 - z0) + Vector3.Back * ((r0 - r1) * nozzle.Radius);
                    paint.Quad(root + a * r0, root + b * r0, lip + b * r1, lip + a * r1, facing, color);
                }

                if (heart)
                {
                    Vector3 basePoint = centre + Vector3.Forward * 0.34f;
                    paint.Tri(basePoint, basePoint + a * 0.74f, basePoint + b * 0.74f, Vector3.Forward, Recess);
                    Band(0.74f, -0.34f, 1.12f, -0.085f, Steel);
                    Band(1.12f, -0.085f, 1.14f, -0.04f, Pink);
                    Band(1.14f, -0.04f, 1.07f, 0.012f, Steel);
                    Band(1.07f, 0.012f, 0.95f, 0.025f, Silver);
                    Band(0.95f, 0.025f, 0.89f, 0.012f, Pink);
                }
                else
                {
                    Band(0.89f, -0.015f, 0.89f, 0, Recess);
                    Outline(power, centre, a, b);
                }
                Band(0.89f, heart ? 0.012f : 0, 0.83f, 0.009f, Recess);
                Band(0.83f, 0.009f, 0.83f, 0, Steel);
                Band(0.83f, 0, 0.51f, 0, Recess);
                Band(0.51f, 0, 0.47f, -0.009f, Steel);
            }
        }

        private static void Outline(MeshPart light, Vector3 centre, Vector3 a, Vector3 b)
        {
            Vector3 rim = centre + Vector3.Back * 0.003f;
            light.Quad(rim + a * 0.83f, rim + b * 0.83f, rim + b * 0.63f, rim + a * 0.63f,
                Vector3.Back, Colors.White);
        }

        public static void Glow(MeshPart light, NozzleStyle style, CarNozzle nozzle)
        {
            bool heart = style == NozzleStyle.Heart;
            Vector3 centre = nozzle.Centre + Vector3.Back * (heart ? 0 : 0.055f);
            Vector3 core = centre + Vector3.Forward * 0.009f;
            for (int i = 0; i < Segments; i++)
            {
                Vector3 a = (heart ? Heart(i) : Star(i)) * nozzle.Radius;
                Vector3 b = (heart ? Heart(i + 1) : Star(i + 1)) * nozzle.Radius;
                if (heart) Outline(light, centre, a, b);
                light.Tri(core, core + a * 0.47f, core + b * 0.47f, Vector3.Back, Colors.White);
            }
        }
    }
}
