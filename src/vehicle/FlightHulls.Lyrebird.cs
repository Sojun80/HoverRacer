using Godot;
using static HoverRacer.HullKit;
using MeshPart = HoverRacer.CraftModel.MeshPart;

namespace HoverRacer
{
    internal static partial class FlightHulls
    {
        private static void DoubleHalo(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            Halo(paint, lines, 0.235f, true);
            Halo(paint, panels, -0.114f, false);
            for (int i = 0; i < 4; i++)
            {
                Vector3 spacer = V((i % 2 == 0 ? -1 : 1) * 0.92f, -0.064f, (i < 2 ? -1 : 1) * 1.29f);
                Brace(paint, spacer, spacer + V(0, 0.27f, 0), 0.042f, Steel);
            }
            Vector3[][] spindle =
            {
                Box(0, 0.13f, -2.37f, 0.048f, 0.039f, 0.02f),
                Box(0, 0.14f, -1.88f, 0.22f, 0.223f, 0.089f),
                Box(0, 0.15f, -0.65f, 0.43f, 0.23f, 0.098f),
                Box(0, 0.15f, 0.47f, 0.45f, 0.23f, 0.098f),
                Box(0, 0.119f, 1.76f, 0.29f, 0.25f, 0.073f),
                Box(0, 0.10f, 2.012f, 0.322f, 0.17f, 0.066f)
            };
            Shell(paint, spindle, Violet, Indigo, Iron);
            Canopy(glass, 0, -0.10f, 0.378f, 1.09f, 0.30f, 0.147f);
            Hardware(paint, Lyrebird, Indigo, 0.17f, 0);
        }

        // Sweep a bevelled section around the ellipse. The upper inside edge glows
        // continuously. The lower outside strip follows engine power and boost.
        private static Vector3[] HaloSection(float angle, float y, bool upper)
        {
            float x = Mathf.Sin(angle), z = Mathf.Cos(angle);
            float w = upper ? 1.54f : 1.52f;
            float l = upper ? 1.98f : 1.96f;
            return new[]
            {
                V(x * (w - 0.405f), y + 0.092f, z * (l - 0.42f)),
                V(x * (w - 0.054f), y + 0.092f, z * (l - 0.054f)),
                V(x * w, y + 0.042f, z * l),
                V(x * w, y - 0.022f, z * l),
                V(x * w, y - 0.055f, z * l),
                V(x * (w - 0.046f), y - 0.092f, z * (l - 0.046f)),
                V(x * (w - 0.41f), y - 0.092f, z * (l - 0.42f)),
                V(x * (w - 0.445f), y - 0.057f, z * (l - 0.46f)),
                V(x * (w - 0.445f), y + 0.06f, z * (l - 0.46f))
            };
        }

        private static void Halo(MeshPart paint, MeshPart light, float y, bool upper)
        {
            const int steps = 40;
            Vector3[] start = HaloSection(0, y, upper);
            Vector3[] a = start;
            for (int i = 1; i <= steps; i++)
            {
                float angle = Mathf.Tau * i / steps;
                Vector3[] b = i == steps ? start : HaloSection(angle, y, upper);
                float t = Mathf.Abs(Mathf.Sin(angle - Mathf.Tau * 0.5f / steps));
                Color top = upper ? Blue.Lerp(Teal, t) : Indigo.Lerp(Violet, 0.38f * t);
                for (int k = 0; k < 9; k++)
                {
                    int j = (k + 1) % 9;
                    Vector3 normal = (a[j] - a[k]).Cross(b[k] - a[k]);
                    bool lit = upper ? k == 8 : k == 3;
                    Color color = k == 0 ? top : k == 1 ? top.Darkened(0.12f) : top.Darkened(0.43f);
                    MeshPart part = lit ? light : paint;
                    part.Quad(a[k], a[j], b[j], b[k], normal, lit ? Colors.White : color);
                }
                a = b;
            }
        }
    }
}
