using Godot;
using static HoverRacer.HullKit;
using MeshPart = HoverRacer.CraftModel.MeshPart;

namespace HoverRacer
{
    internal static partial class PastelHulls
    {
        private static readonly Color Blush = new("#ffa3d2");
        private static readonly Color Ice = new("#99eaff");
        private static readonly Color Periwinkle = new("#9588ff");

        public static readonly CarShape Twinkle = SlimShape(1.58f, 1.835f, 2.003f,
            (p, g, l, e) => SlimStarling(p, g, l, e, Twinkle),
            new CarNozzle(-1.017f, 0.09f, 1.864f, 0.157f),
            new CarNozzle(0, 0.106f, 2.003f, 0.209f),
            new CarNozzle(1.017f, 0.09f, 1.864f, 0.157f));

        public static readonly CarShape Butterfly = SlimShape(1.76f, 1.29f, 2.005f,
            (p, g, l, e) => SlimStarling(p, g, l, e, Butterfly),
            new CarNozzle(0, 0.106f, 2.005f, 0.23f));

        public static readonly CarShape MoonBunny = SlimShape(1.53f, 1.285f, 2.127f,
            (p, g, l, e) => SlimStarling(p, g, l, e, MoonBunny),
            new CarNozzle(-0.957f, 0.10f, 1.86f, 0.176f),
            new CarNozzle(0.957f, 0.10f, 1.86f, 0.176f));

        private static CarShape SlimShape(float span, float widest, float rear, CarShape.HullBuilder hull, params CarNozzle[] nozzles)
        {
            return new CarShape
            {
                HalfSpan = span, WidestZ = widest, RearZ = rear, TrailGap = 0.4f,
                Accent = new("#ff86ed"), Flame = new("#98dfff"),
                ExhaustStyle = NozzleStyle.Star,
                Jets = Mounts(0.91f, 0.314f, -0.61f, 1.005f, 0.415f, 0.76f), JetRadius = 0.123f,
                Nozzles = nozzles, Hull = hull, Glitter = true
            };
        }

        // Teardrop fins with a pearl border and a rounded leading edge.
        private static void Petal(MeshPart p, Vector3 root, Vector3 length, Vector3 cross,
            Color fill, Color trim, float border = 0.10f, float taper = 0.27f)
        {
            int segments = 16 + 12 * p.Detail;
            Vector3 normal = length.Cross(cross).Normalized();
            if (normal.Z < 0) normal = -normal;
            Vector3 mid = root + length * 0.55f;
            Vector3 At(int i, float scale, float offset)
            {
                float t = Mathf.Tau * i / segments;
                float h = 0.5f + 0.50f * Mathf.Cos(t);
                Vector3 v = root + length * h + cross * (Mathf.Sin(t) * (1 + taper * Mathf.Cos(t)));
                return mid.Lerp(v, scale) + normal * offset;
            }
            for (int i = 0; i < segments; i++)
            {
                for (int d = -1; d <= 1; d += 2)
                {
                    Vector3 axis = normal * d;
                    Vector3 u = At(i, 1, 0), v = At(i + 1, 1, 0);
                    Vector3 a = At(i, 1 - border, 0.029f * d), b = At(i + 1, 1 - border, 0.029f * d);
                    p.Quad(u, v, b, a, axis, trim);
                    p.Tri(a, b, mid + axis * 0.042f, axis, fill);
                }
            }
        }

