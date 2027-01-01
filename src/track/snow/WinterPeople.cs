using Godot;
using System;

namespace HoverRacer
{
    /// <summary>
    /// People dressed for the snow, about 1.8 m tall and facing +z: quilted coats, knitted hats, scarves, mittens
    /// and boots. The coat takes each copy's own colour, hat and trousers are picked by its random number. Arms are
    /// marked as limbs, so the crowd waves, claps and shifts its weight (see CraftedLook, `people`).
    /// </summary>
    public static class WinterPeople
    {
        /// <summary>How many kinds Person makes.</summary>
        public const int Kinds = 6;

        private static readonly Color Coat = SmoothShape.Of(1, 1, 1, SmoothShape.TintCloth), Legs = SmoothShape.Of(1, 1, 1, SmoothShape.Trousers), Hat = SmoothShape.Of(1, 1, 1, SmoothShape.Hat), Skin = SmoothShape.Of(0.90f, 0.68f, 0.55f, SmoothShape.Skin);
        private static readonly Color Boot = SmoothShape.Of(0.20f, 0.15f, 0.12f, SmoothShape.Cloth), Dark = SmoothShape.Of(0.12f, 0.12f, 0.15f, SmoothShape.Cloth), Pale = SmoothShape.Of(0.92f, 0.90f, 0.86f, SmoothShape.Cloth);

