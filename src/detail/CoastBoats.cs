using Godot;
using System;

namespace HoverRacer
{
    /// <summary>The boats of Riviera Keys. Every one floats on y = 0 with its bow toward -z.</summary>
    public static class CoastBoats
    {
        private static readonly Color White = Shape.Of(new Color(0.96f, 0.96f, 0.95f), Shape.Gloss);
        private static readonly Color Cream = Shape.Of(new Color(0.93f, 0.89f, 0.80f), Shape.Matte);
        private static readonly Color Teak = Shape.Of(new Color(0.72f, 0.54f, 0.36f), Shape.Matte);
        private static readonly Color TeakDark = Shape.Of(new Color(0.55f, 0.38f, 0.24f), Shape.Matte);
        private static readonly Color Wood = Shape.Of(new Color(0.50f, 0.22f, 0.10f), Shape.Gloss);
        private static readonly Color Glass = Shape.Of(new Color(0.03f, 0.06f, 0.09f), Shape.Glass);
        private static readonly Color Steel = Shape.Of(new Color(0.80f, 0.83f, 0.86f), Shape.Gloss);
        private static readonly Color Dark = Shape.Of(new Color(0.12f, 0.13f, 0.16f), Shape.Matte);
        private static readonly Color Own = Shape.Of(Colors.White, Shape.GlossTint);   // each copy's own colour
        private static readonly Color OwnCloth = Shape.Of(Colors.White, Shape.MatteTint);
        private static readonly Color Lamp = Shape.Of(new Color(1.0f, 0.95f, 0.80f), Shape.Light);

        /// <summary>The curve along the top of a hull: t runs 0 at the stern to 1 at the bow.</summary>
        private struct Hull
        {
            public float Length, Beam, Side, Sheer, Rake;

            public float Half(float t)
            {
                return Beam * 0.5f * (t < 0.42f ? Mathf.Lerp(0.86f, 1.0f, Mathf.SmoothStep(0.0f, 0.42f, t)) : Mathf.Pow(Mathf.Max(1.0f - Mathf.Pow((t - 0.42f) / 0.58f, 2.3f), 0.0f), 0.85f));
            }

            /// <summary>A point on the skin: v is 0 at the keel line and 1 at the deck edge.</summary>
            public Vector3 Skin(float t, float v, float side)
            {
                float narrow = Mathf.Lerp(0.88f, 0.30f, t * t);
                float y = Mathf.Lerp(-0.5f, Side * (1.0f + Sheer * t * t), v);
                float z = Length * 0.5f - t * Length + (1.0f - v) * Rake * t * t * t - (1.0f - t) * (1.0f - v) * Side * 0.25f;
                return new Vector3(side * Half(t) * Mathf.Lerp(narrow, 1.0f, Mathf.Pow(v, 0.75f)), y, z);
            }

            public Vector3 Deck(float t, float side, float inset = 0.0f, float up = 0.0f)
            {
                Vector3 p = Skin(t, 1.0f, side);
                p.X = side * Mathf.Max(Mathf.Abs(p.X) - inset, 0.0f);
                p.Y += up;
                return p;
            }
        }

        private static void AddHull(Shape s, Hull h, int tier, int stations, Color boot, Color stripe, Color top, Color deck, float bulwark)
        {
            if (tier > 0)
            {
                stations *= tier + 1;
                // Follow the sheer all the way to the bow. A pale rubbing strip
                // and dark boot line pick out the curve on both light and dark hulls.
                float radius = Mathf.Clamp(h.Beam * 0.017f, 0.038f, 0.105f);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int k = 0; k < stations; k++)
                    {
                        float a = k / (float)stations, b = (k + 1) / (float)stations;
                        s.Tube(h.Skin(a, 1, side), h.Skin(b, 1, side), radius, radius, 4 + tier, Cream);
                        if (tier >= 2)
                        {
                            Vector3 offset = new Vector3(0.009f * side, 0, 0);
                            s.Quad(h.Skin(a, 0.38f, side) + offset, h.Skin(b, 0.38f, side) + offset,
                                   h.Skin(b, 0.43f, side) + offset, h.Skin(a, 0.43f, side) + offset, Dark);
                        }
                    }
                }
            }

