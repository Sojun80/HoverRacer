using Godot;
using static HoverRacer.HullKit;
using MeshPart = HoverRacer.CraftModel.MeshPart;

namespace HoverRacer
{
    /// <summary>The hulls of the cars after the Kingfisher.</summary>
    internal static class CarHulls
    {
        // Light car: porcelain and graphite, lime light.
        private static readonly Color White = new Color("#bccbc9"), WhiteShade = new Color("#93a5a6"), Graphite = new Color("#2b343a"), GraphiteDark = new Color("#171d21"), Metal = new Color("#59676e");
        private static readonly Color Lime = new Color("#5fd000"), LimeFlame = new Color(0.62f, 1.0f, 0.35f);
        // Heavy car: oxide red and iron, warm white light.
        private static readonly Color Red = new Color("#7d221c"), RedShade = new Color("#581714"), Iron = new Color("#3a3b41"), IronDark = new Color("#1d1d21"), Steel = new Color("#7b7f86"), Cream = new Color("#bfae8c");
        private static readonly Color Warm = new Color("#e8b070"), BlueFlame = new Color(0.45f, 0.62f, 1.0f);
        private static readonly Color Black = new Color("#0b0d10"), Glass = new Color("#17303a"), GlassDark = new Color("#0d1d25");

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static Vector3[] Pairs(float x1, float y1, float z1, float x2, float y2, float z2) => new[] { V(-x1, y1, z1), V(x1, y1, z1), V(-x2, y2, z2), V(x2, y2, z2) };

        private static void Pods(MeshPart paint, CarShape shape, float depth, Color side, Color rim)
        {
            paint.Side = 1;
            for (int j = 0; j < 4; j++)
            {
                Vector3 mount = shape.JetMount(j, paint.Detail);
                Basis? wing = shape == Kite && paint.Detail > 0 ? shape.JetOrientation(j, paint.Detail) : null;
                JetPod(paint, j, mount, shape.JetRadius, depth, side, rim, Black, wing);
            }
        }

        private static void Canopy(MeshPart glass, MeshPart lines, float z0, float y0, float z1, float w1, float y1, float top, float z2, float w2, float y2)
        {
            if (glass.Detail > 0)
            {
                if (glass.Side == 1)
                {
                    HullLoft.Bubble(glass, 0, (z0 + z2) * 0.5f, y1, (z2 - z0) * 0.5f,
                        w1 * 1.08f, top - y1, Glass, (y2 - y0) * 0.5f);
                }
                return;
            }
            glass.Skin4(V(0, y0, z0), V(w1, y1, z1), V(0, top, z1 + 0.1f), V(w2, y2, z2), V(0, y2 + 0.06f, z2));
            Line(lines, V(0.01f, y0, z0 - 0.03f), V(w1 + 0.02f, y1, z1), V(0.25f, 1, -0.1f), 0.04f);
            Line(lines, V(w1 + 0.02f, y1, z1), V(w2 + 0.02f, y2, z2), V(0.25f, 1, 0.1f), 0.04f);
        }

        private static void Skin4(this MeshPart glass, Vector3 nose, Vector3 side, Vector3 peak, Vector3 rear, Vector3 rearTop)
        {
            glass.Tri(nose, side, peak, Vector3.Up, Glass);
            glass.Tri(side, rear, peak, Vector3.Up + Vector3.Right, GlassDark);
            glass.Tri(peak, rear, rearTop, Vector3.Up, Glass);
            HullDetail.Rail(glass, side, peak, Vector3.Up + Vector3.Right);
            HullDetail.Rail(glass, peak, rear, Vector3.Up + Vector3.Right, 0.014f);
            glass.Tri(rear, rearTop, new Vector3(0, rear.Y, rear.Z), Vector3.Back, GlassDark);
        }

        // ---------------------------------------------------------------- The Swift: a small kite with raised gull wings and a slit engine

        private static readonly Vector3[] KiteJets = Pairs(0.52f, 0.30f, 0.10f, 0.86f, 0.52f, 0.72f);
        public static readonly CarShape Kite = new CarShape
        {
            HalfSpan = 1.45f, WidestZ = 1.55f, RearZ = 1.6f, Accent = Lime, Flame = LimeFlame, Jets = KiteJets, JetRadius = 0.16f, TrailGap = 0.16f,
            Nozzles = new[] { new CarNozzle(V(0.0f, 0.06f, 1.62f), 0.2f, new Vector2(2.1f, 0.62f), 0.9f) },
            Hull = KiteHull,
        };

