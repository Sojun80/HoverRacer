using Godot;
using static HoverRacer.HullKit;
using MeshPart = HoverRacer.CraftModel.MeshPart;

namespace HoverRacer
{
    internal static partial class FlightHulls
    {
        private static void Overhead(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            Vector3[][] deck =
            {
                Box(0, -0.04f, -2.34f, 0.08f, 0.05f, 0.035f),
                Box(0, 0.02f, -1.22f, 0.61f, 0.15f, 0.105f),
                Box(0, 0.04f, -0.63f, 1.42f, 0.22f, 0.14f),
                Box(0, 0.04f, 0.95f, 1.47f, 0.22f, 0.14f),
                Box(0, 0.03f, 1.52f, 1.20f, 0.17f, 0.12f)
            };
            Shell(paint, deck, Pearl, Blue, Iron);
            Canopy(glass, 0, -0.69f, 0.21f, 0.79f, 0.36f, 0.31f);
            Turbine(paint, 0, 0.82f, -0.055f, 1.63f, 0.435f, Blue, Gold);
            Collar(paint, 0, 0.82f, 0.89f, 0.449f, 0.058f, Gold);
            Collar(paint, 0, 0.82f, 1.09f, 0.449f, 0.045f, Gold);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = V(s * 0.59f, 0.24f, -0.29f);
                Vector3 b = V(s * 0.37f, 0.69f, 0.14f);
                Vector3 c = V(s * 0.59f, 0.24f, 0.61f);
                Vector3 d = V(s * 0.37f, 0.69f, 1.16f);
                Vector3 e = V(s * 0.59f, 0.22f, 1.42f);
                Brace(paint, a, e, 0.049f, Blue);
                Brace(paint, a, b, 0.048f, Gold);
                Brace(paint, b, c, 0.048f, Gold);
                Brace(paint, c, d, 0.048f, Gold);
                Brace(paint, d, e, 0.048f, Gold);
                Line(lines, V(s * 0.67f, 0.06f, 1.526f), V(s * 1.06f, 0.06f, 1.526f), Vector3.Back, 0.073f);
                Line(panels, V(s * 1.32f, 0.266f, 0.85f), V(s * 1.27f, 0.266f, -0.56f), Vector3.Up, 0.035f);
            }
            Hardware(paint, MagpieO, Gold, 0.19f, 0.30f);
        }

        // Move the two halves of an oval apart to leave long flat sides on the U's duct.
        private static Vector3[] Duct(float z, float radius, float halfFlat)
        {
            Vector3[] row = Ring(0, -0.015f, z, radius, radius, 16);
            for (int i = 0; i < 16; i++)
            {
                row[i] += V(i < 8 ? halfFlat : -halfFlat, 0, 0);
            }
            return row;
        }

