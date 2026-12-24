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

        private static void Pods(MeshPart paint, Vector3[] jets, float radius, float depth, Color side, Color rim)
        {
            paint.Side = 1;
            for (int j = 0; j < 4; j++) JetPod(paint, j, jets[j], radius, depth, side, rim, Black);
        }

        private static void Canopy(MeshPart glass, MeshPart lines, float z0, float y0, float z1, float w1, float y1, float top, float z2, float w2, float y2)
        {
            glass.Skin4(V(0, y0, z0), V(w1, y1, z1), V(0, top, z1 + 0.1f), V(w2, y2, z2), V(0, y2 + 0.06f, z2));
            Line(lines, V(0.01f, y0, z0 - 0.03f), V(w1 + 0.02f, y1, z1), V(0.25f, 1, -0.1f), 0.04f);
            Line(lines, V(w1 + 0.02f, y1, z1), V(w2 + 0.02f, y2, z2), V(0.25f, 1, 0.1f), 0.04f);
        }

        private static void Skin4(this MeshPart glass, Vector3 nose, Vector3 side, Vector3 peak, Vector3 rear, Vector3 rearTop)
        {
            glass.Tri(nose, side, peak, Vector3.Up, Glass);
            glass.Tri(side, rear, peak, Vector3.Up + Vector3.Right, GlassDark);
            glass.Tri(peak, rear, rearTop, Vector3.Up, Glass);
            glass.Tri(rear, rearTop, new Vector3(0, rear.Y, rear.Z), Vector3.Back, GlassDark);
        }

        // ---------------------------------------------------------------- Light 1: needle, swept-forward wings, twin tails, one engine

        private static readonly Vector3[] NeedleJets = Pairs(0.80f, 0.20f, -0.02f, 0.62f, 0.27f, 0.92f);
        public static readonly CarShape Needle = new CarShape
        {
            HalfSpan = 1.5f, WidestZ = -0.5f, RearZ = 1.9f, Accent = Lime, Flame = LimeFlame, Jets = NeedleJets, JetRadius = 0.16f, TrailGap = 0.19f,
            Nozzles = new[] { new CarNozzle(0.0f, 0.12f, 1.95f, 0.27f) },
            Hull = NeedleHull,
        };

        private static void NeedleHull(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            Vector3[][] body =
            {
                Half(-2.35f, 0.00f, 0.03f, -0.01f, 0.05f, -0.05f, 0.03f, -0.08f), Half(-1.5f, 0.10f, 0.10f, 0.08f, 0.19f, -0.02f, 0.11f, -0.14f),
                Half(-0.5f, 0.25f, 0.20f, 0.22f, 0.33f, 0.02f, 0.20f, -0.20f), Half(0.5f, 0.36f, 0.24f, 0.34f, 0.42f, 0.06f, 0.24f, -0.22f),
                Half(1.3f, 0.36f, 0.22f, 0.34f, 0.40f, 0.08f, 0.24f, -0.18f), Half(1.75f, 0.32f, 0.18f, 0.30f, 0.30f, 0.12f, 0.18f, -0.08f),
            };
            for (int side = -1; side <= 1; side += 2)
            {
                paint.Side = glass.Side = lines.Side = panels.Side = side;
                Skin(paint, body, false, (i, k) => k == 0 ? White : k == 1 ? (i % 2 == 0 ? White : WhiteShade) : k == 2 ? Graphite : GraphiteDark);
                Canopy(glass, lines, -1.25f, 0.13f, -0.35f, 0.19f, 0.25f, 0.50f, 0.55f, 0.13f, 0.37f);
                // Forward-swept wing in two panels, with the bright edge leading.
                Plate(paint, lines, new[] { V(0.30f, 0.04f, -0.30f), V(0.98f, 0.02f, -0.52f), V(0.98f, 0.02f, 0.16f), V(0.36f, 0.06f, 0.85f) }, 0.06f, WhiteShade, GraphiteDark, Graphite, 0.05f, 0);
                Plate(paint, lines, new[] { V(0.98f, 0.02f, -0.52f), V(1.48f, 0.16f, -0.86f), V(1.50f, 0.16f, -0.52f), V(0.98f, 0.02f, 0.16f) }, 0.05f, Graphite, GraphiteDark, Graphite, 0.05f, 0, 1);
                // Canted tail, and the little nose wing.
                Plate(paint, lines, new[] { V(0.30f, 0.28f, 0.95f), V(0.66f, 0.86f, 1.62f), V(0.68f, 0.86f, 1.98f), V(0.34f, 0.22f, 1.72f) }, 0.05f, White, WhiteShade, Graphite, 0.05f, 0, 1);
                Plate(paint, lines, new[] { V(0.12f, 0.00f, -1.78f), V(0.56f, -0.04f, -1.52f), V(0.56f, -0.04f, -1.40f), V(0.17f, 0.00f, -1.38f) }, 0.035f, Graphite, GraphiteDark, Graphite, 0.035f, 0);
                panels.Quad(V(0.08f, 0.375f, 0.72f), V(0.19f, 0.36f, 0.72f), V(0.17f, 0.36f, 1.28f), V(0.08f, 0.375f, 1.28f), Vector3.Up, Colors.White);
            }

            Pods(paint, NeedleJets, 0.16f, 0.18f, Graphite, WhiteShade);
            Exhaust(paint, Needle.Nozzles[0], 0.5f, 10, Metal, WhiteShade, Black);
        }

        // ---------------------------------------------------------------- Light 2: two blades with a pod slung between them

        private static readonly Vector3[] BladeJets = Pairs(0.92f, 0.24f, -0.50f, 0.98f, 0.30f, 0.75f);
        public static readonly CarShape Blades = new CarShape
        {
            HalfSpan = 1.28f, WidestZ = 0.9f, RearZ = 1.5f, Accent = Lime, Flame = LimeFlame, Jets = BladeJets, JetRadius = 0.15f, TrailGap = 0.44f,
            Nozzles = new[] { new CarNozzle(0.0f, 0.16f, 1.5f, 0.24f) },
            Hull = BladesHull,
        };

        private static void BladesHull(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            Vector3[] B(float z, float x, float y, float w, float h) => new[] { V(x, y + h, z), V(x + w * 0.7f, y + h * 0.5f, z), V(x + w, y - h * 0.2f, z), V(x, y - h, z), V(x - w, y - h * 0.2f, z), V(x - w * 0.7f, y + h * 0.5f, z) };
            Vector3[][] blade = { B(-2.3f, 0.72f, -0.06f, 0.03f, 0.04f), B(-1.3f, 0.84f, -0.02f, 0.15f, 0.12f), B(0.0f, 0.94f, 0.02f, 0.21f, 0.19f), B(1.1f, 1.0f, 0.06f, 0.18f, 0.19f), B(2.0f, 1.03f, 0.12f, 0.05f, 0.10f) };
            Vector3[][] pod =
            {
                Half(-0.95f, 0.10f, 0.05f, 0.09f, 0.09f, 0.04f, 0.05f, -0.02f), Half(-0.3f, 0.30f, 0.16f, 0.26f, 0.27f, 0.08f, 0.14f, -0.14f),
                Half(0.5f, 0.42f, 0.17f, 0.39f, 0.31f, 0.12f, 0.17f, -0.17f), Half(1.3f, 0.36f, 0.14f, 0.34f, 0.27f, 0.15f, 0.15f, -0.06f),
            };
            for (int side = -1; side <= 1; side += 2)
            {
                paint.Side = glass.Side = lines.Side = panels.Side = side;
                Skin(paint, blade, true, (i, k) => k == 0 || k == 5 ? (i % 2 == 0 ? White : WhiteShade) : k == 1 ? White : k == 4 ? Graphite : GraphiteDark);
                for (int i = 0; i + 1 < blade.Length; i++) Line(lines, blade[i][2] + V(0.005f, 0, 0), blade[i + 1][2] + V(0.005f, 0, 0), V(1, 0.45f, 0), 0.06f);
                Skin(paint, pod, false, (i, k) => k == 0 ? White : k == 1 ? WhiteShade : k == 2 ? Graphite : GraphiteDark);
                Canopy(glass, lines, -0.72f, 0.19f, -0.15f, 0.18f, 0.30f, 0.56f, 0.62f, 0.13f, 0.42f);
                // Struts from the pod to the blades.
                Plate(paint, lines, new[] { V(0.22f, 0.10f, -0.42f), V(0.80f, 0.04f, -0.72f), V(0.84f, 0.04f, -0.42f), V(0.28f, 0.10f, -0.05f) }, 0.05f, Graphite, GraphiteDark, Graphite, 0.04f, 0);
                Plate(paint, lines, new[] { V(0.26f, 0.16f, 0.62f), V(0.88f, 0.10f, 0.50f), V(0.90f, 0.10f, 0.98f), V(0.24f, 0.16f, 1.18f) }, 0.06f, Graphite, GraphiteDark, Graphite, 0.04f, 2);
                // A short upright fin on each blade.
                Plate(paint, lines, new[] { V(1.02f, 0.22f, 1.05f), V(1.12f, 0.62f, 1.62f), V(1.13f, 0.62f, 1.95f), V(1.04f, 0.18f, 1.95f) }, 0.045f, White, WhiteShade, Graphite, 0.05f, 0, 1);
                panels.Quad(V(0.04f, 0.43f, 0.75f), V(0.13f, 0.41f, 0.75f), V(0.11f, 0.375f, 1.2f), V(0.04f, 0.39f, 1.2f), Vector3.Up, Colors.White);
            }

            Pods(paint, BladeJets, 0.15f, 0.12f, Graphite, WhiteShade);
            Exhaust(paint, Blades.Nozzles[0], 0.35f, 10, Metal, WhiteShade, Black);
        }

        // ---------------------------------------------------------------- Light 3: a small kite with raised gull wings and a slit engine

        private static readonly Vector3[] KiteJets = Pairs(0.52f, 0.30f, 0.10f, 0.86f, 0.52f, 0.72f);
        public static readonly CarShape Kite = new CarShape
        {
            HalfSpan = 1.45f, WidestZ = 1.55f, RearZ = 1.6f, Accent = Lime, Flame = LimeFlame, Jets = KiteJets, JetRadius = 0.16f, TrailGap = 0.16f,
            Nozzles = new[] { new CarNozzle(V(0.0f, 0.06f, 1.62f), 0.2f, new Vector2(2.1f, 0.62f), 0.9f) },
            Hull = KiteHull,
        };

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
                Skin(paint, body, false, (i, k) => k == 0 ? Graphite : k == 1 ? (i % 2 == 0 ? White : WhiteShade) : k == 2 ? GraphiteDark : Black);
                Canopy(glass, lines, -1.35f, 0.12f, -0.55f, 0.17f, 0.20f, 0.44f, 0.75f, 0.11f, 0.28f);
                // Wing rising steeply out of the shoulder, then its bright tip panel.
                Plate(paint, lines, new[] { V(0.30f, 0.12f, -0.75f), V(0.98f, 0.56f, 0.45f), V(1.02f, 0.56f, 1.28f), V(0.40f, 0.16f, 1.35f) }, 0.06f, White, Graphite, Graphite, 0.05f, 0, 2);
                Plate(paint, lines, new[] { V(0.98f, 0.56f, 0.45f), V(1.42f, 0.98f, 1.28f), V(1.45f, 0.98f, 1.72f), V(1.02f, 0.56f, 1.28f) }, 0.045f, Graphite, GraphiteDark, Graphite, 0.05f, 0, 1, 2);
                Line(lines, body[0][2], body[1][2], V(1, 0.6f, 0), 0.05f);
                panels.Quad(V(0.07f, 0.29f, 0.95f), V(0.2f, 0.275f, 0.95f), V(0.2f, 0.25f, 1.38f), V(0.07f, 0.26f, 1.38f), Vector3.Up, Colors.White);
            }

            Pods(paint, KiteJets, 0.16f, 0.14f, Graphite, WhiteShade);
            Exhaust(paint, Kite.Nozzles[0], 0.3f, 12, Metal, WhiteShade, Black);
        }

        // ---------------------------------------------------------------- Heavy 1: a small cab between two huge engine barrels

        private static readonly Vector3[] BarrelJets = Pairs(0.93f, 0.86f, -0.30f, 0.93f, 0.84f, 0.75f);
        public static readonly CarShape Barrels = new CarShape
        {
            HalfSpan = 1.62f, WidestZ = 0.6f, RearZ = 2.1f, Accent = Warm, Flame = BlueFlame, Jets = BarrelJets, JetRadius = 0.18f, TrailGap = 0.36f,
            Nozzles = new[] { new CarNozzle(-0.95f, 0.28f, 2.1f, 0.43f), new CarNozzle(0.95f, 0.28f, 2.1f, 0.43f) },
            Hull = BarrelsHull,
        };

        private static void BarrelsHull(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            const int n = 10;
            Vector3[] R(float z, float r) => Ring(0.95f, 0.28f, z, r, r, n);
            Vector3[][] barrel = { R(-1.15f, 0.44f), R(-0.95f, 0.52f), R(-0.2f, 0.56f), R(0.95f, 0.54f), R(1.45f, 0.44f) };
            Vector3[][] cab =
            {
                Half(-2.3f, 0.06f, 0.42f, 0.04f, 0.55f, -0.06f, 0.42f, -0.20f), Half(-1.5f, 0.22f, 0.42f, 0.20f, 0.60f, -0.02f, 0.46f, -0.24f),
                Half(-0.6f, 0.40f, 0.36f, 0.38f, 0.50f, 0.04f, 0.42f, -0.24f), Half(0.7f, 0.46f, 0.32f, 0.44f, 0.46f, 0.06f, 0.42f, -0.24f), Half(1.6f, 0.30f, 0.26f, 0.28f, 0.40f, 0.02f, 0.36f, -0.18f),
            };
            for (int side = -1; side <= 1; side += 2)
            {
                paint.Side = glass.Side = lines.Side = panels.Side = side;
                Skin(paint, barrel, true, (i, k) => i == 0 ? Steel : i == 1 ? (k == 9 || k == 0 ? Red : k is 1 or 8 ? Red : Iron) : i == 2 ? (k == 9 || k == 0 ? Red : k is 1 or 8 ? RedShade : Iron) : Iron.Darkened(0.2f), false, false);
                // Intake: glowing ring, dark throat and a spinner.
                Vector3[] lip = R(-1.15f, 0.44f), inner = R(-1.13f, 0.37f), throat = R(-0.8f, 0.30f);
                for (int k = 0; k < n; k++)
                {
                    int m = (k + 1) % n;
                    lines.Quad(lip[k], lip[m], inner[m], inner[k], Vector3.Forward, Colors.White);
                    paint.Quad(inner[k], inner[m], throat[m], throat[k], V(0.95f, 0.28f, -1) - inner[k], Black);
                    paint.Tri(V(0.95f, 0.28f, -1.12f), Ring(0.95f, 0.28f, -0.8f, 0.2f, 0.2f, n)[k], Ring(0.95f, 0.28f, -0.8f, 0.2f, 0.2f, n)[m], Vector3.Forward, Steel);
                }

                Cap(paint, throat, Vector3.Forward, Black);
                foreach (float z in new[] { -0.2f, 0.95f })
                {
                    Vector3[] a = R(z - 0.03f, 0.575f), b = R(z + 0.03f, 0.575f);
                    for (int k = 0; k < n; k++) lines.Quad(a[k], a[(k + 1) % n], b[(k + 1) % n], b[k], (a[k] + a[(k + 1) % n]) * 0.5f - V(0.95f, 0.28f, z), Colors.White);
                }

                Skin(paint, cab, false, (i, k) => k == 0 ? (i == 0 ? Cream : Red) : k == 1 ? RedShade : k == 2 ? Iron : IronDark);
                Canopy(glass, lines, -1.55f, 0.24f, -0.75f, 0.34f, 0.41f, 0.70f, 0.35f, 0.24f, 0.48f);
                Plate(paint, lines, new[] { V(0.40f, -0.12f, -2.25f), V(0.80f, -0.12f, -1.95f), V(0.80f, -0.12f, -1.1f), V(0.45f, -0.12f, -1.1f) }, 0.08f, Iron, IronDark, Iron, 0.05f, 0, 1);
                Plate(paint, lines, new[] { V(1.40f, 0.02f, -0.35f), V(1.62f, -0.06f, 0.1f), V(1.62f, -0.06f, 1.1f), V(1.40f, 0.02f, 1.3f) }, 0.07f, Iron, IronDark, Iron, 0.05f, 0, 1, 2);
                panels.Quad(V(0.06f, 0.475f, 0.55f), V(0.22f, 0.465f, 0.55f), V(0.2f, 0.34f, 1.45f), V(0.06f, 0.35f, 1.45f), Vector3.Up, Colors.White);
                paint.Side = side;
            }

            Pods(paint, BarrelJets, 0.18f, 0.16f, Iron, Steel);
            foreach (CarNozzle z in Barrels.Nozzles) Exhaust(paint, z, 0.75f, 10, Steel, Cream, Black, 0.55f);
        }

        // ---------------------------------------------------------------- Heavy 2: a broad hammer-nosed slab with a wall of three engines

        private static readonly Vector3[] HammerJets = Pairs(1.12f, 0.42f, -0.75f, 1.30f, 0.58f, 0.62f);
        public static readonly CarShape Hammer = new CarShape
        {
            HalfSpan = 1.88f, WidestZ = -1.55f, RearZ = 2.05f, Accent = Warm, Flame = BlueFlame, Jets = HammerJets, JetRadius = 0.2f, TrailGap = 0.44f,
            Nozzles = new[] { new CarNozzle(-0.82f, 0.22f, 2.02f, 0.34f), new CarNozzle(0.0f, 0.26f, 2.1f, 0.38f), new CarNozzle(0.82f, 0.22f, 2.02f, 0.34f) },
            Hull = HammerHull,
        };

        private static void HammerHull(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            Vector3[][] body =
            {
                Half(-1.75f, 0.10f, 0.50f, 0.10f, 0.75f, -0.04f, 0.6f, -0.2f), Half(-0.9f, 0.32f, 0.62f, 0.30f, 1.10f, 0.02f, 0.85f, -0.24f),
                Half(0.2f, 0.50f, 0.72f, 0.48f, 1.42f, 0.08f, 1.05f, -0.25f), Half(1.1f, 0.66f, 0.85f, 0.62f, 1.46f, 0.12f, 1.1f, -0.24f), Half(1.65f, 0.62f, 0.95f, 0.56f, 1.30f, 0.12f, 1.05f, -0.16f),
            };
            for (int side = -1; side <= 1; side += 2)
            {
                paint.Side = glass.Side = lines.Side = panels.Side = side;
                Skin(paint, body, false, (i, k) => k == 0 ? (i == 0 ? Iron : Red) : k == 1 ? (i % 2 == 0 ? RedShade : Red) : k == 2 ? Iron : IronDark);
                // The hammer: a thick blunt bar across the nose.
                Skin(paint, new[] { new[] { V(0, 0.08f, -2.3f), V(1.45f, 0.06f, -2.12f), V(1.5f, -0.04f, -2.14f), V(1.45f, -0.18f, -2.05f), V(0, -0.18f, -2.2f) },
                                    new[] { V(0, 0.18f, -1.85f), V(1.75f, 0.14f, -1.72f), V(1.88f, -0.02f, -1.7f), V(1.75f, -0.2f, -1.7f), V(0, -0.22f, -1.8f) },
                                    new[] { V(0, 0.16f, -1.35f), V(1.72f, 0.12f, -1.3f), V(1.84f, -0.02f, -1.3f), V(1.72f, -0.18f, -1.3f), V(0, -0.2f, -1.35f) } }, false,
                    (i, k) => k == 0 ? (i == 0 ? Cream : Red) : k == 1 ? Iron : IronDark);
                Line(lines, V(0, -0.02f, -2.3f), V(1.5f, -0.04f, -2.14f), V(0, 0.2f, -1), 0.07f);
                Line(lines, V(1.5f, -0.03f, -2.14f), V(1.89f, -0.02f, -1.7f), V(1, 0.2f, -0.8f), 0.07f);
                Canopy(glass, lines, -1.3f, 0.21f, -0.6f, 0.42f, 0.40f, 0.72f, 0.3f, 0.34f, 0.52f);
                // Tail plate standing at each rear corner.
                Plate(paint, lines, new[] { V(1.36f, 0.18f, 0.75f), V(1.60f, 0.80f, 1.35f), V(1.64f, 0.80f, 1.95f), V(1.42f, -0.02f, 1.85f), V(1.40f, -0.02f, 0.75f) }, 0.08f, Red, RedShade, Iron, 0.06f, 0, 1);
                panels.Quad(V(0.12f, 0.63f, 0.75f), V(0.5f, 0.605f, 0.75f), V(0.5f, 0.66f, 1.08f), V(0.12f, 0.675f, 1.08f), Vector3.Up, Colors.White);
                Line(lines, body[2][2], body[3][2], V(1, 0.5f, 0), 0.06f);
                Line(lines, body[1][2], body[2][2], V(1, 0.5f, 0), 0.06f);
            }

            Pods(paint, HammerJets, 0.2f, 0.26f, Iron, Steel);
            foreach (CarNozzle z in Hammer.Nozzles) Exhaust(paint, z, 0.55f, 8, Steel, Cream, Black, 0.55f);
        }

        // ---------------------------------------------------------------- Heavy 3: one colossal turbine over two pontoons

        private static readonly Vector3[] TurbineJets = Pairs(1.32f, 0.36f, -0.85f, 1.38f, 0.40f, 0.85f);
        public static readonly CarShape Turbine = new CarShape
        {
            HalfSpan = 1.72f, WidestZ = 0.4f, RearZ = 2.1f, Accent = Warm, Flame = BlueFlame, Jets = TurbineJets, JetRadius = 0.19f, TrailGap = 0.62f,
            Nozzles = new[] { new CarNozzle(0.0f, 0.62f, 2.0f, 0.62f) },
            Hull = TurbineHull,
        };

        private static void TurbineHull(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            const int n = 12;
            Vector3[] R(float z, float r) => Ring(0, 0.62f, z, r, r, n);
            Vector3[] P(float z, float w, float h, float y) => Box(1.36f, y, z, w, h, Mathf.Min(w, h) * 0.45f);
            Vector3[][] pontoon = { P(-2.25f, 0.14f, 0.08f, -0.08f), P(-1.6f, 0.30f, 0.17f, -0.03f), P(0.0f, 0.35f, 0.23f, 0.0f), P(1.4f, 0.33f, 0.22f, 0.02f), P(1.95f, 0.2f, 0.14f, 0.02f) };
            Vector3[][] cab =
            {
                Half(-1.95f, 0.02f, 0.34f, 0.01f, 0.44f, -0.06f, 0.34f, -0.18f), Half(-1.1f, 0.24f, 0.36f, 0.22f, 0.56f, 0.0f, 0.44f, -0.22f),
                Half(0.0f, 0.36f, 0.40f, 0.34f, 0.62f, 0.02f, 0.48f, -0.24f), Half(1.4f, 0.30f, 0.36f, 0.28f, 0.52f, 0.02f, 0.42f, -0.2f),
            };
            for (int side = -1; side <= 1; side += 2)
            {
                paint.Side = glass.Side = lines.Side = panels.Side = side;
                Skin(paint, pontoon, true, (i, k) => k == 0 ? (i == 0 ? Cream : Red) : k is 1 or 7 ? RedShade : k is 2 or 6 ? Iron : IronDark);
                for (int i = 0; i + 1 < pontoon.Length; i++) Line(lines, (pontoon[i][2] + pontoon[i][3]) * 0.5f, (pontoon[i + 1][2] + pontoon[i + 1][3]) * 0.5f, V(1, 0.2f, 0), 0.07f);
                Skin(paint, cab, false, (i, k) => k == 0 ? Red : k == 1 ? RedShade : k == 2 ? Iron : IronDark);
                Canopy(glass, lines, -1.45f, 0.17f, -0.75f, 0.33f, 0.30f, 0.60f, 0.0f, 0.28f, 0.38f);
                foreach (float z in new[] { -0.55f, 0.95f })
                    Plate(paint, lines, new[] { V(0.5f, 0.06f, z - 0.35f), V(1.1f, 0.02f, z - 0.25f), V(1.1f, 0.02f, z + 0.25f), V(0.5f, 0.06f, z + 0.35f) }, 0.12f, Iron, IronDark, Iron, 0.05f, 2);
                // Braces holding the turbine.
                Plate(paint, lines, new[] { V(1.18f, 0.18f, 0.45f), V(1.22f, 0.18f, 1.45f), V(0.60f, 0.52f, 1.35f), V(0.60f, 0.52f, 0.65f) }, 0.1f, Red, RedShade, Iron, 0.05f, 1);
            }

            paint.Side = lines.Side = 1;
            Vector3[][] shell = { R(-0.1f, 0.62f), R(0.12f, 0.72f), R(0.9f, 0.75f), R(1.5f, 0.66f) };
            Skin(paint, shell, true, (i, k) => i == 0 ? Steel : i == 1 ? (k is 11 or 0 or 10 or 1 or 9 ? Red : Iron) : Iron.Darkened(0.15f), false, false);
            Vector3[] lip = R(-0.1f, 0.62f), inner = R(-0.08f, 0.53f), throat = R(0.3f, 0.46f), spin = R(0.3f, 0.26f), band0 = R(0.86f, 0.765f), band1 = R(0.93f, 0.765f);
            for (int k = 0; k < n; k++)
            {
                int m = (k + 1) % n;
                lines.Quad(lip[k], lip[m], inner[m], inner[k], Vector3.Forward, Colors.White);
                paint.Quad(inner[k], inner[m], throat[m], throat[k], V(0, 0.62f, 0) - inner[k], Black);
                paint.Tri(V(0, 0.62f, -0.12f), spin[k], spin[m], Vector3.Forward, Steel);
                lines.Quad(band0[k], band0[m], band1[m], band1[k], (band0[k] + band0[m]) * 0.5f - V(0, 0.62f, 0.86f), Colors.White);
            }

            Cap(paint, throat, Vector3.Forward, Black);
            Pods(paint, TurbineJets, 0.19f, 0.2f, Iron, Steel);
            Exhaust(paint, Turbine.Nozzles[0], 0.7f, 12, Steel, Cream, Black, 0.55f);
        }
    }
}