        private static void SlimStarling(MeshPart p, MeshPart g, MeshPart light, MeshPart power, CarShape car)
        {
            bool fairy = car == Butterfly, bunny = car == MoonBunny;
            Color primary = fairy ? new("#8e54da") : bunny ? new("#9255e7") : Violet;
            Color shell = fairy ? Periwinkle : bunny ? new("#c28cff") : new("#b783fa");
            var body = Shell(p, primary, Lilac,
                new(-2.48f, 0, 0.19f, 0.08f, -0.058f), new(-2.02f, 0, 0.53f, 0.16f, -0.136f),
                new(-1.05f, 0, 0.757f, 0.27f, -0.21f), new(-0.11f, 0, 0.83f, 0.33f, -0.196f),
                new(0.88f, 0, 0.807f, 0.377f, -0.185f), new(1.50f, 0, 0.62f, 0.39f, -0.178f),
                new(1.83f, 0, 0.42f, 0.36f, -0.15f),
                new(1.994f, 0, bunny ? 0.135f : 0.289f, bunny ? 0.21f : 0.334f, bunny ? 0.01f : -0.122f));
            Cabin(p, g, bunny ? Blush : shell, new("#293967"),
                new(-1.38f, 0, 0.216f, 0.235f, 0.104f), new(-0.91f, 0, 0.49f, 0.416f, 0.121f),
                new(-0.26f, 0, 0.568f, 0.62f, 0.125f), new(0.30f, 0, 0.58f, bunny ? 0.745f : 0.694f, 0.127f),
                new(0.74f, 0, 0.501f, 0.635f, 0.145f), new(1.15f, 0, 0.39f, 0.518f, 0.15f),
                new(1.57f, 0, 0.22f, 0.379f, 0.157f));
            Star(light, body, 1.21f, 0, 0.119f, Pearl);
            if (bunny)
            {
                // Small white pompom between the two star engines.
                Section[] tail =
                {
                    new(1.76f, 0, 0.039f, 0.328f, 0.26f), new(1.86f, 0, 0.142f, 0.425f, 0.157f),
                    new(1.96f, 0, 0.166f, 0.46f, 0.127f), new(2.064f, 0, 0.13f, 0.427f, 0.153f),
                    new(2.118f, 0, 0.051f, 0.347f, 0.241f), new(2.127f, 0, 0.006f, 0.3f, 0.288f)
                };
                HullLoft.Body(p, System.Array.ConvertAll(tail, x => x.Row()), true, (_, _) => Pearl, 0.49f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                p.Side = light.Side = power.Side = side;
                float x = bunny ? 0.957f : 1.017f;
                var pod = Shell(p, shell, bunny ? Blush : Sky,
                    new(-1.73f, 0.72f, 0.123f, 0.092f, -0.066f), new(-1.17f, 0.84f, 0.255f, 0.176f, -0.116f),
                    new(-0.59f, 0.904f, 0.29f, 0.234f, -0.115f), new(0.07f, 0.951f, 0.31f, 0.258f, -0.125f),
                    new(0.81f, 1.02f, 0.354f, 0.333f, -0.139f), new(1.33f, x, 0.347f, 0.345f, -0.14f),
                    new(1.67f, x, 0.29f, 0.306f, -0.115f),
                    new(1.855f, x, fairy ? 0.132f : 0.224f, fairy ? 0.214f : 0.274f, fairy ? -0.008f : -0.081f));
                pod?.Trim(light, 0, 6.95f, 3, new(1, 0.4f, 0), 0.023f);
                body?.Trim(power, 0.25f, 6.82f, 1.75f, Vector3.Up, 0.018f);
                Lamp(p, light, new(0.736f, 0.059f, -1.751f), new(0.18f, 0.37f, -1), 0.144f, 0.069f, Chrome, Sky, 0.36f);
                if (car == Twinkle)
                {
                    Plate(p, light, new Vector3[] { new(1.095f, 0.10f, 0.34f), new(1.55f, 0.78f, 1.835f),
                        new(1.465f, 0.653f, 1.885f), new(1.117f, 0.133f, 1.488f) },
                        0.048f, Violet, Violet, Blush, 0.022f, 0, 1, 2);
                    Plate(p, light, new Vector3[] { new(0.448f, 0.142f, 1.025f), new(0.82f, 0.521f, 1.93f),
                        new(0.566f, 0.262f, 1.486f) }, 0.032f, Ice, Ice, Blush, 0.012f, 0);
                }
                else if (fairy)
                {
                    Petal(p, new(1.065f, 0.093f, 0.896f), new(0.659f, 0.82f, 0.39f), new(-0.185f, 0.131f, 0.032f), Blush, Pearl, 0.086f, 0.43f);
                    Petal(p, new(1.028f, 0.11f, 1.21f), new(0.64f, 0.278f, 0.46f), new(-0.105f, 0.185f, 0.05f), Ice, Pearl, 0.11f, 0.43f);
                    Lamp(p, light, new(x, 0.10f, 1.862f), Vector3.Back, 0.104f, 0.102f, Pearl, Blush);
                }
                else
                {
                    Petal(p, new(0.605f, 0.143f, 0.47f), new(0.232f, 0.974f, 0.51f), new(0.154f, -0.027f, -0.02f), Blush, Pearl, 0.24f, 0.25f);
                    Petal(p, new(1.072f, 0.06f, 0.875f), new(0.432f, 0.34f, 0.41f), new(-0.045f, 0.124f, -0.037f), Lilac, Blush);
                }
                Star(p, pod, 3.23f, 1.51f, 0.086f, Pearl);
                Star(p, pod, 2.91f, 1.74f, 0.043f, Pearl);
                Star(p, pod, 3.43f, 2.04f, 0.032f, Pearl);
            }
            Hardware(p, power, car, Sky);
        }
    }
}
