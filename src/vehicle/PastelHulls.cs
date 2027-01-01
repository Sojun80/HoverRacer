using Godot;
using static HoverRacer.HullKit;
using MeshPart = HoverRacer.CraftModel.MeshPart;

namespace HoverRacer
{
    internal static partial class PastelHulls
    {
        private static readonly Color Sky = new("#61c2fe");
        private static readonly Color Rose = new("#ff348f");
        private static readonly Color Lilac = new("#ac74fa");
        private static readonly Color Violet = new("#8844e4");
        private static readonly Color Pearl = new("#fff2ef");
        private static readonly Color Chrome = new("#bfddfa");
        private static readonly Color Gold = new("#ffbd61");
        private static readonly Color Ink = new("#211736");
        private static readonly Color Iris = new("#42306c");

        public static readonly CarShape Chickadee = new()
        {
            HalfSpan = 1.29f, WidestZ = 0.95f, RearZ = 1.83f,
            Accent = new("#ff88cb"), Flame = new("#81eeff"),
            Jets = Mounts(0.94f, 0.49f, -0.82f, 0.96f, 0.51f, 0.96f), JetRadius = 0.135f,
            Nozzles = new[] { new CarNozzle(new(0, 0.05f, 1.83f), 0.19f, new(1.57f, 1), 0.78f) },
            Hull = Compact, Glitter = true
        };

        public static readonly CarShape Flamingo = new()
        {
            HalfSpan = 1.4f, WidestZ = 1.13f, RearZ = 2.02f,
            Accent = new("#85f6ff"), Flame = new("#ff3da3"),
            Jets = Mounts(1.01f, 0.38f, -1.03f, 1.05f, 0.47f, 1.12f), JetRadius = 0.14f,
            ExhaustStyle = NozzleStyle.Heart,
            Nozzles = new[] { new CarNozzle(-0.408f, 0.06f, 2.02f, 0.245f), new CarNozzle(0.408f, 0.06f, 2.02f, 0.245f) },
            Hull = Coupe, Glitter = true
        };

        public static readonly CarShape Starling = new()
        {
            HalfSpan = 1.64f, WidestZ = 1.78f, RearZ = 2.18f, TrailGap = 0.42f,
            Accent = new("#ff79ed"), Flame = new("#98dfff"),
            ExhaustStyle = NozzleStyle.Star,
            Jets = Mounts(0.93f, 0.34f, -0.61f, 1.15f, 0.51f, 0.94f), JetRadius = 0.15f,
            Nozzles = new[]
            {
                new CarNozzle(-1.04f, 0.09f, 2.05f, 0.246f),
                new CarNozzle(0, 0.12f, 2.18f, 0.32f, 1.16f),
                new CarNozzle(1.04f, 0.09f, 2.05f, 0.246f)
            },
            Hull = Interceptor, Glitter = true
        };

        private static Vector3[] Mounts(float x, float y, float z, float rearX, float rearY, float rearZ)
        {
            return new Vector3[] { new(-x, y, z), new(x, y, z), new(-rearX, rearY, rearZ), new(rearX, rearY, rearZ) };
        }

        // Each station describes the crown and keel at a point along the car.
        private readonly record struct Section(float Z, float X, float Width, float Top, float Bottom)
        {
            public Vector3[] Row() => Ring(X, (Top + Bottom) / 2, Z, Width, (Top - Bottom) / 2, 16, 0);
        }

        private static HullLoft Shell(MeshPart p, Color top, Color belt, params Section[] stations)
        {
            var rows = System.Array.ConvertAll(stations, s => s.Row());
            return HullLoft.Body(p, rows, true, (_, k) => k switch
            {
                4 or 11 => belt,
                5 or 10 => Iris,
                >= 6 and <= 9 => Ink,
                _ => top
            }, 0.49f);
        }

        private static void Hardware(MeshPart p, MeshPart power, CarShape car, Color trim)
        {
            p.Side = power.Side = 1;
            for (int i = 0; i < car.Jets.Length; i++)
            {
                JetPod(p, i, car.Jets[i], car.JetRadius, 0.23f, Iris, trim, Ink);
            }
            foreach (CarNozzle nozzle in car.Nozzles)
            {
                if (car.ExhaustStyle == NozzleStyle.Standard)
                {
                    Exhaust(p, nozzle, 0.5f, 16, Iris, trim, Ink);
                }
                else
                {
                    ExhaustTrim.Bezel(p, power, car, nozzle);
                }
            }
        }