            float[] levels = { 0.0f, 0.24f, 0.32f, 0.70f, 1.0f };
            Color[] colors = { boot, stripe, top, top };
            for (int n = 0; n < stations; n++)
            {
                float t0 = n / (float)stations, t1 = (n + 1) / (float)stations;
                for (int k = 0; k < 4; k++)
                {
                    foreach (float side in new[] { -1.0f, 1.0f })
                    {
                        s.Quad(h.Skin(t0, levels[k], side), h.Skin(t1, levels[k], side), h.Skin(t1, levels[k + 1], side), h.Skin(t0, levels[k + 1], side), colors[k]);
                    }
                }

                s.Quad(h.Skin(t0, 0, -1), h.Skin(t0, 0, 1), h.Skin(t1, 0, 1), h.Skin(t1, 0, -1), boot); // seen from the tunnel

                // Deck a little below the top of the sides, with the inside of the bulwark.
                Vector3 a = h.Deck(t0, -1, 0.10f), b = h.Deck(t0, 1, 0.10f), c = h.Deck(t1, 1, 0.10f), d = h.Deck(t1, -1, 0.10f), low = Vector3.Down * bulwark;
                s.Quad(a + low, b + low, c + low, d + low, deck);
                s.Quad(a, a + low, d + low, d, top);
                s.Quad(b, b + low, c + low, c, top);
                s.Quad(h.Deck(t0, -1), a, d, h.Deck(t1, -1), top);
                s.Quad(h.Deck(t0, 1), b, c, h.Deck(t1, 1), top);
            }

