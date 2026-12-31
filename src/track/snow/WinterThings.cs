using Godot;
using static HoverRacer.AlpineParts;

namespace HoverRacer
{
    /// <summary>The small things that stand about on the mountain, each with a full version for close by and a simple one for further off.</summary>
    internal static class WinterThings
    {
        private static readonly Color Steel = SmoothShape.Of(0.58f, 0.62f, 0.68f, SmoothShape.Metal), Red = SmoothShape.Of(0.80f, 0.14f, 0.12f, SmoothShape.Metal), Blue = SmoothShape.Of(0.12f, 0.42f, 0.82f, SmoothShape.Metal), Yellow = SmoothShape.Of(1.0f, 0.74f, 0.12f, SmoothShape.Metal);
        private static readonly Color Orange = SmoothShape.Of(1.0f, 0.36f, 0.05f, SmoothShape.Paint), Rubber = SmoothShape.Of(0.13f, 0.13f, 0.15f, SmoothShape.Cloth), Dark = SmoothShape.Of(0.05f, 0.09f, 0.13f, SmoothShape.Metal);

        /// <summary>
        /// A street lantern: a cast iron post with a collar and a ladder bar, and a six-sided glass lantern with its
        /// flame inside, under a hat. Its light is at 4.3 m, as RoadLights wants it. `snow` puts snow on it and round its foot.
        /// </summary>
        internal static Mesh Lantern(bool fine, bool snow)
        {
            var s = new SmoothShape();
            int around = fine ? 10 : 5;
            var post = new[] { (0.21f, -0.6f), (0.21f, 0.18f), (0.17f, 0.24f), (0.15f, 0.30f), (0.13f, 0.72f), (0.16f, 0.76f), (0.16f, 0.82f), (0.085f, 0.92f), (0.062f, 3.30f), (0.10f, 3.36f), (0.10f, 3.42f), (0.055f, 3.48f), (0.055f, 3.78f), (0.13f, 3.88f), (0.16f, 3.96f) };
            s.Turned(fine ? post : new[] { post[0], post[4], post[7], post[8], post[14] }, around, Iron);
            const float foot = 3.98f, top = 4.58f;
            const int sides = 6;
            // Glass, narrower below, and the flame within.
            Color glass = SmoothShape.Of(1.0f, 0.58f, 0.22f, SmoothShape.Lamp), flame = SmoothShape.Of(1.0f, 0.86f, 0.58f, SmoothShape.Lamp);
            s.Turned(new[] { (0.150f, foot), (0.225f, top) }, sides, glass);
            if (fine)
            {
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Mathf.Tau / sides, b = (k + 0.5f) * Mathf.Tau / sides;
                    Vector3 P(float t, float r, float y) => new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r);
                    s.Tube(P(a, 0.156f, foot), P(a, 0.232f, top), 0.014f, 0.014f, 4, Iron);
                    // A brighter patch in the middle of each pane, where the flame shows through.
                    Vector3 m = P(b, 0.172f, foot + 0.30f), out_ = P(b, 1.0f, 0.0f), side = new Vector3(-out_.Z, 0, out_.X);
                    s.Quad(m - side * 0.045f + Vector3.Down * 0.13f - out_ * 0.012f, m + side * 0.045f + Vector3.Down * 0.13f - out_ * 0.012f, m + side * 0.030f + Vector3.Up * 0.15f + out_ * 0.022f, m - side * 0.030f + Vector3.Up * 0.15f + out_ * 0.022f, out_, flame);
                }

                s.Turned(new[] { (0.165f, foot - 0.04f), (0.180f, foot - 0.01f), (0.165f, foot + 0.02f) }, sides, Iron);
                foreach (int k in new[] { -1, 1 }) s.Tube(new Vector3(k * 0.06f, 3.39f, 0), new Vector3(k * 0.42f, 3.39f, 0), 0.020f, 0.016f, 5, Iron, true); // for the lamplighter's ladder
            }

