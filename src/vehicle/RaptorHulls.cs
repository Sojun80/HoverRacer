using Godot;
using static HoverRacer.HullKit;
using MeshPart = HoverRacer.CraftModel.MeshPart;

namespace HoverRacer
{
    /// <summary>Two procedural racers. Coordinates in metres, nose toward -Z.</summary>
    internal static class RaptorHulls
    {
        private static readonly Color Coal = new Color("#23232c");
        private static readonly Color Belly = new Color("#10111a");
        private static readonly Color Alloy = new Color("#595765");
        private static readonly Color Sun = new Color("#f7b900");
        private static readonly Color Honey = new Color("#ba7608");
        private static readonly Color Plum = new Color("#732b82");
        private static readonly Color Grape = new Color("#401748");
        private static readonly Color Copper = new Color("#c56a3d");
        private static readonly Color Gold = new Color("#eea163");

        public static readonly CarShape Kestrel = new CarShape
        {
            HalfSpan = 1.38f, WidestZ = 0.92f, RearZ = 1.83f, TrailGap = 0.22f,
            Accent = new Color("#21f5a6"), Flame = new Color("#6bffcc"),
            JetRadius = 0.148f,
            Jets = PairJets(0.94f, 0.43f, -0.30f, 0.57f),
            Nozzles = new[]
            {
                new CarNozzle(V(-0.94f, 0.025f, 1.83f), 0.18f, new Vector2(1.69f, 0.68f), 0.94f),
                new CarNozzle(V( 0.94f, 0.025f, 1.83f), 0.18f, new Vector2(1.69f, 0.68f), 0.94f)
            },
            Hull = BuildKestrel
        };

        public static readonly CarShape Osprey = new CarShape
        {
            HalfSpan = 1.56f, WidestZ = 1.13f, RearZ = 2.08f, TrailGap = 0.30f,
            Accent = new Color("#c969ff"), Flame = new Color("#da8dff"),
            JetRadius = 0.157f,
            Jets = PairJets(0.96f, 0.52f, -0.26f, 0.51f),
            Nozzles = new[] { new CarNozzle(0.0f, 0.29f, 2.08f, 0.51f, 1.12f) },
            Hull = BuildOsprey
        };

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static Vector3[] PairJets(float x, float y, float front, float rear)
        {
            return new[] { V(-x, y, front), V(x, y, front), V(-x, y, rear), V(x, y, rear) };
        }

        private static void FitJets(MeshPart paint, CarShape shape)
        {
            paint.Side = 1;
            for (int j = 0; j < shape.Jets.Length; j++)
            {
                JetPod(paint, j, shape.Jets[j], shape.JetRadius, 0.19f, Coal, Alloy, Belly);
            }
        }

        // Full-width cockpit, set down into the deck so its lower rim stays hidden.
        private static void Cockpit(MeshPart glass, float z, float y, Color tint)
        {
            glass.Side = 1;
            if (glass.Detail > 0)
            {
                HullLoft.Bubble(glass, 0, z - 0.065f, y, 0.84f, 0.33f, 0.32f, tint, 0.06f);
                return;
            }
            Vector3[][] canopy =
            {
                Box(0, y - 0.125f, z - 0.96f, 0.14f, 0.055f, 0.035f),
                Box(0, y + 0.07f, z - 0.21f, 0.31f, 0.205f, 0.115f),
                Box(0, y + 0.08f, z + 0.27f, 0.30f, 0.225f, 0.115f),
                Box(0, y - 0.04f, z + 0.68f, 0.19f, 0.09f, 0.05f)
            };
            Skin(glass, canopy, true, (i, k) => k == 0 ? tint : tint.Darkened(k is 1 or 7 ? 0.25f : 0.56f));
        }