            for (int k = 0; k < 4; k++)
            {
                s.Quad(h.Skin(0, levels[k], -1), h.Skin(0, levels[k], 1), h.Skin(0, levels[k + 1], 1), h.Skin(0, levels[k + 1], -1), colors[k]);
            }
        }

        /// <summary>
        /// One deck of a superstructure, seen from above a box with a narrower,
        /// raked front. Windows run round it between the two shares of its height.
        /// </summary>
        private static void AddCabin(Shape s, float y, float high, float back, float front, float half, float nose, float rakeFront, float rakeBack, float glass0, float glass1, Color wall, bool backGlass = true)
        {
            Vector3[] Ring(float f, float grow)
            {
                float zb = back - rakeBack * f + grow, zf = front + rakeFront * f - grow, zm = Mathf.Lerp(zb, zf, 0.58f), w = half - f * 0.14f * high + grow, n = nose - f * 0.10f * high + grow;
                float yy = y + high * f;
                return new[] { new Vector3(-w, yy, zb), new Vector3(w, yy, zb), new Vector3(w, yy, zm), new Vector3(n, yy, zf), new Vector3(-n, yy, zf), new Vector3(-w, yy, zm) };
            }

            float[] at = { 0.0f, glass0, glass1, 1.0f };
            for (int k = 0; k < 3; k++)
            {
                Vector3[] a = Ring(at[k], 0.0f), b = Ring(at[k + 1], 0.0f);
                for (int i = 0; i < 6; i++)
                {
                    int j = (i + 1) % 6;
                    s.Quad(a[i], a[j], b[j], b[i], k == 1 && (i > 0 || backGlass) ? Glass : wall);
                }
            }

            // A roof that overhangs a little.
            Vector3[] r0 = Ring(1.0f, 0.22f), r1 = Ring(1.0f, 0.18f);
            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                Vector3 up = Vector3.Up * 0.16f;
                s.Quad(r0[i], r0[j], r1[j] + up, r1[i] + up, wall);
                s.Tri(r1[i] + up, r1[j] + up, new Vector3(0, y + high + 0.2f, (back + front) * 0.5f), wall);
                s.Tri(r0[i], r0[j], new Vector3(0, y + high, (back + front) * 0.5f), wall);
            }

            // Pillars between the windows.
            foreach (float side in new[] { -1.0f, 1.0f })
            {
                for (float f = 0.2f; f < 1.0f; f += 0.27f)
                {
                    float z0 = Mathf.Lerp(back, Mathf.Lerp(back, front, 0.58f), f);
                    Vector3 a = new Vector3(side * (half - glass0 * 0.14f * high + 0.02f), y + high * glass0, z0), b = new Vector3(side * (half - glass1 * 0.14f * high + 0.02f), y + high * glass1, z0 - 0.15f);
                    s.Bar(a, b, 0.11f, wall);
                }
            }
        }

        private static Vector3[] Along(Hull h, float from, float to, int n, float side, float inset)
        {
            var line = new Vector3[n + 1];
            for (int k = 0; k <= n; k++) line[k] = h.Deck(Mathf.Lerp(from, to, k / (float)n), side, inset);
            return line;
        }

        /// <summary>An 18 m motor yacht: two decks and a flybridge.</summary>
        public static Mesh Yacht(bool sleek, int tier = 0)
        {
            var s = new Shape();
            var h = new Hull { Length = 18.6f, Beam = 5.1f, Side = 1.9f, Sheer = 0.42f, Rake = 2.8f };
            AddHull(s, h, tier, 14, Dark, White, sleek ? Own : White, Teak, 0.35f);
            foreach (float side in new[] { -1.0f, 1.0f })
            {
                // Long hull windows, a line in the boat's own colour, bow rails, and fenders over the side.
                for (int k = 0; k < 3; k++)
                {
                    float t0 = 0.30f + k * 0.13f, t1 = t0 + 0.10f;
                    Vector3 o = Vector3.Right * side * 0.03f;
                    s.Quad(h.Skin(t0, 0.62f, side) + o, h.Skin(t1, 0.62f, side) + o, h.Skin(t1, 0.80f, side) + o, h.Skin(t0, 0.80f, side) + o, Glass);
                }

                int stripes = tier == 0 ? 12 : 14 * (tier + 1);
                for (int k = 0; k < stripes; k++)
                {
                    float t0 = k / (float)stripes, t1 = (k + 1) / (float)stripes;
                    Vector3 o = Vector3.Right * side * 0.025f;
                    s.Quad(h.Skin(t0, 0.90f, side) + o, h.Skin(t1, 0.90f, side) + o, h.Skin(t1, 0.95f, side) + o, h.Skin(t0, 0.95f, side) + o, sleek ? White : Own);
                }

                s.Rail(Along(h, 0.46f, 0.98f, 7 + 3 * tier, side, 0.12f), 0.85f, 0.05f, Steel);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = h.Deck(0.10f + k * 0.14f, side) + Vector3.Right * side * 0.20f;
                    s.Ball(p + Vector3.Down * 0.95f, new Vector3(0.42f, 0.95f, 0.42f), 6, 4, Dark);
                    s.Bar(p + Vector3.Down * 0.5f, p + new Vector3(-side * 0.2f, 0.05f, 0), 0.03f, Cream);
                }
            }

            // Bathing platform, stern steps and a sofa across the aft deck.
            s.Box(0, 0.42f, 9.75f, 4.2f, 0.16f, 1.7f, Teak);
            s.Box(-1.5f, 0.9f, 9.0f, 0.9f, 0.8f, 0.7f, White);
            s.Box(1.5f, 0.9f, 9.0f, 0.9f, 0.8f, 0.7f, White);
            s.Box(0, 1.95f, 8.3f, 2.9f, 0.45f, 0.8f, Cream);
            s.Box(0, 2.3f, 8.65f, 2.9f, 0.5f, 0.22f, Cream);
            s.Box(0, 1.95f, 6.9f, 1.4f, 0.10f, 0.9f, Teak);
            s.Bar(new Vector3(0, 1.5f, 6.9f), new Vector3(0, 1.95f, 6.9f), 0.12f, Steel);

            AddCabin(s, 1.55f, 2.05f, 6.0f, -4.6f, 1.95f, 0.95f, 2.6f, 0.0f, 0.34f, 0.86f, White);
            // Side wings carrying the deck above out over the cockpit.
            s.Box(0, 3.72f, 6.2f, 4.1f, 0.16f, 4.2f, White);
            foreach (float side in new[] { -1.0f, 1.0f })
            {
                s.Quad(new Vector3(side * 2.02f, 1.6f, 7.6f), new Vector3(side * 2.02f, 1.6f, 6.0f), new Vector3(side * 1.98f, 3.7f, 5.4f), new Vector3(side * 1.98f, 3.7f, 8.0f), White);
            }

            AddCabin(s, 3.78f, 1.55f, 3.6f, -1.4f, 1.55f, 0.8f, 1.7f, 0.2f, 0.22f, 0.88f, White);
            // Flybridge: windscreen, helm seat, sunbeds and an awning in the boat's colour.
            s.Rail(new[] { new Vector3(-1.95f, 3.8f, 8.1f), new Vector3(1.95f, 3.8f, 8.1f) }, 0.8f, 0.05f, Steel, 4);
            foreach (float side in new[] { -1.0f, 1.0f })
            {
                s.Rail(new[] { new Vector3(side * 1.95f, 3.8f, 8.1f), new Vector3(side * 1.95f, 3.8f, 4.0f) }, 0.8f, 0.05f, Steel, 4);
                s.Box(side * 0.95f, 4.0f, 6.8f, 0.95f, 0.28f, 2.0f, OwnCloth);
                s.Box(side * 0.95f, 4.2f, 7.65f, 0.9f, 0.24f, 0.32f, Cream);
            }

            // Radar arch, domes, whip aerials and a flag.
            foreach (float side in new[] { -1.0f, 1.0f })
            {
                s.Frustum(new Vector3(side * 1.45f, 5.3f, 3.0f), 0.16f, 1.1f, 0.14f, 0.7f, 1.3f, new Vector3(-side * 0.25f, 0, 0.5f), White);
                s.Bar(new Vector3(side * 1.1f, 6.7f, 3.5f), new Vector3(side * 1.3f, 9.4f, 4.1f), 0.035f, White);
                s.Ball(new Vector3(side * 0.7f, 7.0f, 3.5f), new Vector3(0.65f, 0.75f, 0.65f), 8, 4, White);
            }

            s.Box(0, 6.62f, 3.5f, 2.6f, 0.16f, 0.85f, White);
            s.Bar(new Vector3(0, 6.7f, 3.5f), new Vector3(0, 8.0f, 3.7f), 0.10f, White);
            s.Box(0, 7.4f, 3.45f, 1.5f, 0.12f, 0.16f, White);
            s.Box(0, 5.55f, 1.0f, 2.5f, 0.10f, 2.4f, White);
            s.Box(0, 5.60f, 1.0f, 2.2f, 0.10f, 2.1f, Glass);
            s.Bar(new Vector3(0, 2.0f, 8.7f), new Vector3(0, 3.6f, 9.2f), 0.05f, Wood);
            s.Quad(new Vector3(0, 3.6f, 9.2f), new Vector3(0, 2.8f, 8.95f), new Vector3(0.9f, 2.5f, 9.3f), new Vector3(0.95f, 3.3f, 9.6f), OwnCloth);
            // Sunpad and hatch on the foredeck, anchor at the bow.
            s.Box(0, 2.15f, -5.6f, 1.9f, 0.25f, 2.0f, OwnCloth);
            s.Box(0, 2.30f, -4.75f, 1.8f, 0.26f, 0.4f, Cream);
            s.Box(0, 2.30f, -7.4f, 0.7f, 0.10f, 0.6f, Glass);
            return s.Done();
        }

        /// <summary>A varnished open launch, for the small berths and for a few under way.</summary>
        public static Mesh Launch(int tier = 0)
        {
            var s = new Shape();
            var h = new Hull { Length = 8.4f, Beam = 2.5f, Side = 0.95f, Sheer = 0.35f, Rake = 1.5f };
            AddHull(s, h, tier, 11, Dark, White, Wood, Wood, 0.03f);
            // Pale seams along the foredeck, a cockpit cut in cream, and a low raked screen.
            for (int k = -2; k <= 2; k++) s.Quad(new Vector3(k * 0.26f - 0.02f, 1.02f, -0.7f), new Vector3(k * 0.26f + 0.02f, 1.02f, -0.7f), new Vector3(k * 0.16f + 0.02f, 1.20f, -3.1f), new Vector3(k * 0.16f - 0.02f, 1.20f, -3.1f), Cream);
            s.Box(0, 0.98f, 1.3f, 1.8f, 0.10f, 3.6f, Shape.Of(new Color(0.20f, 0.10f, 0.06f), Shape.Matte));
            foreach (float z in new[] { 0.6f, 2.2f })
            {
                s.Box(0, 1.10f, z, 1.7f, 0.22f, 0.65f, Own);
                s.Box(0, 1.32f, z + 0.35f, 1.7f, 0.42f, 0.16f, Own);
            }

            s.Quad(new Vector3(-0.95f, 1.0f, -0.35f), new Vector3(0, 1.05f, -0.8f), new Vector3(0, 1.6f, -0.35f), new Vector3(-0.85f, 1.5f, 0.05f), Glass);
            s.Quad(new Vector3(0.95f, 1.0f, -0.35f), new Vector3(0, 1.05f, -0.8f), new Vector3(0, 1.6f, -0.35f), new Vector3(0.85f, 1.5f, 0.05f), Glass);
            s.Box(0, 1.05f, 3.4f, 1.7f, 0.16f, 1.2f, Cream);
            foreach (float side in new[] { -1.0f, 1.0f })
            {
                for (int k = 0; k < 10; k++) s.Bar(h.Deck(k / 10.0f, side, 0, 0.02f), h.Deck((k + 1) / 10.0f, side, 0, 0.02f), 0.06f, Steel);
            }

            return s.Done();
        }

        /// <summary>An open fishing boat, painted in its own colour.</summary>
        public static Mesh Rowboat(int tier = 0)
        {
            var s = new Shape();
            var h = new Hull { Length = 5.6f, Beam = 2.0f, Side = 0.70f, Sheer = 0.55f, Rake = 0.7f };
            AddHull(s, h, tier, 9, Dark, White, Own, Teak, 0.45f);
            if (tier > 0)
            {
                for (int k = 0; k < 3; k++)
                {
                    float z = -1.0f + k * 1.4f;
                    float w = 2 * h.Half(0.5f - (z - 0.18f) / h.Length) - 0.32f;
                    s.Box(0, 0.59f, z, w, 0.09f, 0.36f, TeakDark);
                    s.Box(0, 0.65f, z, w, 0.04f, 0.32f, Cream);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        s.Box(side * w * 0.4f, 0.42f, z, 0.09f, 0.32f, 0.27f, TeakDark);
                        if (tier == 3) s.Box(side * w * 0.42f, 0.674f, z, 0.052f, 0.014f, 0.29f, Steel);
                    }
                }
                // Close the open transom above the recessed floor and mount the motor.
                s.Box(0, 0.47f, 2.746f, 1.59f, 0.45f, 0.108f, TeakDark);
                s.Box(0, 0.715f, 2.751f, 1.7f, 0.052f, 0.124f, Cream);
                s.Box(0, 0.69f, 2.87f, 0.53f, 0.23f, 0.26f, TeakDark);
                s.Ball(new Vector3(0, 0.94f, 2.975f), new Vector3(0.5f, 0.55f, 0.56f), 6 + 3 * tier, 4 + tier, Dark);
                s.Tube(new Vector3(0, 0.68f, 2.99f), new Vector3(0, -0.4f, 3.1f), 0.115f, 0.057f, 6 + tier, Dark);
                for (int side = -1; side <= 1; side += 2)
                {
                    s.Tube(new Vector3(side * 0.75f, 0.79f, 1.6f), new Vector3(side * 0.36f, 0.91f, -1.48f), 0.039f, 0.041f, 5 + tier, TeakDark, true);
                    s.Ball(new Vector3(side * 0.33f, 0.934f, -1.74f), new Vector3(0.19f, 0.057f, 0.65f), 6 + tier, 4, Wood);
                    if (tier >= 2)
                    {
                        s.Tube(new Vector3(side * 0.75f, 0.79f, 1.6f), new Vector3(side * 0.73f, 0.8f, 1.39f), 0.055f, 0.055f, 8, Cream, true);
                        s.Bar(new Vector3(side * 0.82f, 0.67f, 1.05f), new Vector3(side * 0.66f, 0.83f, 1.05f), 0.074f, Steel);
                    }
                }
            }
            else
            {
                for (int k = 0; k < 3; k++) s.Box(0, 0.62f, -1.0f + k * 1.4f, 1.6f, 0.07f, 0.35f, TeakDark);
                s.Box(0, 0.85f, 2.95f, 0.36f, 0.55f, 0.36f, Dark);
                s.Bar(new Vector3(0, 0.7f, 3.0f), new Vector3(0, -0.4f, 3.1f), 0.12f, Dark);
                foreach (float side in new[] { -1.0f, 1.0f }) s.Bar(new Vector3(side * 0.75f, 0.85f, 1.6f), new Vector3(side * 0.45f, 0.95f, -1.9f), 0.05f, Teak);
            }
            return s.Done();
        }

        /// <summary>An 11 m sailing boat, either under sail or moored with its sails rolled.</summary>
        public static Mesh Sailboat(bool sailing, int tier = 0)
        {
            var s = new Shape();
            var h = new Hull { Length = 11.4f, Beam = 3.3f, Side = 1.1f, Sheer = 0.30f, Rake = 1.5f };
            AddHull(s, h, tier, 12, Own, Own, White, Teak, 0.10f);
            foreach (float side in new[] { -1.0f, 1.0f })
            {
                s.Rail(Along(h, 0.02f, 0.97f, 8, side, 0.10f), 0.62f, 0.03f, Steel);
                int stripes = tier == 0 ? 10 : 12 * (tier + 1);
                for (int k = 0; k < stripes; k++)
                {
                    float t0 = k / (float)stripes, t1 = (k + 1) / (float)stripes;
                    Vector3 o = Vector3.Right * side * 0.02f;
                    s.Quad(h.Skin(t0, 0.86f, side) + o, h.Skin(t1, 0.86f, side) + o, h.Skin(t1, 0.93f, side) + o, h.Skin(t0, 0.93f, side) + o, Own);
                }
            }

            AddCabin(s, 1.05f, 0.62f, 1.3f, -2.7f, 1.05f, 0.55f, 0.9f, 0.2f, 0.30f, 0.78f, White, false);
            s.Box(0, 0.98f, 3.0f, 1.5f, 0.06f, 2.6f, TeakDark);
            foreach (float side in new[] { -1.0f, 1.0f }) s.Box(side * 0.95f, 1.2f, 3.0f, 0.5f, 0.34f, 2.8f, White);
            s.Tube(new Vector3(0, 1.75f, 4.15f), new Vector3(0, 1.75f, 4.22f), 0.55f, 0.55f, 10, Steel);
            s.Bar(new Vector3(0, 1.0f, 4.2f), new Vector3(0, 1.75f, 4.2f), 0.10f, White);

            // Mast, spreaders, boom and rigging.
            const float foot = 1.6f, tall = 14.6f, mast = -0.7f;
            s.Tube(new Vector3(0, foot, mast), new Vector3(0, tall, mast + 0.15f), 0.11f, 0.06f, 6, Steel);
            foreach (float up in new[] { 6.0f, 10.2f })
            {
                float wide = up < 8.0f ? 1.15f : 0.8f;
                s.Bar(new Vector3(-wide, up, mast + 0.1f), new Vector3(wide, up, mast + 0.1f), 0.06f, Steel);
            }

            foreach (float side in new[] { -1.0f, 1.0f })
            {
                Vector3 chain = h.Deck(0.58f, side);
                s.Bar(chain, new Vector3(side * 1.15f, 6.0f, mast + 0.1f), 0.025f, Steel);
                s.Bar(new Vector3(side * 1.15f, 6.0f, mast + 0.1f), new Vector3(side * 0.8f, 10.2f, mast + 0.1f), 0.025f, Steel);
                s.Bar(new Vector3(side * 0.8f, 10.2f, mast + 0.1f), new Vector3(0, tall - 0.4f, mast + 0.1f), 0.025f, Steel);
            }

            Vector3 bow = h.Deck(0.985f, 0), head = new Vector3(0, tall - 0.8f, mast), stern = h.Deck(0.0f, 0);
            s.Bar(bow, head, 0.03f, Steel);
            s.Bar(stern, new Vector3(0, tall, mast), 0.025f, Steel);
            s.Quad(new Vector3(0, tall + 0.05f, mast), new Vector3(0, tall + 0.5f, mast), new Vector3(0.1f, tall + 0.35f, mast + 0.9f), new Vector3(0.1f, tall + 0.12f, mast + 0.9f), OwnCloth);

            float swing = sailing ? 0.95f : 0.0f;
            Vector3 gooseneck = new Vector3(0, 2.7f, mast), end = new Vector3(swing, 2.85f, 4.4f);
            s.Tube(gooseneck, end, 0.09f, 0.07f, 6, Steel);
            Color cloth = Shape.Of(new Color(0.98f, 0.97f, 0.93f), Shape.Cloth), seam = Shape.Of(new Color(0.92f, 0.91f, 0.87f), Shape.Cloth);
            if (!sailing)
            {
                // The mainsail folded along the boom under its cover, the jib rolled round its stay.
                s.Tube(gooseneck + Vector3.Up * 0.30f, end + new Vector3(0, 0.18f, -0.3f), 0.27f, 0.14f, 6, OwnCloth, true);
                s.Tube(bow.Lerp(head, 0.05f), bow.Lerp(head, 0.90f), 0.13f, 0.06f, 6, OwnCloth, true);
                return s.Done();
            }

            // Sails with belly in them: rows of panels, a seam between each two.
            int rows = 7, across = 5 + 4 * tier;
            Vector3 Main(int r, int k)
            {
                float v = r / (float)rows, u = k / (float)across, chord = Mathf.Lerp(1.0f, 0.10f, Mathf.Pow(v, 1.15f));
                Vector3 luff = new Vector3(0, Mathf.Lerp(3.0f, tall - 0.3f, v), mast + 0.12f);
                float belly = Mathf.Sin(u * Mathf.Pi * 0.92f) * 0.62f * chord;
                return luff + (end - gooseneck) * chord * u + new Vector3(belly, -0.12f * u, 0);
            }

            Vector3 Jib(int r, int k)
            {
                float v = r / (float)rows, u = k / (float)across;
                Vector3 luff = bow.Lerp(head, 0.04f + v * 0.90f), clew = new Vector3(1.15f, 2.1f, 0.6f);
                Vector3 leech = clew.Lerp(head, 0.02f + v * 0.92f);
                return luff.Lerp(leech, u) + Vector3.Right * Mathf.Sin(u * Mathf.Pi) * 0.55f * (1.0f - v);
            }

            for (int r = 0; r < rows; r++)
            {
                for (int k = 0; k < across; k++)
                {
                    s.Quad(Main(r, k), Main(r, k + 1), Main(r + 1, k + 1), Main(r + 1, k), r % 2 == 0 ? cloth : seam);
                    s.Quad(Jib(r, k), Jib(r, k + 1), Jib(r + 1, k + 1), Jib(r + 1, k), r == rows - 1 || r == 0 ? OwnCloth : (r % 2 == 0 ? cloth : seam));
                }
            }

            return s.Done();
        }

        /// <summary>A 58 m superyacht at anchor: four decks, a helipad on the bow and a pool at the stern.</summary>
        public static Mesh Superyacht(int tier = 0)
        {
            var s = new Shape();
            var h = new Hull { Length = 58.0f, Beam = 10.5f, Side = 4.4f, Sheer = 0.45f, Rake = 8.5f };
            AddHull(s, h, tier, 20, Shape.Of(new Color(0.45f, 0.10f, 0.10f), Shape.Matte), White, Own, Teak, 0.9f);
            foreach (float side in new[] { -1.0f, 1.0f })
            {
                for (int k = 0; k < 13; k++)
                {
                    float t0 = 0.16f + k * 0.050f, t1 = t0 + 0.034f;
                    Vector3 o = Vector3.Right * side * 0.06f;
                    s.Quad(h.Skin(t0, 0.58f, side) + o, h.Skin(t1, 0.58f, side) + o, h.Skin(t1, 0.72f, side) + o, h.Skin(t0, 0.72f, side) + o, Glass);
                }

                s.Rail(Along(h, 0.0f, 0.97f, 22, side, 0.25f), 0.9f, 0.09f, Steel);
            }

            s.Box(0, 0.9f, 30.0f, 8.6f, 0.4f, 4.2f, Teak);
            AddCabin(s, 3.6f, 3.0f, 18.0f, -11.0f, 4.7f, 2.4f, 3.4f, 0.0f, 0.30f, 0.84f, White);
            s.Box(0, 6.85f, 17.0f, 9.6f, 0.30f, 13.0f, White);
            AddCabin(s, 7.0f, 2.8f, 13.5f, -6.5f, 4.0f, 2.2f, 3.2f, 0.4f, 0.28f, 0.84f, White);
            s.Box(0, 9.95f, 13.0f, 8.0f, 0.26f, 9.0f, White);
            AddCabin(s, 10.1f, 2.6f, 9.0f, -2.0f, 3.2f, 1.8f, 2.8f, 0.5f, 0.24f, 0.86f, White);
            foreach (var deck in new[] { (7.0f, 23.4f, 11.0f, 4.75f), (10.1f, 17.4f, 8.0f, 3.95f) })
            {
                s.Rail(new[] { new Vector3(-deck.Item4, deck.Item1, deck.Item3), new Vector3(-deck.Item4, deck.Item1, deck.Item2), new Vector3(deck.Item4, deck.Item1, deck.Item2), new Vector3(deck.Item4, deck.Item1, deck.Item3) }, 0.95f, 0.08f, Steel, 5);
                foreach (float side in new[] { -1.0f, 1.0f })
                {
                    s.Bar(new Vector3(side * (deck.Item4 - 0.3f), deck.Item1 - 3.2f, deck.Item2 - 1.0f), new Vector3(side * (deck.Item4 - 0.3f), deck.Item1 - 0.2f, deck.Item2 - 1.0f), 0.25f, White);
                    for (int k = 0; k < 3; k++) s.Box(side * 2.2f, deck.Item1 + 0.25f, deck.Item2 - 1.8f - k * 2.2f, 1.6f, 0.3f, 0.9f, k == 0 ? OwnCloth : Cream);
                }
            }

            // Pool at the stern, mast and domes on top, helipad on the bow.
            s.Box(0, 3.75f, 23.5f, 4.6f, 0.36f, 5.4f, White);
            s.Box(0, 3.86f, 23.5f, 3.8f, 0.2f, 4.6f, Shape.Of(new Color(0.20f, 0.75f, 0.85f), Shape.Gloss));
            s.Frustum(new Vector3(0, 12.8f, 4.5f), 3.0f, 3.2f, 1.2f, 1.2f, 4.6f, new Vector3(0, 0, 1.2f), White);
            s.Box(0, 15.6f, 5.4f, 6.2f, 0.3f, 0.9f, White);
            foreach (float side in new[] { -1.0f, 1.0f })
            {
                s.Ball(new Vector3(side * 2.4f, 16.6f, 5.4f), new Vector3(1.7f, 1.9f, 1.7f), 9, 5, White);
                s.Bar(new Vector3(side * 0.8f, 17.2f, 5.6f), new Vector3(side * 1.1f, 21.5f, 6.4f), 0.07f, White);
            }

            s.Box(0, 18.0f, 5.2f, 3.0f, 0.2f, 0.26f, White);
            var pad = new Vector3(0, 6.15f, -17.0f);
            s.Tube(pad, pad + Vector3.Up * 0.25f, 4.1f, 4.1f, 18, Shape.Of(new Color(0.34f, 0.40f, 0.44f), Shape.Matte), true);
            s.Box(-1.0f, 6.45f, -17.0f, 0.4f, 0.06f, 3.0f, White);
            s.Box(1.0f, 6.45f, -17.0f, 0.4f, 0.06f, 3.0f, White);
            s.Box(0, 6.45f, -17.0f, 1.8f, 0.06f, 0.4f, White);
            for (int k = 0; k < 10; k++) s.Box(0, 3.35f, 18.6f - k * 0.01f, 8.8f - k * 0.8f, 0.05f, 0.1f, Lamp);
            return s.Done();
        }

        /// <summary>Planks, posts, power stands and mooring rings for a 50 m jetty of width 3 whose deck is at y = 0.</summary>
        public static Mesh JettyDetail()
        {
            var s = new Shape();
            for (int k = 0; k < 50; k++) s.Box(0, 0.04f, -24.5f + k, 3.3f, 0.10f, 0.86f, k % 3 == 0 ? TeakDark : Teak);
            for (int k = 0; k <= 10; k++)
            {
                float z = -24.0f + k * 4.8f;
                foreach (float side in new[] { -1.0f, 1.0f })
                {
                    s.Tube(new Vector3(side * 1.75f, -3.0f, z), new Vector3(side * 1.75f, 1.0f, z), 0.17f, 0.15f, 7, TeakDark, true);
                    s.Tube(new Vector3(side * 1.75f, 0.82f, z), new Vector3(side * 1.75f, 1.02f, z), 0.19f, 0.19f, 7, White, true);
                }

                if (k % 2 == 1)
                {
                    float side = k % 4 == 1 ? 1.2f : -1.2f;
                    s.Box(side, 0.6f, z + 1.5f, 0.28f, 1.1f, 0.28f, White);
                    s.Box(side, 1.2f, z + 1.5f, 0.30f, 0.14f, 0.30f, Lamp);
                }
            }

            foreach (float side in new[] { -1.0f, 1.0f }) s.Box(side * 1.62f, 0.12f, 0, 0.18f, 0.18f, 50.0f, Teak);
            return s.Done();
        }

        /// <summary>A channel buoy.</summary>
        public static Mesh Buoy()
        {
            var s = new Shape();
            s.Tube(new Vector3(0, -0.3f, 0), new Vector3(0, 0.5f, 0), 1.0f, 0.9f, 10, Own, true);
            s.Tube(new Vector3(0, 0.5f, 0), new Vector3(0, 2.6f, 0), 0.45f, 0.18f, 6, Own);
            s.Ball(new Vector3(0, 2.8f, 0), Vector3.One * 0.45f, 6, 4, Lamp);
            return s.Done();
        }
    }
}