        // Recessed lamp with a rolled bezel and an illuminated ring around the lens.
        private static void Lamp(MeshPart p, MeshPart light, Vector3 centre, Vector3 axis,
            float width, float height, Color rim, Color lens, float slant = 0)
        {
            axis = axis.Normalized();
            Vector3 x = new Vector3(1, slant, 0).Slide(axis).Normalized();
            Vector3 y = axis.Cross(x).Normalized();
            int n = 16 + p.Detail * 8;
            Vector3 Radial(int i) => x * (width * Mathf.Cos(Mathf.Tau * i / n)) + y * (height * Mathf.Sin(Mathf.Tau * i / n));
            void Band(MeshPart part, float from, float to, float depth, float end, Color tint)
            {
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = Radial(i), b = Radial(i + 1);
                    Vector3 root = centre + axis * depth, tip = centre + axis * end;
                    part.Quad(root + a * from, root + b * from, tip + b * to, tip + a * to,
                        axis * (from - to) + (a + b) * (end - depth), tint);
                }
            }
            Band(p, 0.94f, 1, -0.17f, 0, rim.Darkened(0.32f));
            Band(p, 0, 0.94f, -0.17f, -0.17f, Ink);
            Band(p, 1, 0.86f, 0, 0.024f, rim);
            Band(p, 0.86f, 0.75f, 0.024f, 0.022f, Ink);
            Band(light, 0.75f, 0.58f, 0.022f, 0.024f, Pearl);
            Band(p, 0.58f, 0, 0.024f, 0.044f, lens);
        }

        // Four-point inlays sit on the curved paint. The large points read at chase distance.
        private static void Star(MeshPart p, HullLoft shell, float row, float edge, float radius, Color tint)
        {
            if (shell == null) return;
            Vector3 centre = shell.At(row, edge);
            Vector3 along = (shell.At(row + 0.01f, edge) - centre).Normalized();
            Vector3 across = (shell.At(row, edge + 0.01f) - centre).Normalized();
            Vector3 normal = along.Cross(across).Normalized();
            centre += normal * 0.009f;
            Vector3 Point(int k)
            {
                float a = k * Mathf.Pi / 4;
                return centre + (across * Mathf.Cos(a) + along * (1.35f * Mathf.Sin(a))) * radius * (k % 2 == 0 ? 1 : 0.34f);
            }
            for (int k = 0; k < 8; k++)
            {
                p.Tri(centre, Point(k), Point(k + 1), normal, tint);
            }
        }