        private static void BuildKestrel(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            // Leave the fork open ahead of the cockpit. Each ski widens into an engine pod.
            Vector3[][] tub =
            {
                Half(-1.03f, 0.13f, 0.39f, 0.11f, 0.55f, 0.01f, 0.42f, -0.15f),
                Half(-0.66f, 0.30f, 0.42f, 0.27f, 0.63f, 0.02f, 0.48f, -0.22f),
                Half( 0.95f, 0.32f, 0.41f, 0.30f, 0.64f, 0.03f, 0.47f, -0.21f),
                Half( 1.50f, 0.22f, 0.36f, 0.20f, 0.60f, 0.01f, 0.39f, -0.12f)
            };
            Vector3[][] ski =
            {
                Box(0.76f, -0.04f, -2.34f, 0.075f, 0.044f, 0.021f),
                Box(0.81f,  0.01f, -1.91f, 0.210f, 0.100f, 0.055f),
                Box(0.91f,  0.09f, -0.68f, 0.420f, 0.250f, 0.100f),
                Box(0.94f,  0.09f,  0.92f, 0.440f, 0.250f, 0.100f),
                Box(0.94f,  0.18f,  1.30f, 0.420f, 0.340f, 0.095f),
                Box(0.94f,  0.17f,  1.66f, 0.390f, 0.350f, 0.075f)
            };
            for (int side = -1; side <= 1; side += 2)
            {
                paint.Side = lines.Side = panels.Side = side;
                HullLoft.Body(paint, tub, false, (i, k) => k == 0 ? Coal : Belly);
                var shell = HullLoft.Body(paint, ski, true, (i, k) => k switch
                {
                    0 or 1 or 7 => Sun,
                    2 or 6 => Honey,
                    _ => i < 2 ? Honey.Darkened(0.30f) : Coal
                });

                // Two raked stripes follow the sloping top of the ski.
                Vector3 Stripe(int point, float t) => ski[1][point].Lerp(ski[2][point], t) + Vector3.Up * 0.004f;
                foreach (float t in new[] { 0.27f, 0.54f })
                {
                    if (shell == null)
                    {
                        paint.Quad(Stripe(0, t + 0.18f), Stripe(1, t), Stripe(1, t + 0.12f),
                            Stripe(0, t + 0.30f), Vector3.Up, Coal);
                        continue;
                    }
                    Vector3 Mark(float f, float offset)
                    {
                        return shell.At(1 + t + (1 - f) * 0.18f + offset, 0.06f + f * 0.88f) + Vector3.Up * 0.009f;
                    }
                    int count = 4 * paint.Detail;
                    for (int j = 0; j < count; j++)
                    {
                        float a = (float)j / count, b = (float)(j + 1) / count;
                        paint.Quad(Mark(a, 0), Mark(b, 0), Mark(b, 0.12f), Mark(a, 0.12f), Vector3.Up, Coal);
                    }
                }

                HullDetail.Vent(paint, panels, V(0.94f, 0.43f, 1.11f), V(0.26f, 0, 0), V(0, 0.085f, 0.18f));
                if (paint.Detail >= 2)
                {
                    HullDetail.Vent(paint, lines, V(0.94f, 0.34f, 0.135f), V(0.19f, 0, 0), V(0, 0, 0.165f));
                    HullDetail.Rail(paint, shell.At(2, 0.98f), shell.At(3, 0.98f), Vector3.Up, 0.024f);
                    HullDetail.Rail(paint, shell.At(2, 0.02f), shell.At(3, 0.02f), Vector3.Up, 0.024f);
                    shell.Trim(lines, 1, 4, 2.42f, Vector3.Right, 0.028f);
                    if (paint.Detail == 3)
                    {
                        HullDetail.Vent(paint, panels, V(0.98f, 0.332f, 1.66f), V(0.24f, 0, 0), V(0, -0.119f, 0));
                    }
                }

                if (shell != null)
                {
                    int steps = 4 * paint.Detail;
                    for (int j = 0; j < steps; j++)
                    {
                        float a = 2f * j / steps, b = 2f * (j + 1) / steps;
                        Vector3 offset = (Vector3.Up + Vector3.Right) * 0.006f;
                        lines.Quad(shell.At(5, a) + offset, shell.At(5, b) + offset,
                            shell.At(4.82f, b) + offset, shell.At(4.82f, a) + offset, offset, Colors.White);
                    }
                    continue;
                }

                // A mint band wraps across the tail and down the outer chamfer.
                for (int k = 0; k < 2; k++)
                {
                    Vector3 a = ski[5][k], b = ski[5][k + 1];
                    Vector3 normal = k == 0 ? Vector3.Up : (Vector3.Up + Vector3.Right).Normalized();
                    Vector3 offset = normal * 0.005f;
                    lines.Quad(a + offset, b + offset, ski[4][k + 1].Lerp(b, 0.82f) + offset,
                        ski[4][k].Lerp(a, 0.82f) + offset, normal, Colors.White);
                }
                panels.Quad(V(0.60f, 0.185f, 1.666f), V(0.68f, 0.185f, 1.666f),
                    V(0.68f, 0.42f, 1.666f), V(0.60f, 0.42f, 1.666f), Vector3.Back, Colors.White);
            }

            Cockpit(glass, 0.23f, 0.30f, new Color("#20525b"));
            FitJets(paint, Kestrel);
            foreach (CarNozzle nozzle in Kestrel.Nozzles)
            {
                Exhaust(paint, nozzle, 0.32f, 12, Coal, Alloy, Belly);
            }
        }