        // A continuous gull wing with curved leading and trailing edges. The
        // section rolls all the way around the nose and thins towards the tip.
        private static void GullWing(MeshPart paint, MeshPart lines)
        {
            int span = 12 * paint.Detail;
            int chord = 8 * (paint.Detail + 1);
            Vector3 Point(float u, float angle)
            {
                float x = 0.26f + 1.19f * u;
                float y = 0.079f + 0.47f * u + 0.51f * u * u;
                float bow = Mathf.Sin(Mathf.Pi * u);
                float front = -1.13f + 2.59f * u - 0.16f * bow;
                float rear = 1.38f + 0.34f * u * u * u * u - 0.085f * bow;
                float f = (1 - Mathf.Cos(angle)) * 0.5f;
                float thickness = Mathf.Lerp(0.088f, 0.022f, u);
                return V(x, y + Mathf.Sin(angle) * thickness * (1.28f - f * 0.64f), Mathf.Lerp(front, rear, f));
            }

            Vector3 Normal(float u, float a)
            {
                Vector3 along = Point(u, a + 0.002f) - Point(u, a - 0.002f);
                Vector3 across = Point(u + 0.002f, a) - Point(u - 0.002f, a);
                return along.Cross(across).Normalized();
            }

            for (int i = 0; i < span; i++)
            {
                float u = (float)i / span, v = (float)(i + 1) / span;
                for (int k = 0; k < chord; k++)
                {
                    float a = Mathf.Tau * k / chord, b = Mathf.Tau * (k + 1) / chord;
                    bool lit = Mathf.Abs(Mathf.Sin((a + b) * 0.5f)) < 0.345f || i == span - 1;
                    Color tone = u >= 7f / 12f ? Graphite : White;
                    if (u >= 10f / 12f && u < 11f / 12f) tone = WhiteShade;
                    if (k >= chord / 2) tone = GraphiteDark;
                    MeshPart skin = lit ? lines : paint;
                    skin.SmoothQuad(Point(u, a), Point(v, a), Point(v, b), Point(u, b),
                        Normal(u, a), Normal(v, a), Normal(v, b), Normal(u, b), tone);
                    if (i == span - 1)
                    {
                        lines.Tri(V(1.45f, 1.059f, 1.59f), Point(v, a), Point(v, b), Vector3.Right, Lime);
                    }
                }
            }
        }

        private static void KiteHull(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            Vector3[][] body =
            {
                Half(-2.3f, 0.00f, 0.05f, -0.01f, 0.08f, -0.05f, 0.05f, -0.09f), Half(-1.2f, 0.13f, 0.16f, 0.10f, 0.30f, -0.02f, 0.18f, -0.16f),
                Half(-0.1f, 0.24f, 0.24f, 0.21f, 0.50f, 0.02f, 0.28f, -0.21f), Half(0.9f, 0.28f, 0.26f, 0.25f, 0.56f, 0.05f, 0.34f, -0.20f), Half(1.45f, 0.24f, 0.26f, 0.22f, 0.46f, 0.06f, 0.36f, -0.10f),
            };
            for (int side = -1; side <= 1; side += 2)
            {
                paint.Side = glass.Side = lines.Side = panels.Side = side;
                var skin = HullLoft.Body(paint, body, false, (i, k) => k == 0 ? Graphite : k == 1 ? (i % 2 == 0 ? White : WhiteShade) : k == 2 ? GraphiteDark : Black);
                Canopy(glass, lines, -1.35f, 0.12f, -0.55f, 0.17f, 0.20f, 0.44f, 0.75f, 0.11f, 0.28f);
                if (paint.Detail == 0)
                {
                    Plate(paint, lines, new[] { V(0.30f, 0.12f, -0.75f), V(0.98f, 0.56f, 0.45f), V(1.02f, 0.56f, 1.28f), V(0.40f, 0.16f, 1.35f) }, 0.06f, White, Graphite, Graphite, 0.05f, 0, 2);
                    Plate(paint, lines, new[] { V(0.98f, 0.56f, 0.45f), V(1.42f, 0.98f, 1.28f), V(1.45f, 0.98f, 1.72f), V(1.02f, 0.56f, 1.28f) }, 0.045f, Graphite, GraphiteDark, Graphite, 0.05f, 0, 1, 2);
                    Line(lines, body[0][2], body[1][2], V(1, 0.6f, 0), 0.05f);
                }
                else
                {
                    GullWing(paint, lines);
                    skin.Trim(lines, 0, 1.53f, 1.85f, V(1, 0.6f, 0), 0.037f);
                    HullDetail.Vent(paint, panels, V(0.62f, 0.316f, 0.96f), V(0.105f, 0.064f, 0), V(0, -0.023f, 0.25f));
                }
                panels.Quad(V(0.07f, 0.29f, 0.95f), V(0.2f, 0.275f, 0.95f), V(0.2f, 0.25f, 1.38f), V(0.07f, 0.26f, 1.38f), Vector3.Up, Colors.White);
            }

            Pods(paint, Kite, 0.14f, Graphite, WhiteShade);
            Exhaust(paint, Kite.Nozzles[0], 0.3f, 12, Metal, WhiteShade, Black);
        }

        // ---------------------------------------------------------------- The Condor: a small cab between two huge engine barrels

        private static readonly Vector3[] BarrelJets = Pairs(0.93f, 0.86f, -0.30f, 0.93f, 0.84f, 0.75f);
        public static readonly CarShape Barrels = new CarShape
        {
            HalfSpan = 1.62f, WidestZ = 0.6f, RearZ = 2.1f, Accent = Warm, Flame = BlueFlame, Jets = BarrelJets, JetRadius = 0.18f, TrailGap = 0.36f,
            Nozzles = new[] { new CarNozzle(-0.95f, 0.28f, 2.1f, 0.43f), new CarNozzle(0.95f, 0.28f, 2.1f, 0.43f) },
            Hull = BarrelsHull,
        };