            s.Turned(new[] { (0.225f, top), (0.300f, top + 0.01f), (0.290f, top + 0.05f), (0.110f, top + 0.24f), (0.085f, top + 0.30f), (0.030f, top + 0.33f), (0.045f, top + 0.40f), (0.0f, top + 0.46f) }, fine ? sides * 2 : sides, Iron);
            if (!snow) return s.Done();
            s.Turned(new[] { (0.300f, top + 0.045f), (0.315f, top + 0.09f), (0.270f, top + 0.16f), (0.150f, top + 0.29f), (0.050f, top + 0.36f), (0.0f, top + 0.38f) }, around, Snow);
            s.Turned(new[] { (0.75f, -0.10f), (0.52f, 0.06f), (0.30f, 0.16f), (0.16f, 0.20f) }, around, Snow);
            if (fine) foreach (int k in new[] { -1, 1 }) s.Ball(new Vector3(k * 0.26f, 3.405f, 0), new Vector3(0.30f, 0.07f, 0.055f), 6, 2, Snow, 0.0f, 1.0f);
            return s.Done();
        }

        /// <summary>A flat square for CraftedLook.Halo to turn toward whoever looks.</summary>
        internal static Mesh Glow(float size) => new QuadMesh { Size = new Vector2(size, size) };

        /// <summary>A snow pole at the road's edge: orange, with a white band that catches the light and a tuft of snow on top.</summary>
        internal static Mesh Pole(bool fine)
        {
            var s = new SmoothShape();
            int around = fine ? 8 : 4;
            s.Tube(new Vector3(0, -0.5f, 0), new Vector3(0, 2.34f, 0), 0.060f, 0.048f, around, Orange, true);
            s.Tube(new Vector3(0, 1.62f, 0), new Vector3(0, 1.92f, 0), 0.062f, 0.060f, around, SmoothShape.Of(0.95f, 0.95f, 0.95f, SmoothShape.Metal));
            if (!fine) return s.Done();
            s.Tube(new Vector3(0, 2.02f, 0), new Vector3(0, 2.10f, 0), 0.060f, 0.058f, around, SmoothShape.Of(0.95f, 0.95f, 0.95f, SmoothShape.Metal));
            s.Ball(new Vector3(0, 2.32f, 0), new Vector3(0.15f, 0.20f, 0.15f), 7, 3, Snow, -0.3f, 1.0f);
            s.Turned(new[] { (0.44f, -0.08f), (0.26f, 0.08f), (0.06f, 0.17f) }, 9, Snow);
            return s.Done();
        }

        /// <summary>A tall banner on a pole with an arm, moving in the wind. Its cloth takes each copy's colour, with a pale stripe and points at the foot.</summary>
        internal static Mesh Banner(bool fine)
        {
            var s = new SmoothShape();
            s.Tube(new Vector3(0, -0.6f, 0), new Vector3(0, 7.05f, 0), 0.075f, 0.050f, fine ? 9 : 4, Steel);
            s.Tube(new Vector3(-0.08f, 6.86f, 0), new Vector3(1.62f, 6.86f, 0), 0.030f, 0.022f, fine ? 6 : 3, Steel, true);
            if (fine)
            {
                s.Ball(new Vector3(0, 7.12f, 0), Vector3.One * 0.20f, 9, 6, SmoothShape.Of(0.95f, 0.72f, 0.22f, SmoothShape.Metal));
                s.Turned(new[] { (0.16f, -0.3f), (0.16f, 0.30f), (0.10f, 0.36f) }, 9, Steel);
                s.Turned(new[] { (0.62f, -0.10f), (0.38f, 0.10f), (0.12f, 0.22f) }, 10, Snow);
            }

            int wide = fine ? 8 : 2, tall = fine ? 12 : 3;
            const float x0 = 0.09f, w = 1.45f, top = 6.82f, high = 4.3f;
            // Seen from both sides, so it's made twice, back to back.
            foreach (float way in new[] { 1.0f, -1.0f })
            {
                for (int i = 0; i < wide; i++)
                {
                    for (int k = 0; k < tall; k++)
                    {
                        Vector3 P(int a, int b)
                        {
                            float u = a / (float)wide, v = b / (float)tall;
                            float point = b == tall ? 0.28f * (1.0f - Mathf.Abs(u * 2.0f - 1.0f)) : 0.0f;
                            return new Vector3(x0 + u * w, top - v * high - point, 0);
                        }

                        float middle = (k + 0.5f) / tall;
                        Color c = middle is (> 0.70f and < 0.80f) or > 0.93f ? SmoothShape.Of(1, 1, 1, SmoothShape.Banner) : SmoothShape.Of(0.82f, 0.82f, 0.82f, SmoothShape.Banner);
                        void Corner(Vector3 a, Vector3 b, Vector3 d)
                        {
                            // Each corner swings by how far out it is; the shader takes that from Extra, so one triangle at a time.
                            s.Flutter(a, b, d, Vector3.Back * way, c, x0);
                        }

                        Corner(P(i, k), P(i + 1, k), P(i + 1, k + 1));
                        Corner(P(i, k), P(i + 1, k + 1), P(i, k + 1));
                    }
                }
            }

            return s.Done();
        }

        /// <summary>A pole at the edge of a run with a small flag. It takes the run's colour.</summary>
        internal static Mesh Gate(bool fine)
        {
            var s = new SmoothShape();
            s.Tube(new Vector3(0, -0.6f, 0), new Vector3(0, 2.6f, 0), 0.045f, 0.030f, fine ? 7 : 3, Accent, true);
            foreach (float way in new[] { 1.0f, -1.0f })
            {
                int parts = fine ? 5 : 1;
                for (int k = 0; k < parts; k++)
                {
                    float a = 0.04f + k * 0.8f / parts, b = 0.04f + (k + 1) * 0.8f / parts;
                    Color c = SmoothShape.Of(1, 1, 1, SmoothShape.Banner);
                    s.Flutter(new Vector3(a, 2.5f, 0), new Vector3(b, 2.5f, 0), new Vector3(b, 1.8f, 0), Vector3.Back * way, c, 0.04f);
                    s.Flutter(new Vector3(a, 2.5f, 0), new Vector3(b, 1.8f, 0), new Vector3(a, 1.8f, 0), Vector3.Back * way, c, 0.04f);
                }
            }

            return s.Done();
        }

        /// <summary>A round table with benches under a parasol, snow lying on it.</summary>
        internal static Mesh Parasol(bool fine)
        {
            var s = new SmoothShape();
            int around = fine ? 16 : 8;
            s.Tube(new Vector3(0, -0.3f, 0), new Vector3(0, 3.02f, 0), 0.045f, 0.035f, fine ? 8 : 4, Timber(Honey));
            // The canopy: eight ribs with the cloth sagging between them, and a hem hanging down.
            Vector3 P(int i, float f) { float a = i * Mathf.Tau / around, rib = i % 2 == 0 || !fine ? 1.0f : 0.955f; return new Vector3(Mathf.Cos(a) * 1.75f * f * rib, 2.98f - 0.72f * f * f - (i % 2 == 0 || !fine ? 0.0f : 0.05f * f), Mathf.Sin(a) * 1.75f * f * rib); }
            for (int i = 0; i < around; i++)
            {
                float a = (i + 0.5f) * Mathf.Tau / around;
                var out_ = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Color c = i / 2 % 2 == 0 ? Accent : SmoothShape.Of(0.92f, 0.90f, 0.86f, SmoothShape.Paint);
                for (int k = 0; k < (fine ? 3 : 1); k++)
                {
                    float f0 = fine ? k / 3.0f : 0.0f, f1 = fine ? (k + 1) / 3.0f : 1.0f;
                    s.Quad(P(i, f0), P(i + 1, f0), P(i + 1, f1), P(i, f1), out_ * 0.4f + Vector3.Up, c);
                    s.Quad(P(i, f0), P(i + 1, f0), P(i + 1, f1), P(i, f1), out_ * -0.4f + Vector3.Down, c);
                }

                Vector3 drop = Vector3.Down * 0.20f;
                s.Quad(P(i, 1), P(i + 1, 1), P(i + 1, 1) + drop, P(i, 1) + drop, out_, c);
                s.Quad(P(i, 1), P(i + 1, 1), P(i + 1, 1) + drop, P(i, 1) + drop, -out_, c);
            }

            s.Turned(new[] { (1.42f, 2.56f), (1.36f, 2.70f), (0.80f, 2.98f), (0.25f, 3.13f), (0.0f, 3.16f) }, around, Snow);
            s.Turned(new[] { (0.30f, 0.0f), (0.09f, 0.10f), (0.07f, 0.74f), (0.72f, 0.78f), (0.74f, 0.82f), (0.72f, 0.86f), (0.0f, 0.86f) }, fine ? 16 : 7, Timber(Honey, 0.9f));
            if (!fine) return s.Done();
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.Tau / 3.0f + 0.5f;
                Within(s, new Transform3D(new Basis(Vector3.Up, a), Vector3.Zero), () =>
                {
                    s.Box(new Vector3(0, 0.46f, 1.12f), new Vector3(1.25f, 0.07f, 0.34f), Timber(Honey, 0.8f), 0.015f);
                    foreach (int e in new[] { -1, 1 }) s.Box(new Vector3(e * 0.48f, 0.18f, 1.12f), new Vector3(0.08f, 0.52f, 0.28f), Timber(Honey, 0.7f));
                    // Mugs and a lantern on the table.
                    s.Turned(new[] { (0.036f, 0.86f), (0.046f, 0.98f), (0.038f, 0.98f), (0.0f, 0.96f) }, 8, SmoothShape.Of(0.85f, 0.20f, 0.16f, SmoothShape.Paint), new Vector3(0.16f, 0, 0.48f));
                });
            }

            s.Turned(new[] { (0.06f, 0.86f), (0.06f, 1.04f), (0.0f, 1.10f) }, 7, Bulb, new Vector3(0.22f, 0, -0.10f));
            return s.Done();
        }

        /// <summary>A rack with skis and boards standing in it.</summary>
        internal static Mesh SkiRack(bool fine)
        {
            var s = new SmoothShape();
            foreach (int k in new[] { -1, 1 })
            {
                s.Bar(new Vector3(k * 2.2f, -0.4f, 0.32f), new Vector3(k * 2.2f, 1.28f, -0.02f), 0.13f, 0.13f, Timber(Brown));
                s.Bar(new Vector3(k * 2.2f, -0.4f, -0.42f), new Vector3(k * 2.2f, 1.28f, 0.02f), 0.13f, 0.13f, Timber(Brown));
            }

            s.Tube(new Vector3(-2.4f, 1.22f, 0), new Vector3(2.4f, 1.22f, 0), 0.075f, 0.075f, fine ? 8 : 4, Timber(Honey), true, Cut);
            s.Box(new Vector3(0, 0.12f, 0.36f), new Vector3(4.6f, 0.10f, 0.14f), Timber(Brown));
            Color[] colors = { SmoothShape.Of(0.85f, 0.16f, 0.14f, SmoothShape.Paint), SmoothShape.Of(0.10f, 0.42f, 0.82f, SmoothShape.Paint), SmoothShape.Of(1.0f, 0.78f, 0.12f, SmoothShape.Paint), SmoothShape.Of(0.15f, 0.72f, 0.42f, SmoothShape.Paint), SmoothShape.Of(0.92f, 0.92f, 0.94f, SmoothShape.Paint), SmoothShape.Of(0.12f, 0.12f, 0.15f, SmoothShape.Paint) };
            for (int k = 0; k < 13; k++)
            {
                float x = -1.95f + k * 0.32f, tall = 1.65f + 0.12f * (k * 7 % 4);
                bool board = k % 5 == 3;
                Color c = colors[k * 5 % colors.Length];
                foreach (float off in board ? new[] { 0.0f } : new[] { -0.055f, 0.055f })
                {
                    Vector3 a = new Vector3(x + off, 0.0f, 0.42f), b = new Vector3(x + off, tall - 0.18f, 0.02f), c2 = new Vector3(x + off, tall, 0.04f);
                    s.Bar(a, b, board ? 0.26f : 0.088f, 0.025f, c);
                    if (fine) s.Bar(b, c2, board ? 0.20f : 0.070f, 0.022f, c);
                    if (fine) s.Box(a.Lerp(b, 0.46f) + new Vector3(0, 0, 0.05f), new Vector3(board ? 0.18f : 0.075f, 0.24f, 0.07f), colors[5]);
                }

                if (fine && !board) s.Tube(new Vector3(x + 0.13f, 0.0f, 0.40f), new Vector3(x + 0.12f, 1.30f, 0.09f), 0.010f, 0.012f, 4, Iron);
            }

            return s.Done();
        }

        /// <summary>The machine that grooms the runs: a glass cab on two tracks, a blade in front and a tiller behind.</summary>
        internal static Mesh SnowCat(bool fine)
        {
            var s = new SmoothShape();
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 1.62f;
                // The track goes round five wheels.
                var loop = new[] { new Vector2(-2.35f, 0.12f), new Vector2(-2.72f, 0.42f), new Vector2(-2.60f, 0.80f), new Vector2(-2.25f, 1.0f), new Vector2(2.05f, 1.0f), new Vector2(2.55f, 0.78f), new Vector2(2.60f, 0.45f), new Vector2(2.15f, 0.10f) };
                for (int k = 0; k < loop.Length; k++)
                {
                    Vector2 a = loop[k], b = loop[(k + 1) % loop.Length], n = new Vector2(a.Y - b.Y, b.X - a.X);
                    if (n.Dot((a + b) * 0.5f - new Vector2(0, 0.55f)) < 0.0f) n = -n;
                    s.Quad(new Vector3(x - 0.62f, a.Y, a.X), new Vector3(x + 0.62f, a.Y, a.X), new Vector3(x + 0.62f, b.Y, b.X), new Vector3(x - 0.62f, b.Y, b.X), new Vector3(0, n.Y, n.X), Rubber);
                    int bars = fine ? Mathf.Max(1, Mathf.RoundToInt(a.DistanceTo(b) / 0.30f)) : 0;
                    for (int m = 0; m < bars; m++)
                    {
                        Vector2 p = a.Lerp(b, (m + 0.5f) / bars) + n.Normalized() * 0.05f;
                        s.Bar(new Vector3(x - 0.60f, p.Y, p.X), new Vector3(x + 0.60f, p.Y, p.X), 0.09f, 0.09f, Steel);
                    }
                }

                for (int k = 0; k < 5; k++) s.Tube(new Vector3(x + side * 0.45f, 0.52f, -2.0f + k * 1.0f), new Vector3(x + side * 0.58f, 0.52f, -2.0f + k * 1.0f), 0.36f, 0.34f, fine ? 14 : 6, Steel, true, Red);
                if (fine) s.Box(new Vector3(x, 1.12f, 0.0f), new Vector3(1.34f, 0.10f, 4.4f), Red, 0.03f);
            }

            s.Box(new Vector3(0, 1.45f, -0.1f), new Vector3(2.5f, 0.9f, 4.7f), Red, fine ? 0.10f : 0.0f);
            s.Box(new Vector3(0, 2.15f, -1.45f), new Vector3(2.3f, 0.7f, 1.9f), Red, fine ? 0.10f : 0.0f); // engine
            // The cab: glass with a red roof and pillars.
            Vector3 C(float sx, float y, float z) => new Vector3(sx, y, z);
            foreach (int side in new[] { -1, 1 })
            {
                s.Quad(C(side * 1.12f, 1.95f, 1.75f), C(side * 0.98f, 3.30f, 1.15f), C(side * 0.98f, 3.30f, -0.35f), C(side * 1.12f, 1.95f, -0.45f), Vector3.Right * side, Dark);
                s.Bar(C(side * 1.12f, 1.9f, 1.76f), C(side * 0.98f, 3.34f, 1.14f), 0.10f, 0.10f, Red);
                s.Bar(C(side * 1.12f, 1.9f, -0.45f), C(side * 0.98f, 3.34f, -0.35f), 0.10f, 0.10f, Red);
                if (!fine) continue;
                s.Tube(C(side * 1.05f, 1.72f, 2.24f), C(side * 1.05f, 1.72f, 2.34f), 0.15f, 0.16f, 10, SmoothShape.Of(1.0f, 0.95f, 0.82f, SmoothShape.Lamp), true);
                s.Ball(C(side * 0.7f, 3.62f, 1.0f), new Vector3(0.30f, 0.24f, 0.24f), 8, 5, SmoothShape.Of(1.0f, 0.95f, 0.82f, SmoothShape.Lamp));
                s.Bar(C(side * 1.1f, 2.7f, 1.5f), C(side * 1.55f, 2.8f, 1.6f), 0.04f, 0.04f, Iron);
                s.Box(C(side * 1.58f, 2.72f, 1.6f), new Vector3(0.10f, 0.42f, 0.24f), Iron);
            }

            s.Quad(C(-1.12f, 1.95f, 1.75f), C(1.12f, 1.95f, 1.75f), C(0.98f, 3.30f, 1.15f), C(-0.98f, 3.30f, 1.15f), Vector3.Back, Dark);
            s.Quad(C(-1.12f, 1.95f, -0.45f), C(1.12f, 1.95f, -0.45f), C(0.98f, 3.30f, -0.35f), C(-0.98f, 3.30f, -0.35f), Vector3.Forward, Dark);
            s.Box(new Vector3(0, 3.40f, 0.40f), new Vector3(2.15f, 0.16f, 1.75f), Red, fine ? 0.05f : 0.0f);
            if (fine)
            {
                s.Turned(new[] { (0.10f, 3.48f), (0.10f, 3.66f), (0.0f, 3.70f) }, 8, SmoothShape.Of(1.0f, 0.50f, 0.05f, SmoothShape.Lamp));
                foreach (int side in new[] { -1, 1 }) s.Bar(new Vector3(side * 0.8f, 1.2f, 2.2f), new Vector3(side * 0.9f, 0.7f, 3.55f), 0.16f, 0.16f, Iron);
                s.Tube(new Vector3(0.75f, 2.4f, -1.9f), new Vector3(0.75f, 3.3f, -1.9f), 0.09f, 0.08f, 8, Steel);
            }

            // The blade, curved, with side wings.
            int parts = fine ? 6 : 2;
            Vector3 Blade(int k, float x) { float f = k / (float)parts, a = Mathf.Lerp(-0.5f, 0.75f, f); return new Vector3(x, 0.1f + 1.45f * f, 3.95f - 0.42f * Mathf.Cos(a)); }
            for (int k = 0; k < parts; k++)
            {
                foreach (float way in new[] { 1.0f, -1.0f })
                {
                    s.Quad(Blade(k, -2.1f), Blade(k, 2.1f), Blade(k + 1, 2.1f), Blade(k + 1, -2.1f), Vector3.Back * way, Yellow);
                    foreach (int side in new[] { -1, 1 }) s.Quad(Blade(k, side * 2.1f), Blade(k, side * 2.75f) + Vector3.Back * 0.45f, Blade(k + 1, side * 2.75f) + Vector3.Back * 0.45f, Blade(k + 1, side * 2.1f), Vector3.Back * way, Yellow);
                }
            }

            s.Tube(new Vector3(-2.4f, 0.45f, -3.5f), new Vector3(2.4f, 0.45f, -3.5f), 0.38f, 0.38f, fine ? 12 : 5, Steel, true);
            s.Box(new Vector3(0, 0.85f, -3.5f), new Vector3(5.0f, 0.16f, 1.0f), Red, fine ? 0.04f : 0.0f);
            foreach (int side in new[] { -1, 1 }) s.Bar(new Vector3(side * 0.7f, 1.2f, -2.3f), new Vector3(side * 0.7f, 0.9f, -3.2f), 0.16f, 0.16f, Iron);
            return s.Done();
        }

        /// <summary>A wooden bench under snow.</summary>
        internal static Mesh Bench(bool fine)
        {
            var s = new SmoothShape();
            foreach (int k in new[] { -1, 1 })
            {
                s.Bar(new Vector3(k * 0.85f, -0.3f, 0.20f), new Vector3(k * 0.85f, 0.42f, 0.20f), 0.07f, 0.07f, Iron);
                s.Bar(new Vector3(k * 0.85f, -0.3f, -0.18f), new Vector3(k * 0.85f, 0.92f, -0.30f), 0.07f, 0.07f, Iron);
                s.Bar(new Vector3(k * 0.85f, 0.42f, 0.24f), new Vector3(k * 0.85f, 0.42f, -0.24f), 0.07f, 0.06f, Iron);
            }

            for (int k = 0; k < 3; k++) s.Box(new Vector3(0, 0.46f, 0.18f - k * 0.16f), new Vector3(2.0f, 0.045f, 0.13f), Timber(Honey), fine ? 0.012f : 0.0f);
            for (int k = 0; k < 2; k++) s.Box(new Vector3(0, 0.66f + k * 0.18f, -0.245f - k * 0.02f), new Vector3(2.0f, 0.13f, 0.04f), Timber(Honey), fine ? 0.012f : 0.0f);
            s.Ball(new Vector3(0, 0.47f, 0.02f), new Vector3(1.95f, 0.24f, 0.50f), fine ? 14 : 6, fine ? 3 : 1, Snow, 0.0f, 1.0f);
            s.Ball(new Vector3(0, 0.90f, -0.27f), new Vector3(1.95f, 0.14f, 0.10f), fine ? 10 : 6, 2, Snow, 0.0f, 1.0f);
            return s.Done();
        }

        // ---- On the lifts: hung from the cable at the origin ----------------------------

        /// <summary>A chair for three with a safety bar, and two skiers on it.</summary>
        internal static Mesh Chair(bool fine)
        {
            var s = new SmoothShape();
            s.Box(new Vector3(0, 0.02f, 0), new Vector3(0.14f, 0.20f, 0.46f), Steel, 0.02f); // the grip
            s.Tube(new Vector3(0, 0, 0), new Vector3(0, -0.5f, 0), 0.045f, 0.045f, 7, Steel);
            s.Tube(new Vector3(0, -0.5f, 0), new Vector3(0, -1.45f, -0.46f), 0.045f, 0.045f, 7, Steel);
            s.Tube(new Vector3(-1.1f, -1.45f, -0.46f), new Vector3(1.1f, -1.45f, -0.46f), 0.040f, 0.040f, 7, Steel);
            foreach (int k in new[] { -1, 1 })
            {
                s.Tube(new Vector3(k * 1.1f, -1.45f, -0.46f), new Vector3(k * 1.1f, -2.55f, -0.44f), 0.035f, 0.035f, 6, Steel);
                s.Tube(new Vector3(k * 1.1f, -2.55f, -0.44f), new Vector3(k * 1.1f, -2.66f, 0.10f), 0.035f, 0.035f, 6, Steel);
                s.Tube(new Vector3(k * 1.1f, -1.75f, -0.46f), new Vector3(k * 1.1f, -2.10f, 0.24f), 0.025f, 0.025f, 5, Steel);
            }

            s.Tube(new Vector3(-1.1f, -2.10f, 0.24f), new Vector3(1.1f, -2.10f, 0.24f), 0.030f, 0.030f, 6, Yellow);
            for (int k = 0; k < 6; k++) s.Box(new Vector3(0, -2.02f - k * 0.10f, -0.44f), new Vector3(2.16f, 0.075f, 0.035f), Blue);
            for (int k = 0; k < 5; k++) s.Box(new Vector3(0, -2.67f, -0.38f + k * 0.11f), new Vector3(2.16f, 0.035f, 0.085f), Blue);
            WinterPeople.Sitting(s, new Vector3(-0.55f, -2.60f, 0.02f), new Color(0.90f, 0.20f, 0.16f));
            WinterPeople.Sitting(s, new Vector3(0.50f, -2.60f, 0.02f), new Color(1.0f, 0.74f, 0.14f));
            return s.Done();
        }

        /// <summary>A red cabin with windows all round, a rack for skis and lit inside.</summary>
        internal static Mesh Cabin(bool fine)
        {
            var s = new SmoothShape();
            s.Box(new Vector3(0, 0.03f, 0), new Vector3(0.20f, 0.28f, 0.90f), Steel, 0.03f);
            foreach (int k in new[] { -1, 1 }) s.Tube(new Vector3(0, 0.12f, k * 0.34f), new Vector3(0.02f, 0.12f, k * 0.34f + 0.01f), 0.14f, 0.14f, 8, Iron, true);
            s.Tube(new Vector3(0, 0, 0), new Vector3(0, -2.30f, 0), 0.080f, 0.080f, 8, Steel);
            s.Tube(new Vector3(0, -2.05f, -0.8f), new Vector3(0, -2.05f, 0.8f), 0.060f, 0.060f, 7, Steel, true);
            foreach (int k in new[] { -1, 1 }) s.Tube(new Vector3(0, -2.05f, k * 0.8f), new Vector3(0, -2.42f, k * 0.8f), 0.05f, 0.05f, 6, Steel);
            // A shell that swells in the middle, with its corners rounded.
            const float hw = 1.02f, hd = 1.22f, top = -2.42f;
            Vector3 P(float a, float y)
            {
                float f = (top - y) / 2.35f, swell = 1.0f + 0.10f * Mathf.Sin(Mathf.Clamp(f, 0.0f, 1.0f) * Mathf.Pi), c = Mathf.Cos(a), q = Mathf.Sin(a), n = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 6.0f) + Mathf.Pow(Mathf.Abs(q), 6.0f), -1.0f / 6.0f);
                float tuck = f < 0.06f ? 0.93f : f > 0.94f ? 0.90f : 1.0f;
                return new Vector3(c * n * hw * swell * tuck, y, q * n * hd * swell * tuck);
            }

            const int around = 28;
            float[] ys = { top, top - 0.12f, top - 0.42f, top - 0.80f, top - 1.18f, top - 1.38f, top - 1.90f, top - 2.24f, top - 2.35f };
            for (int band = 0; band < ys.Length - 1; band++)
            {
                Color c = band is 2 or 3 ? Dark : Red;
                int from = band;
                s.Grid((i, k) => P(i * Mathf.Tau / around, ys[from + k]), around, 1, c, true, p => new Vector3(p.X, 0, p.Z));
            }

            foreach (float y in new[] { ys[2], ys[4] }) for (int i = 0; i < around; i++) s.Tube(P(i * Mathf.Tau / around, y) * new Vector3(1.01f, 1, 1.01f), P((i + 1) * Mathf.Tau / around, y) * new Vector3(1.01f, 1, 1.01f), 0.030f, 0.030f, 4, White);
            foreach (int i in new[] { 3, 11, 17, 25, 7, 21 }) s.Tube(P(i * Mathf.Tau / around, ys[2]) * new Vector3(1.01f, 1, 1.01f), P(i * Mathf.Tau / around, ys[4]) * new Vector3(1.01f, 1, 1.01f), 0.032f, 0.032f, 4, White);
            Vector3 Lid(int i) => P(i * Mathf.Tau / around, top);
            for (int i = 0; i < around; i++)
            {
                s.Tri(new Vector3(0, top + 0.16f, 0), Lid(i), Lid(i + 1), Vector3.Up, Red);
                s.Tri(new Vector3(0, ys[^1] - 0.05f, 0), P(i * Mathf.Tau / around, ys[^1]), P((i + 1) * Mathf.Tau / around, ys[^1]), Vector3.Down, Iron);
            }

            s.Ball(new Vector3(0, top + 0.02f, 0), new Vector3(hw * 1.9f, 0.55f, hd * 1.9f), 16, 3, Snow, 0.0f, 1.0f);
            // People in it, as shadows against the light.
            s.Box(new Vector3(0, top - 0.16f, 0), new Vector3(1.0f, 0.05f, 1.3f), Bulb);
            foreach (int side in new[] { -1, 1 })
            {
                s.Box(new Vector3(side * 1.16f, top - 1.72f, 0.1f), new Vector3(0.05f, 0.05f, 1.1f), Steel);
                for (int k = 0; k < 4; k++) s.Bar(new Vector3(side * 1.20f, top - 2.1f, -0.30f + k * 0.24f), new Vector3(side * 1.20f, top - 0.6f, -0.34f + k * 0.24f), 0.03f, 0.08f, k % 2 == 0 ? Yellow : Blue);
            }

            return s.Done();
        }
    }
}
