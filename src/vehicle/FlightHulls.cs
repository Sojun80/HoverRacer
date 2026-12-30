using Godot;
using static HoverRacer.HullKit;
using MeshPart = HoverRacer.CraftModel.MeshPart;

namespace HoverRacer
{
    /// <summary>Magpie chassis and Lyrebird. Distances in metres, forward is -Z.</summary>
    internal static partial class FlightHulls
    {
        private static readonly Color Black = new Color("#0e121b");
        private static readonly Color Iron = new Color("#313746");
        private static readonly Color Steel = new Color("#727e8b");
        private static readonly Color Pearl = new Color("#e0e2d9");
        private static readonly Color Blue = new Color("#244798");
        private static readonly Color Gold = new Color("#f6ae19");
        private static readonly Color Jade = new Color("#049276");
        private static readonly Color Mint = new Color("#80dfc2");
        private static readonly Color Copper = new Color("#cb7042");
        private static readonly Color Ember = new Color("#ce441b");
        private static readonly Color Violet = new Color("#972bbb");
        private static readonly Color Teal = new Color("#0db5c2");
        private static readonly Color Indigo = new Color("#422768");
        private static readonly Color Glass = new Color("#193651");

        public static readonly CarShape MagpieO = new CarShape
        {
            HalfSpan = 1.47f, WidestZ = 0.95f, RearZ = 1.92f, TrailGap = 0.2f,
            Accent = new Color("#ffac2e"), Flame = new Color("#ff7922"),
            Jets = Jets(1.02f, 0.36f, -0.32f, 0.76f), JetRadius = 0.15f,
            Nozzles = new[] { new CarNozzle(0, 0.82f, 1.92f, 0.365f, 1.04f) },
            Hull = Overhead
        };

        public static readonly CarShape MagpieU = new CarShape
        {
            HalfSpan = 1.43f, WidestZ = 0.58f, RearZ = 1.91f, TrailGap = 0.32f,
            Accent = new Color("#50ffd1"), Flame = new Color("#70ffe3"),
            Jets = Jets(1.00f, 0.44f, -0.44f, 0.61f), JetRadius = 0.145f,
            Nozzles = new[] { new CarNozzle(V(0, -0.015f, 1.91f), 0.26f, new Vector2(3.22f, 0.81f), 0.84f) },
            Hull = Underslung
        };

        public static readonly CarShape MagpieX2 = new CarShape
        {
            HalfSpan = 1.78f, WidestZ = 0.04f, RearZ = 2.04f, TrailGap = 0.39f,
            Accent = new Color("#ff6820"), Flame = new Color("#ff9b31"),
            Jets = Jets(1.22f, 0.87f, -0.62f, 0.46f), JetRadius = 0.155f,
            Nozzles = new[]
            {
                new CarNozzle(-1.22f, 0.25f, 2.04f, 0.41f),
                new CarNozzle(1.22f, 0.25f, 2.04f, 0.41f)
            },
            Hull = Twin
        };

        public static readonly CarShape Lyrebird = new CarShape
        {
            HalfSpan = 1.54f, WidestZ = 0, RearZ = 2.13f, TrailGap = 0.21f,
            Accent = new Color("#d980ff"), Flame = new Color("#cf88ff"),
            Jets = Jets(1.206f, 0.412f, -0.67f, 0.67f), JetRadius = 0.123f,
            Nozzles = new[] { new CarNozzle(V(0, 0.085f, 2.13f), 0.16f, new Vector2(1.76f, 0.74f), 0.92f) },
            Hull = DoubleHalo
        };

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static Vector3[] Jets(float x, float y, float front, float rear)
        {
            return new[] { V(-x, y, front), V(x, y, front), V(-x, y, rear), V(x, y, rear) };
        }

        private static void Hardware(MeshPart paint, CarShape car, Color rim, float depth, float plug)
        {
            paint.Side = 1;
            for (int i = 0; i < 4; i++)
            {
                JetPod(paint, i, car.Jets[i], car.JetRadius, depth, Iron, rim, Black);
            }
            foreach (CarNozzle nozzle in car.Nozzles)
            {
                Exhaust(paint, nozzle, 0.42f, 16, Iron, rim, Black, plug);
            }
        }

        // Closed chamfered sections for fuselages. Every row runs clockwise from the roof.
        private static void Shell(MeshPart part, Vector3[][] rows, Color roof, Color bevel, Color flank)
        {
            HullLoft.Body(part, rows, true, (i, k) => k == 0 ? roof : (k == 1 || k == 7) ? bevel :
                (k == 2 || k == 6) ? flank : Black);
        }