        /// <summary>
        /// 0: both arms up, waving. 1: clapping. 2: hands in pockets. 3: one arm up. 4: holding a warm drink.
        /// 5: in a long coat with a hood. `fine` is for close by.
        /// </summary>
        public static Mesh Person(int kind, bool fine = true)
        {
            var s = new SmoothShape();
            int around = fine ? 10 : 5;
            bool long_ = kind == 5;
            float stance = kind == 2 ? 0.13f : 0.11f;
            foreach (int side in new[] { -1, 1 })
            {
                s.Extra = new Vector2(3, 0);
                float ahead = kind == 3 ? side * 0.06f : 0.0f, x = side * stance;
                if (fine)
                {
                    s.Body(new[] { (0.0f, 0.066f, 0.13f, ahead + 0.045f), (0.05f, 0.072f, 0.14f, ahead + 0.045f), (0.11f, 0.066f, 0.10f, ahead + 0.02f), (0.17f, 0.068f, 0.075f, ahead), (0.30f, 0.078f, 0.082f, ahead), (0.33f, 0.070f, 0.074f, ahead) }, 8, Boot, new Vector3(x, 0, 0));
                    s.Body(new[] { (0.29f, 0.072f, 0.078f, ahead), (0.50f, 0.080f, 0.088f, ahead * 0.7f + 0.01f), (0.70f, 0.095f, 0.105f, ahead * 0.3f), (0.90f, 0.105f, 0.120f, 0.0f) }, 8, Legs, new Vector3(x * 0.95f, 0, 0));
                }
                else
                {
                    s.Box(new Vector3(x, 0.08f, 0.04f), new Vector3(0.14f, 0.16f, 0.27f), Boot);
                    s.Tube(new Vector3(x, 0.12f, ahead), new Vector3(x * 0.95f, 0.88f, 0), 0.085f, 0.11f, 3, Legs);
                }
            }

            // The coat: a hem that flares, a waist, a chest, and shoulders that round off into the collar.
            s.Extra = Vector2.Zero;
            float hem = long_ ? 0.42f : 0.74f;
            var coat = new[] { (hem, 0.225f, 0.165f, 0.0f), (hem + 0.03f, 0.235f, 0.178f, 0.0f), (0.95f, 0.215f, 0.160f, 0.0f), (1.12f, 0.225f, 0.165f, 0.005f), (1.28f, 0.235f, 0.160f, 0.0f), (1.38f, 0.205f, 0.135f, -0.005f), (1.44f, 0.125f, 0.105f, 0.0f), (1.49f, 0.095f, 0.095f, 0.01f), (1.53f, 0.090f, 0.092f, 0.012f) };
            s.Body(fine ? coat : new[] { coat[0], coat[3], coat[5], coat[6], coat[8] }, fine ? 14 : 5, Coat);
            if (fine)
            {
                s.Bar(new Vector3(0, hem + 0.05f, 0.172f), new Vector3(0, 1.36f, 0.140f), 0.025f, 0.012f, Dark); // the zip
                foreach (int side in new[] { -1, 1 }) s.Box(new Vector3(side * 0.105f, 0.95f, 0.136f), new Vector3(0.09f, 0.022f, 0.02f), Dark);
            }

            // Scarf or collar, then the head.
            Color scarf = kind % 2 == 0 ? Hat : Pale;
            if (fine)
            {
                s.Body(new[] { (1.440f, 0.105f, 0.105f, 0.01f), (1.465f, 0.128f, 0.128f, 0.012f), (1.505f, 0.132f, 0.132f, 0.014f), (1.545f, 0.110f, 0.112f, 0.014f) }, 12, scarf);
                s.Body(new[] { (1.18f, 0.045f, 0.018f, 0.180f), (1.20f, 0.052f, 0.022f, 0.182f), (1.40f, 0.045f, 0.024f, 0.152f), (1.47f, 0.040f, 0.024f, 0.128f) }, 6, scarf, new Vector3(0.05f, 0, 0));
                s.Ball(new Vector3(0, 1.655f, 0.012f), new Vector3(0.205f, 0.270f, 0.230f), 12, 8, Skin);
                s.Ball(new Vector3(0, 1.645f, 0.132f), new Vector3(0.036f, 0.050f, 0.045f), 6, 4, Skin);
                if (kind == 0 || kind == 3)
                {
                    // Ski goggles.
                    s.Ball(new Vector3(0, 1.688f, 0.070f), new Vector3(0.200f, 0.082f, 0.150f), 12, 4, SmoothShape.Of(0.95f, 0.50f, 0.12f, SmoothShape.Metal));
                    s.Tube(new Vector3(0, 1.660f, 0.010f), new Vector3(0, 1.715f, 0.010f), 0.112f, 0.110f, 12, Dark);
                }
                else
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        s.Ball(new Vector3(side * 0.040f, 1.685f, 0.117f), Vector3.One * 0.024f, 5, 3, Dark);
                        s.Bar(new Vector3(side * 0.022f, 1.712f, 0.120f), new Vector3(side * 0.060f, 1.712f, 0.110f), 0.010f, 0.012f, Dark);
                    }

                    s.Bar(new Vector3(-0.026f, 1.598f, 0.115f), new Vector3(0.026f, 1.598f, 0.115f), 0.010f, 0.012f, SmoothShape.Of(0.62f, 0.32f, 0.28f, SmoothShape.Skin));
                }
            }
            else s.Ball(new Vector3(0, 1.655f, 0.012f), new Vector3(0.22f, 0.28f, 0.24f), 5, 3, Skin);

            if (long_)
            {
                // A hood with a fur edge.
                if (fine)
                {
                    s.Grid((i, k) =>
                    {
                        float a = Mathf.Pi * (0.02f + 0.96f * i / 12.0f), b = Mathf.Lerp(-0.35f, 1.0f, k / 6.0f) * Mathf.Pi * 0.5f; // a dome, open in front
                        return new Vector3(Mathf.Cos(a) * 0.150f * Mathf.Cos(b), 1.655f + Mathf.Sin(b) * 0.185f, 0.050f - Mathf.Sin(a) * 0.185f * Mathf.Cos(b));
                    }, 12, 6, Coat, false, p => new Vector3(p.X, p.Y - 1.62f, p.Z - 0.05f));
                    for (int k = 0; k < 12; k++)
                    {
                        Vector3 P(int n) { float a = Mathf.Lerp(-0.62f, 1.62f, n / 12.0f) * Mathf.Pi; a = Mathf.Lerp(-0.20f, 1.20f, n / 12.0f) * Mathf.Pi; return new Vector3(Mathf.Cos(a) * 0.140f, 1.655f + Mathf.Sin(a) * 0.180f, 0.070f); }
                        s.Tube(P(k), P(k + 1), 0.032f, 0.032f, 5, Pale);
                    }
                }
                else s.Ball(new Vector3(0, 1.67f, -0.035f), new Vector3(0.31f, 0.38f, 0.28f), 6, 3, Coat);
            }
            else
            {
                // A knitted hat pulled down over the ears, with a turned-up edge and on most a bobble.
                s.Ball(new Vector3(0, 1.700f, 0.0f), new Vector3(0.246f, 0.265f, 0.262f), around, fine ? 4 : 2, Hat, 0.08f, 1.0f);
                if (fine) s.Body(new[] { (1.695f, 0.116f, 0.124f, 0.0f), (1.705f, 0.130f, 0.138f, 0.0f), (1.750f, 0.130f, 0.138f, 0.0f), (1.760f, 0.116f, 0.124f, 0.0f) }, 12, Hat);
                if (kind != 2 && fine) s.Ball(new Vector3(0, 1.855f, 0.0f), Vector3.One * 0.10f, fine ? 8 : 4, fine ? 5 : 2, Pale);
            }