        private static void BarrelsHull(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            int n = paint.Sides(10);
            Vector3[] R(float z, float r) => Ring(0.95f, 0.28f, z, r, r, n);
            Vector3[][] barrel = { R(-1.15f, 0.44f), R(-0.95f, 0.52f), R(-0.2f, 0.56f), R(0.95f, 0.54f), R(1.45f, 0.44f) };
            Vector3[][] cab =
            {
                Half(-2.3f, 0.06f, 0.42f, 0.04f, 0.55f, -0.06f, 0.42f, -0.20f), Half(-1.5f, 0.22f, 0.42f, 0.20f, 0.60f, -0.02f, 0.46f, -0.24f),
                Half(-0.6f, 0.40f, 0.36f, 0.38f, 0.50f, 0.04f, 0.42f, -0.24f), Half(0.7f, 0.46f, 0.32f, 0.44f, 0.46f, 0.06f, 0.42f, -0.24f), Half(1.6f, 0.30f, 0.26f, 0.28f, 0.40f, 0.02f, 0.36f, -0.18f),
            };
            if (paint.Detail > 0)
            {
                cab[0] = Half(-2.3f, 0.06f, 0.22f, 0.04f, 0.32f, -0.06f, 0.23f, -0.17f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                paint.Side = glass.Side = lines.Side = panels.Side = side;
                Skin(paint, barrel, true, (i, k) =>
                {
                    int sector = Mathf.Min(k, n - k - 1);
                    bool crown = sector < n / 10;
                    bool shoulder = sector < n / 5;
                    return i switch
                    {
                        0 => Steel,
                        1 => crown || shoulder ? Red : Iron,
                        2 => crown ? Red : shoulder ? RedShade : Iron,
                        _ => Iron.Darkened(0.2f)
                    };
                }, false, false);
                // Intake: glowing ring, dark throat and a spinner.
                Vector3[] lip = R(-1.15f, 0.44f), inner = R(-1.13f, 0.37f), throat = R(-0.8f, 0.30f);
                Vector3[] spinner = R(-0.8f, 0.2f);
                for (int k = 0; k < n; k++)
                {
                    int m = (k + 1) % n;
                    lines.Quad(lip[k], lip[m], inner[m], inner[k], Vector3.Forward, Colors.White);
                    paint.Quad(inner[k], inner[m], throat[m], throat[k], V(0.95f, 0.28f, -1) - inner[k], Black);
                    paint.Tri(V(0.95f, 0.28f, -1.12f), spinner[k], spinner[m], Vector3.Forward, Steel);
                }

                Cap(paint, throat, Vector3.Forward, Black);
                foreach (float z in new[] { -0.2f, 0.95f })
                {
                    Vector3[] a = R(z - 0.03f, 0.575f), b = R(z + 0.03f, 0.575f);
                    for (int k = 0; k < n; k++) lines.Quad(a[k], a[(k + 1) % n], b[(k + 1) % n], b[k], (a[k] + a[(k + 1) % n]) * 0.5f - V(0.95f, 0.28f, z), Colors.White);
                }

                HullDetail.Cowl(paint, panels, 0.95f, 0.28f, 0.55f, -0.13f, 0.88f, Red);
                var skin = HullLoft.Body(paint, cab, false, (i, k) => k == 0 ? (i == 0 ? Cream : Red) : k == 1 ? RedShade : k == 2 ? Iron : IronDark);
                Canopy(glass, lines, -1.55f, 0.24f, -0.75f, 0.34f, 0.41f, 0.70f, 0.35f, 0.24f, 0.48f);
                Plate(paint, lines, new[] { V(0.40f, -0.12f, -2.25f), V(0.80f, -0.12f, -1.95f), V(0.80f, -0.12f, -1.1f), V(0.45f, -0.12f, -1.1f) }, 0.08f, Iron, IronDark, Iron, 0.05f, 0, 1);
                Plate(paint, lines, new[] { V(1.40f, 0.02f, -0.35f), V(1.62f, -0.06f, 0.1f), V(1.62f, -0.06f, 1.1f), V(1.40f, 0.02f, 1.3f) }, 0.07f, Iron, IronDark, Iron, 0.05f, 0, 1, 2);
                if (skin == null)
                {
                    panels.Quad(V(0.06f, 0.475f, 0.55f), V(0.22f, 0.465f, 0.55f), V(0.2f, 0.34f, 1.45f), V(0.06f, 0.35f, 1.45f), Vector3.Up, Colors.White);
                }
                else
                {
                    skin.Trim(panels, 2.87f, 3.84f, 0.45f, Vector3.Up, 0.131f);
                }
                paint.Side = side;
            }

            Pods(paint, Barrels, 0.16f, Iron, Steel);
            foreach (CarNozzle z in Barrels.Nozzles) Exhaust(paint, z, 0.75f, 10, Steel, Cream, Black, 0.55f);
        }
    }
}