        // A slim, faceted teardrop sunk into the deck. The base of the glass is below y.
        private static void Canopy(MeshPart glass, float x, float z, float y, float length, float width, float rise)
        {
            if (glass.Detail > 0)
            {
                HullLoft.Bubble(glass, x, z, y, length, width, rise, Glass);
                return;
            }
            Vector3[][] rows =
            {
                Ring(x, y - 0.055f, z - length, width * 0.30f, 0.078f, 10),
                Ring(x, y - 0.020f, z - length * 0.54f, width * 0.82f, rise * 0.79f, 10),
                Ring(x, y, z + length * 0.07f, width, rise, 10),
                Ring(x, y - 0.025f, z + length * 0.58f, width * 0.89f, rise * 0.87f, 10),
                Ring(x, y - 0.065f, z + length, width * 0.44f, 0.085f, 10)
            };
            Skin(glass, rows, true, (i, k) => k == 9 ? Glass : Glass.Darkened(0.37f));
        }

        // Square-section tubing with separate end caps, used for trusses and spacers.
        private static void Brace(MeshPart p, Vector3 a, Vector3 b, float radius, Color color)
        {
            Vector3 axis = (b - a).Normalized();
            Vector3 u = axis.Cross(Mathf.Abs(axis.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized() * radius;
            Vector3 v = axis.Cross(u);
            Vector3[] corners = { u + v, v - u, -u - v, u - v };
            for (int i = 0; i < 4; i++)
            {
                Vector3 m = corners[i], n = corners[(i + 1) % 4];
                p.Quad(a + m, a + n, b + n, b + m, m + n, color);
            }
            p.Quad(a + u + v, a - u + v, a - u - v, a + u - v, -axis, color);
            p.Quad(b + u + v, b - u + v, b - u - v, b + u - v, axis, color);
        }

        private static void Collar(MeshPart p, float x, float y, float z, float radius, float width, Color color)
        {
            Vector3[][] rows =
            {
                Ring(x, y, z - width, radius * 0.93f, radius * 0.93f, p.Sides(16)),
                Ring(x, y, z - width * 0.76f, radius, radius, p.Sides(16)),
                Ring(x, y, z + width * 0.76f, radius, radius, p.Sides(16)),
                Ring(x, y, z + width, radius * 0.93f, radius * 0.93f, p.Sides(16))
            };
            Skin(p, rows, true, (i, k) => color, false, false);
        }

        // Front fan recessed into a dark intake. All coordinates here are full width.
        private static void Turbine(MeshPart p, float x, float y, float front, float rear,
            float radius, Color housing, Color lip)
        {
            int count = p.Sides(16);
            float r = radius;
            Vector3[] outer = Ring(x, y, front, r * 0.97f, r * 0.97f, count);
            Vector3[] bore = Ring(x, y, front, r * 0.82f, r * 0.82f, count);
            Vector3[] back = Ring(x, y, front + 0.23f, r * 0.78f, r * 0.78f, count);
            Vector3[] hub = Ring(x, y, front + 0.08f, r * 0.32f, r * 0.32f, count);
            Vector3[] tips = Ring(x, y, front + 0.11f, r * 0.81f, r * 0.81f, count);
            Vector3[][] rows =
            {
                outer, Ring(x, y, front + 0.17f, r, r, count),
                Ring(x, y, rear - 0.30f, r, r, count),
                Ring(x, y, rear, r * 0.84f, r * 0.84f, count)
            };
            Skin(p, rows, true, (i, k) => i == 0 ? lip : i == 1 ? housing : Iron, false, true);
            Cap(p, back, Vector3.Forward, Black);
            for (int k = 0; k < count; k++)
            {
                int j = (k + 1) % count;
                Vector3 center = V(x, y, front);
                p.Quad(outer[k], outer[j], bore[j], bore[k], Vector3.Forward, lip);
                p.Quad(bore[k], bore[j], back[j], back[k], center - bore[k], Iron);
                Vector3 edge = tips[k].Lerp(tips[j], 0.72f) + V(0, 0, 0.065f);
                p.Quad(hub[k], hub[j], edge, tips[k], Vector3.Forward, Steel);
                p.Tri(center + V(0, 0, -0.15f), hub[k], hub[j], Vector3.Forward, Pearl);
            }
        }
    }
}