            // Arms, from the shoulder through the elbow to a mitten.
            foreach (int side in new[] { -1, 1 })
            {
                (Vector3 elbow, Vector3 hand, float swing) = kind switch
                {
                    0 => (new Vector3(0.39f, 1.52f, 0.03f), new Vector3(0.36f, 1.84f, 0.07f), 0.42f),
                    1 => (new Vector3(0.31f, 1.08f, 0.10f), new Vector3(0.055f, 1.20f, 0.33f), -0.16f),
                    3 => side > 0 ? (new Vector3(0.38f, 1.54f, 0.02f), new Vector3(0.32f, 1.88f, 0.05f), 0.55f) : (new Vector3(0.30f, 1.06f, -0.03f), new Vector3(0.27f, 0.84f, 0.09f), -0.05f),
                    4 => side > 0 ? (new Vector3(0.29f, 1.06f, 0.06f), new Vector3(0.10f, 1.22f, 0.29f), -0.05f) : (new Vector3(0.29f, 1.05f, 0.04f), new Vector3(0.12f, 1.16f, 0.27f), -0.03f),
                    _ => (new Vector3(0.31f, 1.07f, -0.04f), new Vector3(0.215f, 0.90f, 0.10f), -0.03f),
                };
                Vector3 shoulder = new Vector3(side * 0.200f, 1.335f, 0), e = new Vector3(side * elbow.X, elbow.Y, elbow.Z), h = new Vector3(side * hand.X, hand.Y, hand.Z);
                s.Extra = new Vector2(side < 0 ? 1 : 2, swing);
                Limb(s, shoulder, e, h, fine);
                Vector3 way = (h - e).Normalized();
                bool pocket = kind is 2 or 5;
                if (pocket) continue;
                s.Ball(h + way * 0.055f, new Vector3(0.105f, 0.125f, 0.105f), fine ? 8 : 3, fine ? 5 : 2, kind % 2 == 0 ? Dark : Hat);
                if (fine) s.Ball(h + way * 0.03f + new Vector3(-side * 0.055f, 0.01f, 0.01f), new Vector3(0.045f, 0.075f, 0.045f), 5, 3, kind % 2 == 0 ? Dark : Hat);
                if (kind == 4 && side > 0 && fine) s.Turned(new[] { (0.032f, 0.0f), (0.042f, 0.12f), (0.036f, 0.12f), (0.0f, 0.11f) }, fine ? 9 : 5, SmoothShape.Of(0.88f, 0.20f, 0.16f, SmoothShape.Paint), h + new Vector3(-0.03f, 0.03f, 0.07f));
            }