        private static void Underslung(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            Vector3[][] deck =
            {
                Box(0, 0.24f, -2.06f, 0.58f, 0.054f, 0.04f),
                Box(0, 0.24f, -1.53f, 1.05f, 0.092f, 0.06f),
                Box(0, 0.23f, -0.83f, 1.34f, 0.11f, 0.082f),
                Box(0, 0.23f, 0.58f, 1.43f, 0.11f, 0.082f),
                Box(0, 0.23f, 1.43f, 1.26f, 0.11f, 0.087f),
                Box(0, 0.22f, 1.68f, 0.98f, 0.095f, 0.07f)
            };
            Shell(paint, deck, Jade, Mint, Iron);
            Canopy(glass, 0, -0.12f, 0.34f, 1.19f, 0.56f, 0.193f);
            Vector3[][] duct =
            {
                Duct(-1.79f, 0.245f, 0.63f), Duct(-1.60f, 0.283f, 0.68f),
                Duct(1.24f, 0.283f, 0.68f), Duct(1.62f, 0.232f, 0.58f)
            };
            Skin(paint, duct, true, (i, k) => i == 0 ? Copper : Iron, false, true);
            Vector3[] inner = Duct(-1.79f, 0.185f, 0.63f);
            Vector3[] deep = Duct(-1.66f, 0.162f, 0.62f);
            Cap(paint, deep, Vector3.Forward, Black);
            for (int i = 0; i < 16; i++)
            {
                int j = (i + 1) % 16;
                paint.Quad(duct[0][i], duct[0][j], inner[j], inner[i], Vector3.Forward, Copper);
                paint.Quad(inner[i], inner[j], deep[j], deep[i], V(0, -0.015f, -1.79f) - inner[i], Iron);
            }
            Line(panels, V(-0.66f, 0, -1.675f), V(0.66f, 0, -1.675f), Vector3.Forward, 0.034f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = -0.92f + i * 0.89f;
                    Vector3 foot = V(s * 0.90f, -0.13f, z);
                    Brace(paint, foot, V(s * 1.115f, 0.17f, z - 0.39f), 0.042f, Copper);
                    Brace(paint, foot, V(s * 1.115f, 0.17f, z + 0.39f), 0.042f, Copper);
                }
                Line(lines, V(s * 0.61f, 0.23f, 1.69f), V(s * 0.9f, 0.23f, 1.69f), Vector3.Back, 0.055f);
                Line(panels, V(s * 0.70f, 0.344f, -0.90f), V(s * 0.70f, 0.344f, 1.37f), Vector3.Up, 0.03f);
            }
            Hardware(paint, MagpieU, Copper, 0.194f, 0);
        }

        private static void Twin(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            Vector3[][] chassis =
            {
                Box(0, 0.00f, -2.31f, 0.129f, 0.092f, 0.05f),
                Box(0, 0.065f, -1.55f, 0.30f, 0.22f, 0.082f),
                Box(0, 0.12f, -0.74f, 0.415f, 0.31f, 0.102f),
                Box(0, 0.12f, 0.77f, 0.415f, 0.31f, 0.102f),
                Box(0, 0.09f, 1.63f, 0.34f, 0.25f, 0.082f)
            };
            Shell(paint, chassis, Ember, Copper, Iron);
            Canopy(glass, 0, -0.30f, 0.40f, 0.84f, 0.29f, 0.275f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 1.22f;
                Turbine(paint, x, 0.25f, -1.51f, 1.75f, 0.52f, Iron, Gold);
                Collar(paint, x, 0.25f, -1.20f, 0.555f, 0.086f, Ember);
                Collar(paint, x, 0.25f, 0.04f, 0.56f, 0.073f, Steel);
                Collar(paint, x, 0.25f, 1.43f, 0.55f, 0.072f, Ember);
                // The cross braces stop inside the barrel wall, leaving the bays open.
                for (int i = 0; i < 3; i++)
                {
                    float z = -0.83f + i * 0.91f;
                    Vector3 corner = V(s * 0.76f, 0.215f, z);
                    Brace(paint, V(s * 0.35f, 0.205f, z), corner, 0.059f, Gold);
                    Brace(paint, V(s * 0.35f, 0.205f, z - 0.44f), corner, 0.04f, Gold);
                    Brace(paint, V(s * 0.35f, 0.205f, z + 0.44f), corner, 0.04f, Gold);
                }
                // Hazard bars sit on the upper chamfers of the cab.
                for (int j = 0; j < 4; j++)
                {
                    float z = -0.33f + 0.245f * j;
                    Vector3 top = V(s * 0.317f, 0.434f, z);
                    Vector3 low = V(s * 0.419f, 0.332f, z + 0.106f);
                    Vector3 step = V(0, 0, 0.126f);
                    paint.Quad(top, low, low + step, top + step, V(s, 1, 0), Gold);
                }
                // Copper bypass pipe, heat sink and collar bolts.
                Vector3 a = V(x + s * 0.33f, 0.75f, -0.92f);
                Vector3 b = V(x + s * 0.33f, 0.75f, 1.17f);
                Brace(paint, a, b, 0.046f, Copper);
                Brace(paint, a, V(x + s * 0.33f, 0.54f, -1.08f), 0.046f, Copper);
                Brace(paint, b, V(x + s * 0.33f, 0.54f, 1.33f), 0.046f, Copper);
                for (int i = 0; i < 5; i++)
                {
                    float z = 0.89f + i * 0.103f;
                    Brace(paint, V(x - 0.19f, 0.782f, z), V(x + 0.19f, 0.782f, z), 0.039f, Steel);
                }
                for (int i = 0; i < 8; i++)
                {
                    float angle = (i + 0.5f) * Mathf.Tau / 8;
                    Vector3 bolt = V(x + Mathf.Sin(angle) * 0.46f, 0.25f + Mathf.Cos(angle) * 0.46f, -1.53f);
                    Brace(paint, bolt, bolt + V(0, 0, 0.045f), 0.022f, Steel);
                }
                Line(lines, V(s * 0.416f, 0.30f, -0.71f), V(s * 0.416f, 0.30f, 0.70f), Vector3.Right * s, 0.034f);
            }
            Line(panels, V(-0.23f, 0.15f, 1.64f), V(0.23f, 0.15f, 1.64f), Vector3.Back, 0.069f);
            Hardware(paint, MagpieX2, Gold, 0.24f, 0.42f);
        }
    }
}
