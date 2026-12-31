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

        public static void Bezel(MeshPart paint, MeshPart power, NozzleStyle style, CarNozzle nozzle)
        {
            bool heart = style == NozzleStyle.Heart;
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
                    // Fit the star into the existing circular turbine, just above its vanes.
                    float radius = nozzle.Radius * 0.94f;
                    Vector3 u = a.Normalized() * radius, v = b.Normalized() * radius;
                    Vector3 lip = centre + Vector3.Back * 0.014f;
                    paint.Quad(centre + u, centre + v, lip + v * 0.955f, lip + u * 0.955f, Vector3.Back, Steel);
                    paint.Quad(lip + u * 0.955f, lip + v * 0.955f, centre + b * 0.89f, centre + a * 0.89f,
                        Vector3.Back, i % 4 is 0 or 3 ? Recess : new Color("#423069"));
                    Outline(power, centre, a, b);
                }
                Band(0.89f, heart ? 0.012f : 0, 0.83f, 0.009f, heart ? Recess : Silver);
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