            return s.Done();
        }

        /// <summary>A sleeve bent at the elbow.</summary>
        private static void Limb(SmoothShape s, Vector3 shoulder, Vector3 elbow, Vector3 hand, bool fine)
        {
            if (!fine)
            {
                s.Tube(shoulder, elbow, 0.085f, 0.070f, 3, Coat);
                s.Tube(elbow, hand, 0.070f, 0.058f, 3, Coat);
                return;
            }

            const int parts = 7, around = 8;
            Vector3 Along(float f)
            {
                // A soft bend rather than a corner.
                Vector3 a = shoulder.Lerp(elbow, f), b = elbow.Lerp(hand, f), straight = f < 0.5f ? shoulder.Lerp(elbow, f * 2.0f) : elbow.Lerp(hand, f * 2.0f - 1.0f);
                return straight.Lerp(a.Lerp(b, f), 0.35f);
            }

            Vector3 facing = (elbow - shoulder).Cross(hand - elbow);
            facing = facing.LengthSquared() < 1e-6f ? Vector3.Back : facing.Normalized();
            s.Grid((i, k) =>
            {
                float f = k / (float)parts, a = Mathf.Tau * i / around, r = Mathf.Lerp(0.088f, 0.058f, f) * (k == parts ? 0.9f : 1.0f);
                Vector3 way = (Along(Mathf.Min(f + 0.05f, 1.0f)) - Along(Mathf.Max(f - 0.05f, 0.0f))).Normalized(), y = facing, x = y.Cross(way).Normalized();
                return Along(f) + x * Mathf.Cos(a) * r + y * Mathf.Sin(a) * r;
            }, around, parts, Coat, true, p =>
            {
                float best = 9.0f; Vector3 at = shoulder;
                for (int n = 0; n <= 8; n++) { Vector3 q = Along(n / 8.0f); if (q.DistanceSquaredTo(p) < best) { best = q.DistanceSquaredTo(p); at = q; } }
                return p - at;
            });
            s.Ball(shoulder, Vector3.One * 0.176f, 8, 5, Coat);
        }

        /// <summary>
        /// A skier crouched over two skis with poles, going toward +z. Drawn with the plain CraftedLook: the run moves it.
        /// </summary>
        public static Mesh Skier(bool fine = true)
        {
            var s = new SmoothShape();
            int n = fine ? 9 : 5;
            Color ski = SmoothShape.Of(1, 1, 1, SmoothShape.TintPaint), shell = SmoothShape.Of(0.15f, 0.15f, 0.18f, SmoothShape.Metal);
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 0.15f;
                // A ski, turned up at its tip.
                s.Box(new Vector3(x, 0.035f, 0.02f), new Vector3(0.095f, 0.03f, 1.50f), ski);
                s.Bar(new Vector3(x, 0.035f, 0.76f), new Vector3(x, 0.13f, 0.96f), 0.085f, 0.03f, ski);
                s.Body(new[] { (0.05f, 0.060f, 0.150f, 0.05f), (0.12f, 0.062f, 0.135f, 0.05f), (0.22f, 0.065f, 0.080f, 0.05f), (0.36f, 0.074f, 0.082f, 0.10f) }, n, shell, new Vector3(x, 0, 0));
                s.Tube(new Vector3(x, 0.34f, 0.10f), new Vector3(x * 1.05f, 0.56f, 0.24f), 0.075f, 0.085f, n, Legs);
                s.Tube(new Vector3(x * 1.05f, 0.55f, 0.24f), new Vector3(x * 0.8f, 0.86f, -0.10f), 0.088f, 0.115f, n, Legs);
                s.Ball(new Vector3(x * 1.05f, 0.555f, 0.24f), Vector3.One * 0.18f, n, 4, Legs);
                Vector3 shoulder = new Vector3(side * 0.20f, 1.27f, 0.12f), elbow = new Vector3(side * 0.36f, 1.03f, 0.20f), hand = new Vector3(side * 0.34f, 1.00f, 0.46f);
                Limb(s, shoulder, elbow, hand, fine);
                s.Ball(hand + new Vector3(0, 0, 0.04f), Vector3.One * 0.115f, 6, 4, Dark);
                s.Tube(hand + new Vector3(0, 0.08f, 0.05f), new Vector3(side * 0.46f, 0.22f, -0.42f), 0.011f, 0.009f, 4, shell);
                s.Turned(new[] { (0.0f, 0.0f), (0.05f, 0.01f), (0.0f, 0.02f) }, 6, Dark, new Vector3(side * 0.455f, 0.27f, -0.38f));
            }

            // Bent forward from the hips.
            Transform3D was = s.At;
            s.At = new Transform3D(new Basis(Vector3.Right, 0.42f), new Vector3(0, 0.82f, -0.10f));
            s.Body(new[] { (-0.08f, 0.170f, 0.150f, 0.0f), (0.0f, 0.215f, 0.175f, 0.0f), (0.22f, 0.205f, 0.150f, 0.0f), (0.40f, 0.235f, 0.160f, 0.0f), (0.52f, 0.200f, 0.135f, 0.0f), (0.59f, 0.105f, 0.100f, 0.0f), (0.64f, 0.090f, 0.090f, 0.0f) }, fine ? 12 : 6, Coat);
            s.At = was;
            var head = new Vector3(0, 1.53f, 0.24f);
            s.Ball(head, new Vector3(0.21f, 0.26f, 0.23f), n, fine ? 7 : 4, Skin);
            s.Ball(head + new Vector3(0, 0.035f, -0.015f), new Vector3(0.275f, 0.270f, 0.300f), fine ? 12 : 6, fine ? 6 : 3, SmoothShape.Of(1, 1, 1, SmoothShape.TintPaint), -0.05f, 1.0f); // helmet
            s.Ball(head + new Vector3(0, 0.030f, 0.070f), new Vector3(0.215f, 0.095f, 0.140f), n, 4, SmoothShape.Of(0.95f, 0.55f, 0.15f, SmoothShape.Metal));
            if (fine) s.Body(new[] { (1.385f, 0.11f, 0.11f, 0.20f), (1.41f, 0.125f, 0.125f, 0.205f), (1.45f, 0.11f, 0.115f, 0.21f) }, 10, Hat);
            return s.Done();
        }

        /// <summary>A snowmobile with its rider standing on the boards, going toward +z. Drawn and coloured like Skier.</summary>
        public static Mesh Snowmobile(bool fine = true)
        {
            var s = new SmoothShape();
            int n = fine ? 9 : 5;
            Color body = SmoothShape.Of(1, 1, 1, SmoothShape.TintPaint), black = SmoothShape.Of(0.06f, 0.06f, 0.07f, SmoothShape.Paint), steel = SmoothShape.Of(0.55f, 0.57f, 0.60f, SmoothShape.Metal);
            // The belt at the back, round its wheels.
            var loop = new[] { new Vector2(-1.45f, 0.12f), new Vector2(-1.62f, 0.30f), new Vector2(-1.45f, 0.48f), new Vector2(0.05f, 0.56f), new Vector2(0.22f, 0.34f), new Vector2(-0.10f, 0.04f), new Vector2(-1.25f, 0.02f) };
            for (int k = 0; k < loop.Length; k++)
            {
                Vector2 a = loop[k], b = loop[(k + 1) % loop.Length], o = new Vector2(a.Y - b.Y, b.X - a.X);
                if (o.Dot((a + b) * 0.5f - new Vector2(-0.7f, 0.28f)) < 0.0f) o = -o;
                s.Quad(new Vector3(-0.20f, a.Y, a.X), new Vector3(0.20f, a.Y, a.X), new Vector3(0.20f, b.Y, b.X), new Vector3(-0.20f, b.Y, b.X), new Vector3(0, o.Y, o.X), black);
                int bars = fine ? Mathf.RoundToInt(a.DistanceTo(b) / 0.13f) : 0;
                for (int m = 0; m < bars; m++)
                {
                    Vector2 p = a.Lerp(b, (m + 0.5f) / bars) + o.Normalized() * 0.03f;
                    s.Bar(new Vector3(-0.20f, p.Y, p.X), new Vector3(0.20f, p.Y, p.X), 0.05f, 0.05f, black);
                }
            }

            foreach (int side in new[] { -1, 1 })
            {
                if (fine) for (int k = 0; k < 4; k++) s.Tube(new Vector3(side * 0.17f, 0.20f, -1.35f + k * 0.40f), new Vector3(side * 0.22f, 0.20f, -1.35f + k * 0.40f), 0.12f, 0.12f, 10, steel, true);
                // A ski in front, turned up at its tip, on its two arms.
                float x = side * 0.50f;
                s.Box(new Vector3(x, 0.035f, 1.10f), new Vector3(0.17f, 0.045f, 1.05f), body);
                s.Bar(new Vector3(x, 0.035f, 1.60f), new Vector3(x, 0.24f, 1.88f), 0.15f, 0.045f, body);
                s.Bar(new Vector3(x, 0.05f, 1.10f), new Vector3(side * 0.40f, 0.42f, 1.02f), 0.07f, 0.09f, steel);
                s.Bar(new Vector3(side * 0.44f, 0.32f, 1.04f), new Vector3(side * 0.16f, 0.50f, 0.85f), 0.05f, 0.05f, steel);
                s.Box(new Vector3(side * 0.32f, 0.33f, -0.42f), new Vector3(0.20f, 0.05f, 1.55f), black); // running board
                s.Bar(new Vector3(side * 0.10f, 0.92f, 0.50f), new Vector3(side * 0.40f, 0.98f, 0.38f), 0.045f, 0.045f, black); // handlebar
            }

            s.Box(new Vector3(0, 0.56f, -0.55f), new Vector3(0.44f, 0.20f, 1.70f), body, fine ? 0.05f : 0.0f);
            s.Box(new Vector3(0, 0.73f, -0.62f), new Vector3(0.34f, 0.16f, 1.20f), black, fine ? 0.05f : 0.0f); // seat
            s.Box(new Vector3(0, 0.62f, -1.50f), new Vector3(0.40f, 0.05f, 0.40f), black); // snow flap
            s.Ball(new Vector3(0, 0.50f, 0.72f), new Vector3(0.78f, 0.62f, 1.35f), fine ? 14 : 7, fine ? 8 : 4, body); // bonnet
            s.Quad(new Vector3(-0.24f, 0.76f, 0.86f), new Vector3(0.24f, 0.76f, 0.86f), new Vector3(0.19f, 1.08f, 0.56f), new Vector3(-0.19f, 1.08f, 0.56f), new Vector3(0, 0.6f, 1.0f), SmoothShape.Of(0.12f, 0.16f, 0.22f, SmoothShape.Metal)); // screen
            s.Quad(new Vector3(-0.24f, 0.76f, 0.85f), new Vector3(0.24f, 0.76f, 0.85f), new Vector3(0.19f, 1.08f, 0.55f), new Vector3(-0.19f, 1.08f, 0.55f), new Vector3(0, -0.6f, -1.0f), black);
            foreach (int side in new[] { -1, 1 }) s.Ball(new Vector3(side * 0.16f, 0.56f, 1.34f), new Vector3(0.15f, 0.09f, 0.08f), 8, 4, SmoothShape.Of(1.0f, 0.95f, 0.82f, SmoothShape.Lamp));
            if (fine) s.Box(new Vector3(0, 0.62f, -1.42f), new Vector3(0.26f, 0.07f, 0.05f), SmoothShape.Of(1.0f, 0.12f, 0.08f, SmoothShape.Lamp));

            // The rider: knees bent, leaning on the bars.
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 0.30f;
                s.Body(new[] { (0.35f, 0.065f, 0.150f, -0.22f), (0.44f, 0.068f, 0.120f, -0.24f), (0.58f, 0.078f, 0.085f, -0.24f) }, n, black, new Vector3(x, 0, 0));
                s.Tube(new Vector3(x, 0.56f, -0.24f), new Vector3(x * 1.05f, 0.88f, -0.02f), 0.080f, 0.090f, n, Legs);
                s.Tube(new Vector3(x * 1.05f, 0.87f, -0.02f), new Vector3(x * 0.45f, 1.10f, -0.40f), 0.092f, 0.120f, n, Legs);
                s.Ball(new Vector3(x * 1.05f, 0.88f, -0.02f), Vector3.One * 0.19f, n, 4, Legs);
                Limb(s, new Vector3(side * 0.21f, 1.50f, -0.14f), new Vector3(side * 0.42f, 1.26f, 0.06f), new Vector3(side * 0.36f, 1.02f, 0.36f), fine);
                s.Ball(new Vector3(side * 0.36f, 1.00f, 0.38f), Vector3.One * 0.12f, 6, 4, Dark);
            }

            Transform3D was = s.At;
            s.At = new Transform3D(new Basis(Vector3.Right, 0.52f), new Vector3(0, 1.06f, -0.40f));
            s.Body(new[] { (-0.08f, 0.170f, 0.150f, 0.0f), (0.0f, 0.215f, 0.175f, 0.0f), (0.22f, 0.205f, 0.155f, 0.0f), (0.40f, 0.240f, 0.165f, 0.0f), (0.52f, 0.200f, 0.135f, 0.0f), (0.59f, 0.105f, 0.100f, 0.0f), (0.64f, 0.090f, 0.090f, 0.0f) }, fine ? 12 : 6, Coat);
            s.At = was;
            var head = new Vector3(0, 1.74f, -0.02f);
            s.Ball(head, new Vector3(0.290f, 0.300f, 0.330f), fine ? 12 : 6, fine ? 8 : 4, body); // a full helmet
            s.Ball(head + new Vector3(0, 0.015f, 0.075f), new Vector3(0.235f, 0.120f, 0.200f), n, 4, SmoothShape.Of(0.10f, 0.12f, 0.16f, SmoothShape.Metal));
            s.Box(head + new Vector3(0, 0.115f, 0.190f), new Vector3(0.20f, 0.025f, 0.15f), black); // peak
            return s.Done();
        }

        /// <summary>Someone sitting on a chairlift in a coat of this colour, skis hanging: the seat's front edge is at the origin.</summary>
        internal static void Sitting(SmoothShape s, Vector3 at, Color coat)
        {
            Transform3D was = s.At;
            s.At = was * new Transform3D(Basis.Identity, at);
            Color cloth = new Color(coat, SmoothShape.Cloth / 15.0f), shell = SmoothShape.Of(0.15f, 0.15f, 0.18f, SmoothShape.Metal);
            s.Body(new[] { (0.0f, 0.215f, 0.165f, -0.30f), (0.20f, 0.205f, 0.155f, -0.31f), (0.42f, 0.235f, 0.160f, -0.31f), (0.54f, 0.195f, 0.135f, -0.31f), (0.61f, 0.10f, 0.10f, -0.30f), (0.66f, 0.09f, 0.09f, -0.29f) }, 10, cloth);
            s.Ball(new Vector3(0, 0.80f, -0.28f), new Vector3(0.21f, 0.27f, 0.23f), 8, 6, Skin);
            s.Ball(new Vector3(0, 0.835f, -0.295f), new Vector3(0.270f, 0.265f, 0.290f), 10, 5, cloth, -0.05f, 1.0f);
            s.Ball(new Vector3(0, 0.83f, -0.21f), new Vector3(0.21f, 0.09f, 0.14f), 8, 4, SmoothShape.Of(0.95f, 0.55f, 0.15f, SmoothShape.Metal));
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 0.11f;
                s.Tube(new Vector3(x, 0.05f, -0.28f), new Vector3(x, 0.04f, 0.14f), 0.105f, 0.088f, 7, Dark);
                s.Tube(new Vector3(x, 0.05f, 0.14f), new Vector3(x, -0.40f, 0.20f), 0.088f, 0.070f, 7, Dark);
                s.Body(new[] { (-0.56f, 0.058f, 0.140f, 0.25f), (-0.48f, 0.060f, 0.120f, 0.24f), (-0.34f, 0.072f, 0.080f, 0.20f) }, 7, shell, new Vector3(x, 0, 0));
                s.Box(new Vector3(x, -0.585f, 0.22f), new Vector3(0.09f, 0.03f, 1.60f), cloth);
                s.Tube(new Vector3(side * 0.20f, 0.48f, -0.30f), new Vector3(side * 0.28f, 0.22f, -0.20f), 0.080f, 0.066f, 7, cloth);
                s.Tube(new Vector3(side * 0.28f, 0.22f, -0.20f), new Vector3(side * 0.12f, 0.16f, 0.06f), 0.066f, 0.056f, 7, cloth);
            }

            s.At = was;
        }
    }
}