        // Painted cap, pearl window surrounds and dark panoramic glass share a single curve.
        private static void Cabin(MeshPart p, MeshPart glass, Color cap, Color tint, params Section[] stations)
        {
            var rows = System.Array.ConvertAll(stations, s => s.Row());
            var dome = HullLoft.Body(glass, rows, true, (_, _) => tint, 0.5f);
            int steps = System.Math.Max(1, 2 * p.Detail);
            int last = (rows.Length - 1) * steps;
            for (int i = 0; i < last; i++)
            {
                for (int j = -4 * steps; j < 4 * steps; j++)
                {
                    bool roof = i >= 2 * steps && i < last - 2 * steps && j >= -steps && j < steps;
                    bool post = steps > 1 && (i == 2 * steps || i == last - 2 * steps - 1);
                    bool edge = steps > 1 && (j == -4 * steps || j == 4 * steps - 1);
                    if (!roof && !post && !edge) continue;
                    Vector3 At(int a, int b)
                    {
                        float k = (float)b / steps;
                        float angle = k * Mathf.Tau / 16;
                        Vector3 point = dome == null ? rows[a][(b + 16) % 16] : dome.At((float)a / steps, k < 0 ? k + 16 : k);
                        return point + new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0) * 0.008f;
                    }
                    Vector3 u = At(i, j), v = At(i, j + 1), w = At(i + 1, j + 1), t = At(i + 1, j);
                    p.Quad(u, v, w, t, (t - u).Cross(v - u), edge ? Chrome : roof ? cap : Pearl);
                }
            }
        }

        private static void Mirror(MeshPart p, MeshPart glass, float z, float y, Color color)
        {
            if (p.Detail == 0) return;
            Plate(p, p, new Vector3[] { new(0.67f, y - 0.14f, z - 0.16f), new(0.96f, y + 0.005f, z - 0.02f),
                new(0.96f, y + 0.005f, z + 0.015f), new(0.67f, y - 0.14f, z - 0.06f) },
                0.041f, Chrome, Iris, Iris, 0);
            int n = p.Sides(8);
            Vector3[] Lip(float dz, float r) => Ring(0.98f, y, z + dz, r * 0.152f, r * 0.076f, n);
            Skin(p, new[] { Lip(-0.129f, 0.28f), Lip(-0.09f, 0.82f), Lip(-0.026f, 1), Lip(0.04f, 0.96f) },
                true, (i, _) => i == 2 ? Pearl : color);
            glass.Side = p.Side;
            Cap(glass, Lip(0.042f, 0.84f), Vector3.Back, Chrome);
        }

        private static void Compact(MeshPart p, MeshPart g, MeshPart light, MeshPart power)
        {
            Compact(p, g, light, power, Chickadee);
        }

        private static void Compact(MeshPart p, MeshPart g, MeshPart light, MeshPart power, CarShape car)
        {
            bool bug = car == Ladybug;
            Color paint = bug ? Cherry : Sky;
            Color trim = bug ? Ink : Rose;
            var body = Shell(p, paint, bug ? Ink : Pearl,
                new(-1.83f, 0, 0.38f, 0.17f, -0.09f), new(-1.65f, 0, 0.81f, 0.35f, -0.19f),
                new(-1.12f, 0, 1.01f, 0.48f, -0.25f), new(0, 0, 1.07f, 0.52f, -0.26f),
                new(1, 0, 1.04f, 0.5f, -0.24f), new(1.51f, 0, 0.88f, 0.41f, -0.18f),
                new(1.68f, 0, 0.57f, 0.27f, -0.11f));
            if (bug)
            {
                LadybugCanopy(p, g);
            }
            else
            {
                Cabin(p, g, Rose, new("#384978"),
                    new(-1.08f, 0, 0.5f, 0.44f, 0.19f), new(-0.74f, 0, 0.75f, 0.79f, 0.19f),
                    new(-0.33f, 0, 0.81f, 1.04f, 0.2f), new(0.19f, 0, 0.84f, 1.12f, 0.2f),
                    new(0.72f, 0, 0.81f, 1.01f, 0.18f), new(1.12f, 0, 0.71f, 0.75f, 0.18f),
                    new(1.45f, 0, 0.5f, 0.39f, 0.12f));
            }
            // A crescent grille below the two big round lamps.
            for (int i = -8; i < 8; i++)
            {
                Vector3 Smile(float t) => new(0.31f * t, 0.014f + 0.07f * t * t, -1.837f);
                Vector3 a = Smile(i / 8f), b = Smile((i + 1) / 8f);
                p.Quad(a, b, b + Vector3.Down * 0.042f, a + Vector3.Down * 0.042f, Vector3.Forward, Ink);
            }
            if (!bug) Star(light, body, 1.57f, 0, 0.094f, Pearl);
            for (int side = -1; side <= 1; side += 2)
            {
                p.Side = light.Side = power.Side = side;
                var front = Shell(p, paint, trim,
                    new(-1.67f, 0.75f, 0.19f, 0.31f, -0.04f), new(-1.35f, 0.84f, 0.37f, 0.42f, -0.14f),
                    new(-0.92f, 0.9f, 0.38f, 0.41f, -0.16f), new(-0.48f, 0.91f, 0.32f, 0.32f, -0.13f),
                    new(-0.14f, 0.92f, 0.13f, 0.13f, -0.06f));
                var rear = Shell(p, paint, trim,
                    new(0.13f, 0.91f, 0.14f, 0.15f, -0.04f), new(0.61f, 0.92f, 0.32f, 0.37f, -0.13f),
                    new(0.95f, 0.91f, 0.38f, 0.43f, -0.15f), new(1.38f, 0.83f, 0.36f, 0.39f, -0.1f),
                    new(1.61f, 0.74f, 0.18f, 0.26f, 0));
                Vector3 eye = new(0.787f, 0.213f, -1.711f);
                Vector3 axis = new(0.19f, 0.38f, -1);
                Lamp(p, light, eye, axis, 0.206f, 0.203f, Pearl, bug ? Ink : Pearl);
                Lamp(p, power, new(0.745f, 0.17f, 1.627f), new(0.24f, 0.28f, 1), 0.169f, 0.148f, Pearl, Rose);
                if (bug)
                {
                    Lashes(p, eye, axis.Normalized());
                    LadybugDetails(p, body, front, rear);
                    Mirror(p, g, -0.34f, 0.588f, Cherry);
                    continue;
                }
                Star(p, front, 1.52f, 2.4f, 0.068f, Pearl);
                Star(p, rear, 2.52f, 2.15f, 0.078f, Pearl);
                Star(p, rear, 2.99f, 2.48f, 0.035f, Pearl);
                rear?.Trim(light, 0.55f, 3.66f, 4, Vector3.Right, 0.022f);
                front?.Trim(light, 0.4f, 3.64f, 4, Vector3.Right, 0.022f);
                Mirror(p, g, -0.34f, 0.588f, Rose);
                // A daisy on each door.
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.Tau / 8;
                    Vector3 d = new(0, Mathf.Sin(a), Mathf.Cos(a));
                    Vector3 v = d.Cross(Vector3.Right);
                    Vector3 root = new(1.076f, 0.146f, 0);
                    Vector3 tip = root + d * 0.162f;
                    Vector3 mid = root + d * 0.105f;
                    p.Quad(root, mid + v * 0.043f, tip, mid - v * 0.043f, Vector3.Right, Pearl);
                    p.Tri(root + Vector3.Right * 0.008f, root + d * 0.052f + v * 0.023f,
                        root + d * 0.052f - v * 0.023f, Vector3.Right, Gold);
                }
            }
            Hardware(p, power, car, bug ? Ink : Pearl);
        }

        private static void Coupe(MeshPart p, MeshPart g, MeshPart light, MeshPart power)
        {
            var body = Shell(p, Rose, Pearl,
                new(-2.17f, 0, 0.67f, 0.104f, -0.085f), new(-1.9f, 0, 1, 0.19f, -0.155f),
                new(-1.26f, 0, 1.13f, 0.32f, -0.212f), new(-0.52f, 0, 1.06f, 0.373f, -0.215f),
                new(0.18f, 0, 1, 0.345f, -0.23f), new(1.07f, 0, 1.17f, 0.4f, -0.21f),
                new(1.69f, 0, 1.14f, 0.365f, -0.14f), new(1.82f, 0, 1.02f, 0.34f, -0.13f));
            Cabin(p, g, Rose, new("#42325f"),
                new(-0.73f, 0, 0.61f, 0.345f, 0.14f), new(-0.36f, 0, 0.76f, 0.53f, 0.15f),
                new(0.17f, 0, 0.76f, 0.777f, 0.15f), new(0.53f, 0, 0.735f, 0.815f, 0.15f),
                new(0.86f, 0, 0.69f, 0.76f, 0.16f), new(1.21f, 0, 0.6f, 0.57f, 0.17f),
                new(1.51f, 0, 0.46f, 0.36f, 0.15f));
            for (int side = -1; side <= 1; side += 2)
            {
                p.Side = light.Side = power.Side = side;
                var arch = Shell(p, Rose, Pearl,
                    new(-2.013f, 0.84f, 0.19f, 0.14f, -0.05f), new(-1.68f, 0.94f, 0.32f, 0.255f, -0.13f),
                    new(-1.08f, 0.975f, 0.35f, 0.307f, -0.165f), new(-0.11f, 0.918f, 0.183f, 0.16f, -0.162f),
                    new(0.55f, 0.952f, 0.277f, 0.297f, -0.174f), new(1.13f, 1.014f, 0.386f, 0.39f, -0.178f),
                    new(1.66f, 0.981f, 0.362f, 0.34f, -0.131f), new(1.82f, 0.96f, 0.269f, 0.297f, -0.08f));
                Mirror(p, g, -0.13f, 0.403f, Rose);
                arch?.Trim(light, 0, 7, 4, Vector3.Right, 0.024f);
                body?.Trim(p, 0, 7, 0.38f, Vector3.Up, 0.092f);
                body?.Trim(light, 0, 7, 0.61f, Vector3.Up, 0.014f);
                Lamp(p, light, new(0.844f, 0.125f, -2.051f), new(0.29f, 0.64f, -1), 0.219f, 0.078f, Chrome, Pearl, 0.24f);
                for (int i = 0; i < 2; i++)
                {
                    Lamp(p, power, new(0.796f + i * 0.242f, 0.142f, 1.837f), Vector3.Back, 0.11f, 0.108f, Pearl, Rose);
                }
                // Low ducktail above the four tail lights.
                Plate(p, light, new Vector3[] { new(0, 0.322f, 1.57f), new(1.035f, 0.322f, 1.57f),
                    new(1.15f, 0.437f, 1.8f), new(0, 0.437f, 1.8f) },
                    0.055f, Rose, Iris, Pearl, 0.023f, 2);
                Star(p, arch, 5.38f, 2.14f, 0.092f, Pearl);
                Star(p, arch, 5.83f, 2.43f, 0.04f, Pearl);
                Star(p, arch, 4.91f, 2.44f, 0.046f, Pearl);
                Plate(p, light, new Vector3[] { new(0.54f, -0.12f, -2.18f), new(1.19f, -0.12f, -1.83f),
                    new(1.23f, -0.12f, -1.46f), new(0, -0.12f, -1.6f), new(0, -0.12f, -2.18f) },
                    0.04f, Ink, Ink, Chrome, 0.024f, 0, 4);
            }
            Hardware(p, power, Flamingo, Gold);
        }

        private static void Interceptor(MeshPart p, MeshPart g, MeshPart light, MeshPart power)
        {
            var body = Shell(p, Violet, Lilac,
                new(-2.48f, 0, 0.19f, 0.08f, -0.058f), new(-2.02f, 0, 0.53f, 0.16f, -0.136f),
                new(-1.05f, 0, 0.757f, 0.27f, -0.21f), new(-0.11f, 0, 0.88f, 0.36f, -0.233f),
                new(0.95f, 0, 0.86f, 0.423f, -0.237f), new(1.55f, 0, 0.62f, 0.461f, -0.225f),
                new(1.99f, 0, 0.409f, 0.439f, -0.177f));
            Cabin(p, g, Lilac, new("#243c71"),
                new(-1.38f, 0, 0.216f, 0.235f, 0.104f), new(-0.91f, 0, 0.49f, 0.416f, 0.121f),
                new(-0.26f, 0, 0.597f, 0.65f, 0.125f), new(0.36f, 0, 0.61f, 0.752f, 0.127f),
                new(0.82f, 0, 0.547f, 0.721f, 0.149f), new(1.27f, 0, 0.43f, 0.593f, 0.17f),
                new(1.73f, 0, 0.289f, 0.444f, 0.234f));
            Star(light, body, 1.21f, 0, 0.119f, Pearl);
            for (int side = -1; side <= 1; side += 2)
            {
                p.Side = light.Side = power.Side = side;
                var pod = Shell(p, Lilac, Sky,
                    new(-1.73f, 0.72f, 0.123f, 0.092f, -0.066f), new(-1.17f, 0.84f, 0.255f, 0.176f, -0.116f),
                    new(-0.59f, 0.918f, 0.324f, 0.251f, -0.14f), new(0.07f, 1, 0.359f, 0.289f, -0.172f),
                    new(0.93f, 1.097f, 0.431f, 0.421f, -0.21f), new(1.57f, 1.083f, 0.421f, 0.43f, -0.226f),
                    new(1.89f, 1.04f, 0.33f, 0.376f, -0.187f));
                pod?.Trim(light, 0, 6, 3, new(1, 0.4f, 0), 0.035f);
                body?.Trim(power, 0.25f, 5.96f, 1.75f, Vector3.Up, 0.027f);
                Lamp(p, light, new(0.736f, 0.059f, -1.751f), new(0.18f, 0.37f, -1), 0.144f, 0.069f, Chrome, Sky, 0.36f);
                // Short forward vanes and upswept, split butterfly tails.
                Plate(p, light, new Vector3[] { new(0.57f, 0.046f, -1.53f), new(1.54f, 0.24f, 0.22f),
                    new(1.34f, 0.20f, 0.52f), new(0.57f, 0.046f, -0.32f) },
                    0.067f, Violet, Iris, Sky, 0.033f, 0, 1);
                Plate(p, light, new Vector3[] { new(1.25f, 0.20f, 0.41f), new(1.64f, 0.98f, 1.78f),
                    new(1.578f, 0.856f, 2.056f), new(1.25f, 0.20f, 1.60f) },
                    0.084f, Violet, Violet, Sky, 0.04f, 0, 1, 2);
                Plate(p, power, new Vector3[] { new(0.41f, 0.204f, 0.83f), new(0.864f, 0.658f, 1.97f),
                    new(0.41f, 0.204f, 1.72f) },
                    0.07f, Sky, Iris, Lilac, 0.025f, 0, 1);
                Star(p, pod, 3.23f, 1.51f, 0.092f, Pearl);
                Star(p, pod, 2.91f, 1.74f, 0.049f, Pearl);
                Star(p, pod, 3.43f, 2.04f, 0.039f, Pearl);
            }
            Hardware(p, power, Starling, Sky);
        }
    }
}