        // A copper spine and two broad, level jet decks, all in one skin.
        private static Vector3[] Section(float z, float peak, float stripe, float inner, float deck,
            float edge, float beam, float waist, float keel)
        {
            return new[]
            {
                V(0, peak, z), V(stripe, peak - 0.035f, z), V(inner, deck, z), V(edge, deck, z),
                V(beam, waist, z), V(beam * 0.71f, keel, z), V(0, keel, z)
            };
        }

        private static void BuildOsprey(MeshPart paint, MeshPart glass, MeshPart lines, MeshPart panels)
        {
            Vector3[][] delta =
            {
                Section(-2.34f, 0.065f, 0.11f, 0.14f, 0.02f, 0.16f, 0.18f, -0.04f, -0.10f),
                Section(-1.26f, 0.310f, 0.27f, 0.49f, 0.21f, 0.63f, 0.82f,  0.00f, -0.19f),
                Section(-0.62f, 0.465f, 0.35f, 0.63f, 0.43f, 1.17f, 1.28f,  0.08f, -0.24f),
                Section( 0.79f, 0.505f, 0.35f, 0.66f, 0.43f, 1.29f, 1.52f,  0.08f, -0.25f),
                Section( 1.13f, 0.680f, 0.28f, 0.66f, 0.43f, 1.32f, 1.56f,  0.08f, -0.25f),
                Section( 1.60f, 0.745f, 0.24f, 0.67f, 0.36f, 1.30f, 1.47f,  0.02f, -0.20f)
            };
            for (int side = -1; side <= 1; side += 2)
            {
                paint.Side = lines.Side = panels.Side = side;
                var deck = HullLoft.Body(paint, delta, false, (i, k) => k switch
                {
                    0 => i < 3 ? Copper : Plum,
                    1 => Plum.Darkened(0.16f),
                    2 => Plum,
                    3 => Grape,
                    4 => Coal,
                    _ => Belly
                });
                // Recessed-looking strip on the bevel, clear of the four jet lights.
                deck?.Trim(lines, 1, 4, 3.68f, V(1, 0.5f, -0.15f), 0.045f);
                for (int i = 1; deck == null && i <= 3; i++)
                {
                    Vector3 a = delta[i][3].Lerp(delta[i][4], 0.68f);
                    Vector3 b = delta[i + 1][3].Lerp(delta[i + 1][4], 0.68f);
                    Line(lines, a, b, V(1, 0.5f, -0.15f), 0.045f);
                }

                HullDetail.Vent(paint, panels, V(0.918f, 0.43f, 0.94f), V(0.204f, 0, 0), V(0, 0, 0.184f));
                if (paint.Detail >= 2)
                {
                    HullDetail.Vent(paint, lines, V(1.301f, 0.72f, 1.39f), V(0, -0.18f, -0.11f), V(0, 0, 0.21f));
                    HullDetail.Rail(paint, deck.At(2, 2.95f), deck.At(3, 2.95f), Vector3.Up, 0.033f);
                    HullDetail.Rail(paint, deck.At(2, 2.05f), deck.At(3, 2.05f), Vector3.Up);
                }

                // Vertical knife fins. Leave the centre clear to see the whole turbine.
                Vector3 a0 = V(1.245f, 0.34f, 0.69f), b0 = V(1.245f, 0.34f, 1.59f);
                Vector3 a1 = V(1.245f, 0.98f, 1.30f), b1 = V(1.245f, 0.98f, 1.77f);
                Vector3 a2 = V(1.245f, 1.12f, 1.44f), b2 = V(1.245f, 1.12f, 1.81f);
                Plate(paint, lines, new[] { a0, a1, b1, b0 }, 0.112f, Plum, Grape, Grape, 0.035f, 2);
                Plate(paint, lines, new[] { a1, a2, b2, b1 }, 0.112f, Copper, Copper, Gold, 0.035f);
                panels.Quad(V(0.75f, 0.16f, 1.606f), V(1.23f, 0.16f, 1.606f),
                    V(1.17f, 0.22f, 1.606f), V(0.72f, 0.22f, 1.606f), Vector3.Back, Colors.White);
            }

            Cockpit(glass, -0.13f, 0.46f, new Color("#6a3920"));
            FitJets(paint, Osprey);
            Exhaust(paint, Osprey.Nozzles[0], 0.74f, 16, Copper, Gold, Belly, 0.60f);
        }
    }
}
