using Godot;
using System;

namespace HoverRacer
{
    /// <summary>
    /// The small things of Riviera Keys: windows, balconies, cafe tables,
    /// lamps, people, plants. Pieces that go on a wall have the wall at z = 0
    /// and stick out toward +z; everything else stands on y = 0.
    /// </summary>
    public static class CoastProps
    {
        private static Color Matte(float r, float g, float b) { return Shape.Of(new Color(r, g, b), Shape.Matte); }

        private static readonly Color White = Matte(0.95f, 0.95f, 0.92f);
        private static readonly Color Stone = Matte(0.82f, 0.76f, 0.66f);
        private static readonly Color Iron = Matte(0.13f, 0.14f, 0.16f);
        private static readonly Color Wood = Matte(0.52f, 0.36f, 0.22f);
        private static readonly Color Green = Matte(0.22f, 0.42f, 0.16f);
        private static readonly Color Leaf = Matte(0.32f, 0.52f, 0.20f);
        private static readonly Color Glass = Shape.Of(new Color(0.04f, 0.08f, 0.11f), Shape.Glass);
        private static readonly Color Clear = Shape.Of(new Color(0.32f, 0.52f, 0.58f), Shape.Glass);
        private static readonly Color Steel = Shape.Of(new Color(0.80f, 0.83f, 0.86f), Shape.Gloss);
        private static readonly Color Own = Shape.Of(Colors.White, Shape.MatteTint);
        private static readonly Color OwnDark = Shape.Of(new Color(0.72f, 0.72f, 0.72f), Shape.MatteTint);
        private static readonly Color OwnGloss = Shape.Of(Colors.White, Shape.GlossTint);
        private static readonly Color Lamp = Shape.Of(new Color(1.0f, 0.94f, 0.78f), Shape.Light);

        // ---- On the walls ------------------------------------------------

        /// <summary>One old town window, 0.96 by 1.7, centred on the origin: frame, sill, lintel and open shutters in the copy's colour.</summary>
        public static Mesh Window(bool flowers, int tier = 0)
        {
            var s = new Shape();
            foreach (float side in new[] { -1.0f, 1.0f })
            {
                s.Box(side * 0.52f, 0, 0.05f, 0.10f, 1.86f, 0.14f, White);
                // A shutter folded back against the wall but not quite flat, with its slats.
                float x0 = side * 0.60f, x1 = side * 1.10f, z0 = 0.06f, z1 = 0.20f;
                s.Quad(new Vector3(x0, -0.88f, z0), new Vector3(x1, -0.88f, z1), new Vector3(x1, 0.90f, z1), new Vector3(x0, 0.90f, z0), Own);
                s.Quad(new Vector3(x1, -0.88f, z1), new Vector3(x1, -0.88f, 0), new Vector3(x1, 0.90f, 0), new Vector3(x1, 0.90f, z1), OwnDark);
                s.Quad(new Vector3(x0, 0.90f, z0), new Vector3(x1, 0.90f, z1), new Vector3(x1, 0.90f, 0), new Vector3(x0, 0.90f, 0), Own);
                foreach (float y in new[] { -0.44f, 0.46f })
                {
                    for (int k = 0; k < 4; k++)
                    {
                        float yy = y - 0.27f + k * 0.18f;
                        s.Quad(new Vector3(x0 + side * 0.07f, yy, z0 + 0.03f), new Vector3(x1 - side * 0.07f, yy, z1), new Vector3(x1 - side * 0.07f, yy + 0.09f, z1 - 0.01f), new Vector3(x0 + side * 0.07f, yy + 0.09f, z0 + 0.02f), OwnDark);
                    }
                }
            }

            s.Box(0, 0.98f, 0.08f, 1.30f, 0.16f, 0.20f, White);
            s.Box(0, 1.09f, 0.11f, 1.46f, 0.07f, 0.28f, White);
            s.Box(0, -0.94f, 0.12f, 1.34f, 0.12f, 0.30f, White);
            s.Box(0, 0, 0.03f, 0.06f, 1.7f, 0.08f, White);
            s.Box(0, 0.30f, 0.03f, 0.96f, 0.05f, 0.07f, White);
            if (tier > 0)
            {
                // Profiled lintel, sill and shutter straps in front of the painted glass.
                s.Box(0, 1.157f, 0.12f, 1.56f, 0.076f, 0.32f, Stone);
                s.Box(0, -1.033f, 0.097f, 1.22f, 0.071f, 0.245f, Stone);
                for (int side = -1; side <= 1; side += 2)
                {
                    s.Box(side * 0.432f, -1.14f, 0.112f, 0.137f, 0.17f, 0.164f, White);
                    if (tier < 2) continue;
                    s.Box(side * 0.229f, 0, 0.05f, 0.031f, 1.75f, 0.051f, White);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float y = k * 0.735f;
                        s.Bar(new Vector3(side * 0.595f, y, 0.097f), new Vector3(side * 0.995f, y, 0.211f), 0.047f, Iron);
                    }
                }
                if (tier == 3)
                {
                    s.Box(0, -0.284f, 0.063f, 0.956f, 0.039f, 0.044f, White);
                    if (flowers)
                    {
                        s.Box(0, -0.677f, 0.345f, 1.182f, 0.063f, 0.327f, Stone);
                        for (int k = 0; k < 9; k++)
                        {
                            float x = -0.5f + k * 0.125f;
                            float y = -0.719f - (k * 5 % 4) * 0.061f;
                            s.Bar(new Vector3(x, -0.56f, 0.46f), new Vector3(x, y, 0.523f), 0.032f, Green);
                            s.Ball(new Vector3(x, y, 0.532f), new Vector3(0.125f, 0.158f, 0.096f), 5, 3, k % 2 == 0 ? Leaf : Matte(0.97f, 0.29f, 0.42f));
                        }
                    }
                }
            }
            if (flowers)
            {
                s.Box(0, -0.78f, 0.34f, 1.10f, 0.24f, 0.26f, Matte(0.62f, 0.32f, 0.20f));
                for (int k = 0; k < 6; k++)
                {
                    var at = new Vector3(-0.45f + k * 0.18f, -0.58f + (k % 2) * 0.06f, 0.36f + (k % 3) * 0.05f);
                    s.Ball(at, new Vector3(0.28f, 0.26f, 0.26f), 5, 3, k % 3 == 0 ? Leaf : (k % 2 == 0 ? Matte(0.92f, 0.22f, 0.36f) : Matte(0.96f, 0.48f, 0.62f)));
                }
            }

            return s.Done();
        }

        /// <summary>An iron balcony for one window, its floor at y = 0.</summary>
        public static Mesh Balcony()
        {
            var s = new Shape();
            const float w = 1.45f, d = 1.15f, h = 1.0f;
            s.Box(0, -0.09f, d * 0.5f, w * 2.0f, 0.18f, d, White);
            foreach (float side in new[] { -1.0f, 1.0f })
            {
                s.Frustum(new Vector3(side * 1.05f, -0.62f, 0.12f), 0.16f, 0.22f, 0.18f, 0.75f, 0.45f, new Vector3(0, 0, 0.26f), White);
                s.Bar(new Vector3(side * w, h, 0), new Vector3(side * w, h, d), 0.06f, Iron);
                for (int k = 0; k < 5; k++) Rod(s, new Vector3(side * w, 0, d * (k + 0.5f) / 5.0f), h, new Vector3(0.02f, 0, 0.02f));
            }

            s.Bar(new Vector3(-w, h, d), new Vector3(w, h, d), 0.06f, Iron);
            s.Bar(new Vector3(-w, 0.12f, d), new Vector3(w, 0.12f, d), 0.04f, Iron);
            for (int k = 0; k < 13; k++) Rod(s, new Vector3(-w + k * w / 6.0f, 0, d), h, new Vector3(0.022f, 0, 0.012f));
            foreach (float x in new[] { -1.05f, 0.95f })
            {
                s.Frustum(new Vector3(x, 0, 0.8f), 0.30f, 0.30f, 0.40f, 0.40f, 0.36f, Vector3.Zero, Matte(0.70f, 0.38f, 0.24f));
                s.Ball(new Vector3(x, 0.66f, 0.8f), new Vector3(0.75f, 0.75f, 0.75f), 6, 4, x < 0 ? Green : Leaf);
            }

            return s.Done();
        }

        /// <summary>A thin upright as one flat strip: enough for a railing.</summary>
        private static void Rod(Shape s, Vector3 foot, float high, Vector3 half) { s.Quad(foot - half, foot + half, foot + half + Vector3.Up * high, foot - half + Vector3.Up * high, Iron); }

        /// <summary>A shop or cafe front 4 m wide and 3.2 m tall: door, wide windows, fascia board and wall lamps.</summary>
        public static Mesh ShopFront()
        {
            var s = new Shape();
            s.Box(0, 1.6f, 0.05f, 4.0f, 3.2f, 0.10f, Own);
            s.Box(-0.85f, 1.45f, 0.09f, 1.9f, 1.8f, 0.10f, Glass);
            s.Box(1.25f, 1.2f, 0.09f, 1.0f, 2.3f, 0.10f, Glass);
            s.Box(-0.85f, 0.32f, 0.12f, 2.1f, 0.5f, 0.12f, OwnDark);
            foreach (float x in new[] { -1.85f, -0.85f, 0.15f }) s.Box(x, 1.45f, 0.14f, 0.09f, 1.9f, 0.12f, White);
            foreach (float x in new[] { 0.70f, 1.80f }) s.Box(x, 1.25f, 0.14f, 0.10f, 2.5f, 0.12f, White);
            s.Box(-0.85f, 2.38f, 0.14f, 2.1f, 0.09f, 0.12f, White);
            s.Box(1.25f, 2.48f, 0.14f, 1.2f, 0.10f, 0.12f, White);
            s.Box(1.62f, 1.1f, 0.17f, 0.05f, 0.35f, 0.06f, Steel);
            s.Box(0, 2.88f, 0.16f, 3.9f, 0.46f, 0.18f, White);
            for (int k = 0; k < 7; k++) s.Box(-1.35f + k * 0.45f, 2.88f, 0.26f, k % 3 == 2 ? 0.14f : 0.26f, 0.20f, 0.03f, OwnDark);
            foreach (float x in new[] { -1.98f, 1.98f }) s.Ball(new Vector3(x, 2.35f, 0.32f), Vector3.One * 0.26f, 6, 4, Lamp);
            s.Box(1.25f, 0.06f, 0.5f, 1.4f, 0.12f, 0.9f, Stone);
            return s.Done();
        }

        /// <summary>A panelled front door with steps and a small porch roof.</summary>
        public static Mesh Door(int tier = 0)
        {
            var s = new Shape();
            s.Box(0, 1.25f, 0.06f, 1.1f, 2.3f, 0.12f, Own);
            foreach (float y in new[] { 0.75f, 1.65f }) s.Box(0, y, 0.13f, 0.75f, 0.65f, 0.05f, OwnDark);
            foreach (float x in new[] { -0.68f, 0.68f }) s.Box(x, 1.3f, 0.10f, 0.26f, 2.6f, 0.24f, Stone);
            s.Box(0, 2.66f, 0.12f, 1.75f, 0.28f, 0.30f, Stone);
            s.Frustum(new Vector3(0, 2.8f, 0.45f), 2.0f, 0.95f, 2.0f, 0.15f, 0.42f, new Vector3(0, 0, -0.38f), Matte(0.74f, 0.38f, 0.26f));
            s.Box(0, 0.07f, 0.55f, 1.6f, 0.14f, 0.9f, Stone);
            s.Ball(new Vector3(0.95f, 2.1f, 0.22f), Vector3.One * 0.24f, 6, 4, Lamp);
            if (tier > 0)
            {
                // Fanlight and a projecting stone arch under the terracotta canopy.
                const float spring = 2.02f;
                int count = 6 + 4 * tier;
                Vector3 Arc(int k, float radius, float z)
                {
                    float a = Mathf.Pi * k / count;
                    return new Vector3(radius * Mathf.Cos(a), spring + radius * Mathf.Sin(a), z);
                }

                for (int k = 0; k < count; k++)
                {
                    s.Tri(new Vector3(0, spring, 0.17f), Arc(k, 0.49f, 0.17f), Arc(k + 1, 0.49f, 0.17f), Glass);
                    s.Quad(Arc(k, 0.48f, 0.24f), Arc(k + 1, 0.48f, 0.24f), Arc(k + 1, 0.62f, 0.24f), Arc(k, 0.62f, 0.24f), Stone);
                    s.Quad(Arc(k, 0.48f, 0.24f), Arc(k, 0.48f, 0.15f), Arc(k + 1, 0.48f, 0.15f), Arc(k + 1, 0.48f, 0.24f), White);
                    if (tier >= 2 && k % 3 == 1) s.Bar(new Vector3(0, spring, 0.194f), Arc(k, 0.49f, 0.194f), 0.029f, White);
                }
                s.Box(0, spring, 0.195f, 1.12f, 0.069f, 0.082f, White);
                s.Ball(new Vector3(0.408f, 1.16f, 0.171f), new Vector3(0.102f, 0.102f, 0.115f), 4 + 2 * tier, 4, Steel);
                if (tier >= 2)
                {
                    s.Box(0, 2.55f, 0.267f, 0.18f, 0.245f, 0.076f, White);
                    for (int k = -5; k <= 5; k++)
                    {
                        float x = k * 0.18f;
                        s.Tube(new Vector3(x, 2.81f, 0.94f), new Vector3(x, 3.22f, 0.16f), 0.067f, 0.064f, 2 * tier + 2, Matte(0.88f, 0.47f, 0.29f), true);
                    }
                }
                if (tier == 3)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int k = 1; k <= 6; k++) s.Box(side * 0.68f, k * 0.36f, 0.219f, 0.28f, 0.032f, 0.038f, White);
                    }
                    s.Box(0, 0.159f, 0.55f, 1.66f, 0.048f, 0.96f, White);
                }
            }
            return s.Done();
        }

        /// <summary>One metre of plain moulding along x, for cornices and string courses. Scale it to length.</summary>
        public static Mesh Trim()
        {
            var s = new Shape();
            s.Box(0, 0, 0, 1, 1, 1, Own);
            return s.Done();
        }

        /// <summary>A dentilled cornice section 1 m long: scale x only a little.</summary>
        public static Mesh Cornice()
        {
            var s = new Shape();
            s.Box(0, 0.0f, 0.18f, 1.0f, 0.22f, 0.44f, Own);
            s.Box(0, -0.18f, 0.11f, 1.0f, 0.14f, 0.26f, Own);
            for (int k = 0; k < 2; k++) s.Box(-0.25f + k * 0.5f, -0.34f, 0.10f, 0.22f, 0.20f, 0.22f, OwnDark);
            return s.Done();
        }

        /// <summary>A beach hotel balcony, one bay of 4 m: glass front, dividers, a table and chairs. Floor at y = 0.</summary>
        public static Mesh HotelBalcony()
        {
            var s = new Shape();
            const float d = 1.75f;
            s.Box(0, -0.13f, d * 0.5f, 4.0f, 0.26f, d, White);
            s.Box(0, 0.50f, d - 0.05f, 3.9f, 0.78f, 0.04f, Clear);
            s.Box(0, 0.94f, d - 0.05f, 4.0f, 0.08f, 0.10f, Steel);
            foreach (float x in new[] { -1.95f, 0.0f, 1.95f }) s.Box(x, 0.46f, d - 0.05f, 0.06f, 0.92f, 0.08f, Steel);
            s.Box(-2.0f, 1.15f, d * 0.45f, 0.10f, 2.3f, d * 0.9f, White);
            s.Tube(new Vector3(0.7f, 0, 0.95f), new Vector3(0.7f, 0.65f, 0.95f), 0.05f, 0.05f, 4, Steel);
            s.Tube(new Vector3(0.7f, 0.65f, 0.95f), new Vector3(0.7f, 0.70f, 0.95f), 0.42f, 0.42f, 8, White, true);
            foreach (float x in new[] { -0.05f, 1.45f })
            {
                s.Box(x, 0.40f, 0.95f, 0.48f, 0.08f, 0.48f, Own);
                s.Box(x + (x < 0.5f ? -0.22f : 0.22f), 0.72f, 0.95f, 0.07f, 0.6f, 0.48f, Own);
                s.Box(x, 0.18f, 0.95f, 0.38f, 0.36f, 0.06f, Steel);
            }

            return s.Done();
        }

        /// <summary>The Grand Hotel's window dressing: a stone balustrade, a moulded arch and a striped blind. Floor at y = 0, window centre above it.</summary>
        public static Mesh GrandBalcony()
        {
            var s = new Shape();
            s.Box(0, -0.15f, 0.55f, 3.3f, 0.30f, 1.1f, Stone);
            foreach (float x in new[] { -1.2f, 1.2f }) s.Frustum(new Vector3(x, -0.95f, 0.15f), 0.24f, 0.2f, 0.30f, 0.8f, 0.7f, new Vector3(0, 0, 0.28f), Stone);
            s.Box(0, 0.95f, 1.0f, 3.3f, 0.16f, 0.24f, White);
            for (int k = 0; k < 9; k++) s.Tube(new Vector3(-1.4f + k * 0.35f, 0, 1.0f), new Vector3(-1.4f + k * 0.35f, 0.9f, 1.0f), 0.10f, 0.07f, 5, White);
            foreach (float x in new[] { -1.6f, 1.6f })
            {
                s.Box(x, 0.5f, 1.0f, 0.22f, 1.1f, 0.30f, White);
                s.Box(x, 0.95f, 0.5f, 0.18f, 0.14f, 1.0f, White);
                s.Box(x * 0.72f, 1.4f, 0.08f, 0.22f, 2.8f, 0.22f, White);
            }

            for (int k = 0; k < 8; k++)
            {
                float a0 = Mathf.Pi * k / 8.0f, a1 = Mathf.Pi * (k + 1) / 8.0f;
                Vector3 P(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, 2.62f + Mathf.Sin(a) * r, z);
                s.Quad(P(a0, 1.0f, 0.2f), P(a0, 1.28f, 0.2f), P(a1, 1.28f, 0.2f), P(a1, 1.0f, 0.2f), White);
                s.Quad(P(a0, 1.28f, 0.2f), P(a0, 1.28f, 0.0f), P(a1, 1.28f, 0.0f), P(a1, 1.28f, 0.2f), White);
            }

            s.Box(0, 3.95f, 0.15f, 0.34f, 0.46f, 0.32f, White);
            const int stripes = 7;
            for (int k = 0; k < stripes; k++)
            {
                float x0 = -1.12f + 2.24f * k / stripes, x1 = -1.12f + 2.24f * (k + 1) / stripes;
                s.Quad(new Vector3(x0, 2.7f, 0.22f), new Vector3(x1, 2.7f, 0.22f), new Vector3(x1, 1.95f, 1.0f), new Vector3(x0, 1.95f, 1.0f), k % 2 == 0 ? Own : White);
                s.Quad(new Vector3(x0, 1.95f, 1.0f), new Vector3(x1, 1.95f, 1.0f), new Vector3(x1, 1.72f, 1.0f), new Vector3(x0, 1.72f, 1.0f), k % 2 == 0 ? Own : White);
            }

            return s.Done();
        }

        /// <summary>An air conditioner on brackets.</summary>
        public static Mesh Cooler()
        {
            var s = new Shape();
            s.Box(0, 0, 0.30f, 0.9f, 0.62f, 0.36f, White);
            s.Tube(new Vector3(-0.12f, 0, 0.48f), new Vector3(-0.12f, 0, 0.50f), 0.24f, 0.24f, 10, Iron, true);
            s.Box(0, -0.36f, 0.24f, 0.8f, 0.05f, 0.46f, Iron);
            return s.Done();
        }

        // ---- On the roofs ------------------------------------------------

        public static Mesh Chimney()
        {
            var s = new Shape();
            s.Box(0, 0.7f, 0, 0.8f, 2.4f, 0.6f, Own);
            s.Box(0, 1.98f, 0, 1.0f, 0.18f, 0.8f, White);
            foreach (float x in new[] { -0.2f, 0.2f }) s.Tube(new Vector3(x, 2.05f, 0), new Vector3(x, 2.5f, 0), 0.14f, 0.11f, 6, Matte(0.72f, 0.38f, 0.25f), true);
            return s.Done();
        }

        public static Mesh Aerial()
        {
            var s = new Shape();
            s.Bar(new Vector3(0, -0.5f, 0), new Vector3(0, 2.6f, 0), 0.05f, Iron);
            s.Bar(new Vector3(-0.7f, 2.4f, 0), new Vector3(0.7f, 2.4f, 0), 0.035f, Iron);
            for (int k = 0; k < 6; k++) s.Bar(new Vector3(-0.6f + k * 0.24f, 2.4f, -0.35f + k * 0.03f), new Vector3(-0.6f + k * 0.24f, 2.4f, 0.35f - k * 0.03f), 0.025f, Iron);
            for (int k = 0; k < 8; k++)
            {
                float a0 = Mathf.Tau * k / 8.0f, a1 = Mathf.Tau * (k + 1) / 8.0f;
                var c = new Vector3(0.5f, 0.6f, 0.2f);
                s.Tri(c, c + new Vector3(Mathf.Cos(a0) * 0.42f, Mathf.Sin(a0) * 0.42f, 0.16f), c + new Vector3(Mathf.Cos(a1) * 0.42f, Mathf.Sin(a1) * 0.42f, 0.16f), White);
            }

            return s.Done();
        }

        /// <summary>A dormer window, for hipped roofs. Its face looks toward +z.</summary>
        public static Mesh Dormer()
        {
            var s = new Shape();
            Color tile = Matte(0.76f, 0.40f, 0.27f);
            s.Box(0, 0.35f, -0.7f, 1.5f, 1.5f, 1.9f, Own);
            s.Box(0, 0.40f, 0.27f, 0.85f, 1.05f, 0.05f, Glass);
            s.Box(0, 0.40f, 0.30f, 0.06f, 1.05f, 0.06f, White);
            s.Box(0, -0.18f, 0.32f, 1.1f, 0.10f, 0.16f, White);
            Vector3 a = new Vector3(-0.95f, 1.05f, 0.45f), b = new Vector3(0.95f, 1.05f, 0.45f), t = new Vector3(0, 1.75f, 0.45f), back = new Vector3(0, 0, -2.2f);
            s.Quad(a, t, t + back, a + back, tile);
            s.Quad(t, b, b + back, t + back, tile);
            s.Tri(a, b, t, White);
            return s.Done();
        }

        /// <summary>A roof terrace corner: planters, a table under a pergola, washing on a line.</summary>
        public static Mesh RoofTerrace()
        {
            var s = new Shape();
            foreach (float x in new[] { -1.6f, 1.6f })
            {
                foreach (float z in new[] { -1.3f, 1.3f }) s.Bar(new Vector3(x, 0, z), new Vector3(x, 2.5f, z), 0.12f, Wood);
                s.Bar(new Vector3(x, 2.5f, -1.5f), new Vector3(x, 2.5f, 1.5f), 0.12f, Wood);
            }

            for (int k = 0; k < 8; k++) s.Bar(new Vector3(-1.9f, 2.62f, -1.4f + k * 0.4f), new Vector3(1.9f, 2.62f, -1.4f + k * 0.4f), 0.07f, Wood);
            for (int k = 0; k < 7; k++) s.Ball(new Vector3(-1.6f + k * 0.5f, 2.75f, -0.9f + (k % 3) * 0.7f), new Vector3(0.95f, 0.5f, 0.9f), 6, 3, k % 3 == 1 ? Matte(0.86f, 0.24f, 0.58f) : Leaf);
            s.Box(0, 0.72f, 0, 1.3f, 0.07f, 0.8f, White);
            s.Box(0, 0.36f, 0, 0.12f, 0.7f, 0.12f, White);
            foreach (float x in new[] { -0.95f, 0.95f }) s.Box(x, 0.42f, 0, 0.42f, 0.10f, 0.42f, Own);
            foreach (float x in new[] { -2.6f, 2.6f })
            {
                s.Box(x, 0.25f, 0.6f, 0.6f, 0.5f, 1.6f, Matte(0.68f, 0.40f, 0.27f));
                s.Ball(new Vector3(x, 0.75f, 0.6f), new Vector3(0.9f, 0.9f, 1.8f), 7, 4, Green);
            }

            return s.Done();
        }

        /// <summary>A 5 m line of washing.</summary>
        public static Mesh Washing()
        {
            var s = new Shape();
            foreach (float x in new[] { -2.5f, 2.5f }) s.Bar(new Vector3(x, 0, 0), new Vector3(x, 1.9f, 0), 0.06f, Iron);
            s.Bar(new Vector3(-2.5f, 1.85f, 0), new Vector3(2.5f, 1.85f, 0), 0.02f, White);
            Color[] cloth = { White, Own, Matte(0.55f, 0.72f, 0.86f), White, Matte(0.95f, 0.80f, 0.45f), Own };
            for (int k = 0; k < 6; k++)
            {
                float x = -2.1f + k * 0.78f, drop = 0.7f + (k % 3) * 0.25f, swing = 0.10f + (k % 2) * 0.12f;
                s.Quad(new Vector3(x, 1.84f, 0), new Vector3(x + 0.62f, 1.84f, 0), new Vector3(x + 0.62f, 1.84f - drop, swing), new Vector3(x, 1.84f - drop, swing), cloth[k]);
            }

            return s.Done();
        }

        /// <summary>Hotel roof plant: a lift house, coolers and pipes, about 7 by 5 m.</summary>
        public static Mesh RoofPlant()
        {
            var s = new Shape();
            s.Box(-1.8f, 1.4f, 0, 3.0f, 2.8f, 3.6f, White);
            s.Box(-1.8f, 2.9f, 0, 3.3f, 0.2f, 3.9f, Stone);
            foreach (float z in new[] { -1.2f, 1.2f })
            {
                s.Box(1.8f, 0.75f, z, 2.2f, 1.1f, 1.6f, Steel);
                s.Tube(new Vector3(1.8f, 1.3f, z), new Vector3(1.8f, 1.45f, z), 0.6f, 0.6f, 10, Iron, true);
            }

            s.Tube(new Vector3(3.4f, 0, 1.9f), new Vector3(3.4f, 2.0f, 1.9f), 0.9f, 0.9f, 10, Own, true);
            s.Tube(new Vector3(3.4f, 2.0f, 1.9f), new Vector3(3.4f, 2.6f, 1.9f), 0.95f, 0.1f, 10, Stone);
            return s.Done();
        }

        // ---- On the ground -----------------------------------------------

        /// <summary>A round table for two under a parasol in the copy's colour.</summary>
        public static Mesh CafeTable()
        {
            var s = new Shape();
            s.Tube(new Vector3(0, 0, 0), new Vector3(0, 2.5f, 0), 0.04f, 0.04f, 5, White);
            s.Tube(new Vector3(0, 0.72f, 0), new Vector3(0, 0.77f, 0), 0.52f, 0.52f, 10, White, true);
            AddParasol(s, new Vector3(0, 2.05f, 0), 1.55f, 0.65f, 8);
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.Tau / 3.0f + 0.5f;
                var p = new Vector3(Mathf.Cos(a) * 0.92f, 0, Mathf.Sin(a) * 0.92f);
                s.Box(p + Vector3.Up * 0.44f, new Vector3(0.42f, 0.06f, 0.42f), Wood);
                Vector3 back = p.Normalized() * 0.20f, wide = new Vector3(-back.Z, 0, back.X);
                s.Quad(p + back - wide + Vector3.Up * 0.46f, p + back + wide + Vector3.Up * 0.46f, p + back * 1.4f + wide + Vector3.Up * 0.95f, p + back * 1.4f - wide + Vector3.Up * 0.95f, Wood);
                foreach (float f in new[] { -0.8f, 0.8f }) s.Bar(p + wide * f, p + wide * f + Vector3.Up * 0.44f, 0.04f, Iron);
            }

            return s.Done();
        }

        private static void AddParasol(Shape s, Vector3 rim, float radius, float high, int ribs)
        {
            Vector3 top = rim + Vector3.Up * high;
            for (int k = 0; k < ribs; k++)
            {
                float a0 = Mathf.Tau * k / ribs, a1 = Mathf.Tau * (k + 1) / ribs;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * radius, d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * radius;
                Color c = k % 2 == 0 ? Own : White;
                Vector3 m0 = rim + d0 * 0.55f + Vector3.Up * high * 0.62f, m1 = rim + d1 * 0.55f + Vector3.Up * high * 0.62f;
                s.Tri(top, m0, m1, c);
                s.Quad(m0, rim + d0, rim + d1, m1, c);
                s.Quad(rim + d0, rim + d0 + Vector3.Down * 0.22f, rim + d1 + Vector3.Down * 0.22f, rim + d1, k % 2 == 0 ? White : Own);
            }

            s.Ball(top, Vector3.One * 0.14f, 5, 3, White);
        }

        /// <summary>A beach parasol with two loungers and a cool box. The parasol is in the copy's colour.</summary>
        public static Mesh BeachSet()
        {
            var s = new Shape();
            s.Bar(new Vector3(0, -0.3f, 0), new Vector3(0, 2.7f, 0), 0.08f, White);
            AddParasol(s, new Vector3(0, 2.1f, 0), 1.7f, 0.75f, 10);
            foreach (float x in new[] { -1.15f, 1.15f })
            {
                s.Box(x, 0.34f, -0.35f, 0.72f, 0.08f, 1.35f, White);
                s.Quad(new Vector3(x - 0.36f, 0.36f, 0.32f), new Vector3(x + 0.36f, 0.36f, 0.32f), new Vector3(x + 0.36f, 0.80f, 0.95f), new Vector3(x - 0.36f, 0.80f, 0.95f), White);
                s.Box(x, 0.40f, -0.35f, 0.60f, 0.05f, 1.3f, Own);
                foreach (float z in new[] { -0.9f, 0.3f }) foreach (float f in new[] { -0.3f, 0.3f }) s.Bar(new Vector3(x + f, 0, z), new Vector3(x + f, 0.34f, z), 0.05f, Wood);
            }

            s.Box(0.25f, 0.18f, -0.4f, 0.42f, 0.34f, 0.30f, Matte(0.18f, 0.48f, 0.72f));
            s.Box(0.25f, 0.37f, -0.4f, 0.44f, 0.06f, 0.32f, White);
            return s.Done();
        }

        /// <summary>The parasol alone, for sand that can be driven on.</summary>
        public static Mesh Parasol()
        {
            var s = new Shape();
            s.Bar(new Vector3(0, -0.3f, 0), new Vector3(0, 2.7f, 0), 0.08f, White);
            AddParasol(s, new Vector3(0, 2.1f, 0), 1.7f, 0.75f, 10);
            return s.Done();
        }

        /// <summary>
        /// One 4 m length of a first-floor terrace: floor, brackets back to the
        /// wall, railing and flower boxes. Its floor is at y = 0, and nothing of
        /// it reaches the ground.
        /// </summary>
        public static Mesh Terrace()
        {
            var s = new Shape();
            const float d = 3.4f;
            s.Box(0, -0.14f, d * 0.5f, 4.0f, 0.28f, d, Stone);
            s.Box(0, -0.14f, d + 0.04f, 4.0f, 0.36f, 0.10f, White);
            foreach (float x in new[] { -1.3f, 1.3f }) s.Frustum(new Vector3(x, -1.25f, 0.12f), 0.20f, 0.22f, 0.24f, 2.3f, 1.0f, new Vector3(0, 0, 1.02f), White);
            s.Bar(new Vector3(-2, 1.0f, d - 0.1f), new Vector3(2, 1.0f, d - 0.1f), 0.08f, Iron);
            s.Bar(new Vector3(-2, 0.12f, d - 0.1f), new Vector3(2, 0.12f, d - 0.1f), 0.05f, Iron);
            for (int k = 0; k < 16; k++) Rod(s, new Vector3(-1.9f + k * 0.253f, 0, d - 0.1f), 1.0f, new Vector3(0.022f, 0, 0.012f));
            s.Box(0, 0.88f, d + 0.12f, 2.6f, 0.24f, 0.28f, Matte(0.62f, 0.32f, 0.20f));
            for (int k = 0; k < 9; k++) s.Ball(new Vector3(-1.15f + k * 0.29f, 1.08f + (k % 2) * 0.06f, d + 0.12f + (k % 3) * 0.05f), new Vector3(0.40f, 0.34f, 0.36f), 5, 3, k % 3 == 0 ? Leaf : Own);
            return s.Done();
        }

        /// <summary>A promenade lamp with three globes.</summary>
        public static Mesh LampPost()
        {
            var s = new Shape();
            s.Tube(new Vector3(0, 0, 0), new Vector3(0, 0.8f, 0), 0.20f, 0.12f, 8, Iron);
            s.Tube(new Vector3(0, 0.8f, 0), new Vector3(0, 4.8f, 0), 0.08f, 0.06f, 6, Iron);
            foreach (float x in new[] { -0.75f, 0.75f })
            {
                s.Bar(new Vector3(0, 4.2f, 0), new Vector3(x, 4.35f, 0), 0.06f, Iron);
                s.Ball(new Vector3(x, 4.62f, 0), Vector3.One * 0.46f, 8, 5, Lamp);
                s.Tube(new Vector3(x, 4.34f, 0), new Vector3(x, 4.44f, 0), 0.05f, 0.14f, 6, Iron);
                // A banner in the copy's colour.
                s.Quad(new Vector3(x * 0.15f, 3.9f, 0), new Vector3(x * 0.95f, 3.9f, 0), new Vector3(x * 0.95f, 2.5f, 0), new Vector3(x * 0.15f, 2.3f, 0), x < 0 ? Own : White);
            }

            s.Ball(new Vector3(0, 5.05f, 0), Vector3.One * 0.52f, 8, 5, Lamp);
            return s.Done();
        }

        /// <summary>A slim modern lamp leaning over toward -x, for the bridge.</summary>
        public static Mesh BridgeLamp()
        {
            var s = new Shape();
            s.Tube(new Vector3(0, -0.6f, 0), new Vector3(0.1f, 6.5f, 0), 0.14f, 0.09f, 6, White);
            s.Tube(new Vector3(0.1f, 6.5f, 0), new Vector3(-1.9f, 7.6f, 0), 0.09f, 0.05f, 6, White);
            s.Box(-1.7f, 7.42f, 0, 1.2f, 0.10f, 0.28f, White);
            s.Box(-1.7f, 7.35f, 0, 1.0f, 0.05f, 0.20f, Lamp);
            return s.Done();
        }

        public static Mesh Bench()
        {
            var s = new Shape();
            for (int k = 0; k < 3; k++) s.Box(0, 0.46f, -0.18f + k * 0.18f, 1.9f, 0.05f, 0.14f, Wood);
            for (int k = 0; k < 3; k++) s.Box(0, 0.62f + k * 0.17f, 0.30f + k * 0.04f, 1.9f, 0.13f, 0.05f, Wood);
            foreach (float x in new[] { -0.8f, 0.8f })
            {
                s.Box(x, 0.22f, 0, 0.08f, 0.44f, 0.5f, Iron);
                s.Bar(new Vector3(x, 0.4f, 0.28f), new Vector3(x, 1.05f, 0.40f), 0.06f, Iron);
            }

            return s.Done();
        }

        /// <summary>A round stone tub of flowers in the copy's colour.</summary>
        public static Mesh FlowerTub()
        {
            var s = new Shape();
            s.Tube(new Vector3(0, 0, 0), new Vector3(0, 0.65f, 0), 0.62f, 0.85f, 10, Stone, true);
            s.Tube(new Vector3(0, 0.65f, 0), new Vector3(0, 0.75f, 0), 0.95f, 0.95f, 10, White, true);
            for (int k = 0; k < 9; k++)
            {
                float a = k * 2.4f, r = 0.25f + 0.055f * k;
                s.Ball(new Vector3(Mathf.Cos(a) * r, 0.92f + (k % 3) * 0.12f, Mathf.Sin(a) * r), new Vector3(0.52f, 0.46f, 0.52f), 5, 3, k % 3 == 0 ? Leaf : Own);
            }

            return s.Done();
        }

        /// <summary>A small hatchback, nose toward -z.</summary>
        public static Mesh Car()
        {
            var s = new Shape();
            s.Frustum(new Vector3(0, 0.32f, 0), 1.66f, 3.8f, 1.60f, 3.7f, 0.48f, Vector3.Zero, OwnGloss);
            s.Frustum(new Vector3(0, 0.80f, 0.25f), 1.56f, 2.6f, 1.22f, 1.55f, 0.52f, new Vector3(0, 0, 0.10f), Glass);
            s.Box(0, 1.34f, 0.35f, 1.26f, 0.06f, 1.58f, OwnGloss);
            foreach (float x in new[] { -0.80f, 0.80f })
            {
                foreach (float z in new[] { -1.2f, 1.2f })
                {
                    s.Tube(new Vector3(x - 0.08f, 0.32f, z), new Vector3(x + 0.08f, 0.32f, z), 0.32f, 0.32f, 9, Iron, true);
                    s.Tube(new Vector3(x + Mathf.Sign(x) * 0.09f, 0.32f, z), new Vector3(x + Mathf.Sign(x) * 0.10f, 0.32f, z), 0.18f, 0.18f, 7, Steel, true);
                }

                s.Box(x * 0.70f, 0.62f, -1.88f, 0.32f, 0.16f, 0.06f, Lamp);
                s.Box(x * 0.74f, 0.64f, 1.88f, 0.26f, 0.16f, 0.06f, Matte(0.8f, 0.10f, 0.08f));
            }

            s.Box(0, 0.38f, -1.9f, 1.5f, 0.16f, 0.12f, Iron);
            s.Box(0, 0.38f, 1.9f, 1.5f, 0.16f, 0.12f, Iron);
            return s.Done();
        }

        public static Mesh Scooter()
        {
            var s = new Shape();
            foreach (float z in new[] { -0.6f, 0.6f }) s.Tube(new Vector3(-0.05f, 0.24f, z), new Vector3(0.05f, 0.24f, z), 0.24f, 0.24f, 8, Iron, true);
            s.Box(0, 0.32f, 0, 0.32f, 0.10f, 0.7f, OwnGloss);
            s.Frustum(new Vector3(0, 0.32f, 0.5f), 0.38f, 0.7f, 0.26f, 0.6f, 0.38f, Vector3.Zero, OwnGloss);
            s.Box(0, 0.76f, 0.45f, 0.28f, 0.10f, 0.7f, Iron);
            s.Frustum(new Vector3(0, 0.30f, -0.42f), 0.42f, 0.08f, 0.30f, 0.08f, 0.65f, new Vector3(0, 0, -0.06f), OwnGloss);
            s.Bar(new Vector3(0, 0.3f, -0.6f), new Vector3(0, 1.0f, -0.42f), 0.07f, Steel);
            s.Bar(new Vector3(-0.3f, 1.0f, -0.42f), new Vector3(0.3f, 1.0f, -0.42f), 0.05f, Iron);
            return s.Done();
        }

        /// <summary>A market stall 3 m wide with crates of fruit, its awning striped in the copy's colour.</summary>
        public static Mesh Stall()
        {
            var s = new Shape();
            foreach (float x in new[] { -1.5f, 1.5f }) foreach (float z in new[] { -0.8f, 0.8f }) s.Bar(new Vector3(x, 0, z), new Vector3(x, z > 0 ? 2.2f : 2.7f, z), 0.07f, Wood);
            for (int k = 0; k < 8; k++)
            {
                float x0 = -1.7f + k * 0.425f, x1 = x0 + 0.425f;
                Color c = k % 2 == 0 ? Own : White;
                s.Quad(new Vector3(x0, 2.75f, -0.95f), new Vector3(x1, 2.75f, -0.95f), new Vector3(x1, 2.15f, 1.15f), new Vector3(x0, 2.15f, 1.15f), c);
                s.Quad(new Vector3(x0, 2.15f, 1.15f), new Vector3(x1, 2.15f, 1.15f), new Vector3(x1, 1.92f, 1.15f), new Vector3(x0, 1.92f, 1.15f), c);
            }

            s.Box(0, 0.45f, 0.1f, 2.9f, 0.9f, 1.2f, Wood);
            Color[] fruit = { Matte(0.95f, 0.52f, 0.10f), Matte(0.85f, 0.16f, 0.14f), Matte(0.55f, 0.72f, 0.18f), Matte(0.96f, 0.82f, 0.22f) };
            for (int k = 0; k < 4; k++)
            {
                float x = -1.08f + k * 0.72f;
                s.Box(x, 0.98f, 0.35f, 0.64f, 0.18f, 0.6f, Matte(0.72f, 0.56f, 0.36f));
                for (int n = 0; n < 5; n++) s.Ball(new Vector3(x - 0.2f + (n % 3) * 0.2f, 1.12f + (n / 3) * 0.05f, 0.20f + (n / 3) * 0.26f), Vector3.One * 0.24f, 5, 3, fruit[k]);
            }

            return s.Done();
        }

        /// <summary>Someone standing (or, with an arm up, waving). The shirt is in the copy's colour.</summary>
        public static Mesh Person(int kind, int tier = 0)
        {
            Color[] skin = { Matte(0.90f, 0.68f, 0.52f), Matte(0.52f, 0.33f, 0.22f), Matte(0.76f, 0.54f, 0.38f) };
            Color[] hair = { Matte(0.30f, 0.18f, 0.10f), Matte(0.08f, 0.07f, 0.07f), Matte(0.80f, 0.62f, 0.32f) };
            Color[] legs = { Matte(0.86f, 0.82f, 0.72f), Matte(0.16f, 0.24f, 0.42f), Matte(0.90f, 0.90f, 0.90f) };
            Color body = skin[kind], trousers = legs[kind];
            if (tier > 0)
            {
                var pose = kind == 0 ? Spectators.Outfit.SunHat : kind == 1 ? Spectators.Outfit.Shorts : Spectators.Outfit.Wave;
                return Spectators.Make(tier, pose, Own, trousers, body, hair[kind], White);
            }

            var s = new Shape();
            foreach (float x in new[] { -0.10f, 0.10f })
            {
                s.Tube(new Vector3(x, 0.45f, 0), new Vector3(x, 0.88f, 0), 0.085f, 0.105f, 5, trousers);
                s.Tube(new Vector3(x * 1.1f, 0.0f, 0.02f), new Vector3(x, 0.45f, 0), 0.055f, 0.07f, 5, kind == 1 ? trousers : body);
                s.Box(x * 1.1f, 0.04f, -0.05f, 0.11f, 0.08f, 0.26f, White);
            }

            s.Frustum(new Vector3(0, 0.84f, 0), 0.34f, 0.22f, 0.44f, 0.24f, 0.60f, Vector3.Zero, Own);
            s.Tube(new Vector3(0, 1.44f, 0), new Vector3(0, 1.54f, 0), 0.06f, 0.06f, 5, body);
            s.Ball(new Vector3(0, 1.66f, 0), new Vector3(0.22f, 0.27f, 0.24f), 7, 4, body);
            s.Ball(new Vector3(0, 1.71f, 0.02f), new Vector3(0.26f, 0.25f, 0.28f), 7, 3, hair[kind], 0.0f, 1.0f);
            s.Bar(new Vector3(-0.24f, 1.38f, 0), new Vector3(-0.30f, 0.90f, -0.06f), 0.10f, body);
            if (kind == 2) s.Bar(new Vector3(0.24f, 1.38f, 0), new Vector3(0.42f, 1.92f, -0.05f), 0.10f, body);
            else s.Bar(new Vector3(0.24f, 1.38f, 0), new Vector3(0.28f, 0.95f, -0.14f), 0.10f, body);
            if (kind == 0) s.Tube(new Vector3(0, 1.77f, 0), new Vector3(0, 1.80f, 0), 0.26f, 0.24f, 9, Matte(0.92f, 0.82f, 0.58f), true);
            return s.Done();
        }

        /// <summary>Someone lying on a towel, 1.8 m long along z.</summary>
        public static Mesh Sunbather()
        {
            var s = new Shape();
            Color skin = Matte(0.86f, 0.62f, 0.46f);
            s.Box(0, 0.03f, 0, 0.95f, 0.05f, 2.0f, Own);
            for (int k = 0; k < 4; k++) s.Box(0, 0.065f, -0.75f + k * 0.5f, 0.95f, 0.02f, 0.16f, White);
            foreach (float x in new[] { -0.10f, 0.10f }) s.Tube(new Vector3(x, 0.15f, 0.85f), new Vector3(x, 0.17f, 0.05f), 0.06f, 0.09f, 5, skin);
            s.Box(0, 0.17f, -0.28f, 0.40f, 0.18f, 0.60f, skin);
            s.Box(0, 0.18f, 0.02f, 0.38f, 0.19f, 0.20f, OwnDark);
            s.Ball(new Vector3(0, 0.20f, -0.76f), Vector3.One * 0.25f, 6, 4, Matte(0.25f, 0.15f, 0.09f));
            foreach (float x in new[] { -0.30f, 0.30f }) s.Bar(new Vector3(x * 0.8f, 0.15f, -0.5f), new Vector3(x * 1.3f, 0.12f, -0.05f), 0.09f, skin);
            return s.Done();
        }

        /// <summary>A thatched beach bar with stools and bottles, on a round deck whose floor is at y = 0. Stands in shallow water.</summary>
        public static Mesh BeachBar()
        {
            var s = new Shape();
            Color thatch = Matte(0.78f, 0.64f, 0.38f), shade = Matte(0.66f, 0.52f, 0.30f);
            s.Tube(new Vector3(0, -0.18f, 0), new Vector3(0, 0, 0), 4.3f, 4.3f, 16, Wood, true);
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.Tau / 6.0f;
                s.Tube(new Vector3(Mathf.Cos(a) * 3.8f, -3.5f, Mathf.Sin(a) * 3.8f), new Vector3(Mathf.Cos(a) * 3.8f, 0.0f, Mathf.Sin(a) * 3.8f), 0.16f, 0.16f, 6, Wood);
                s.Tube(new Vector3(Mathf.Cos(a) * 2.6f, -0.1f, Mathf.Sin(a) * 2.6f), new Vector3(Mathf.Cos(a) * 2.5f, 2.6f, Mathf.Sin(a) * 2.5f), 0.12f, 0.10f, 6, Wood);
            }

            for (int n = 0; n < 3; n++)
            {
                float r0 = 3.9f - n * 1.15f, r1 = r0 - 1.45f, y0 = 2.35f + n * 0.72f, y1 = y0 + 0.95f;
                for (int k = 0; k < 14; k++)
                {
                    float a0 = k * Mathf.Tau / 14.0f, a1 = (k + 1) * Mathf.Tau / 14.0f, jag = k % 2 == 0 ? 0.18f : 0.0f;
                    s.Quad(new Vector3(Mathf.Cos(a0) * r0, y0 - jag, Mathf.Sin(a0) * r0), new Vector3(Mathf.Cos(a0) * Mathf.Max(r1, 0.05f), y1, Mathf.Sin(a0) * Mathf.Max(r1, 0.05f)), new Vector3(Mathf.Cos(a1) * Mathf.Max(r1, 0.05f), y1, Mathf.Sin(a1) * Mathf.Max(r1, 0.05f)), new Vector3(Mathf.Cos(a1) * r0, y0 - 0.18f + jag, Mathf.Sin(a1) * r0), (k + n) % 2 == 0 ? thatch : shade);
                }
            }

            for (int k = 0; k < 9; k++)
            {
                float a0 = k * Mathf.Tau / 12.0f, a1 = (k + 1) * Mathf.Tau / 12.0f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * 1.9f, 0, Mathf.Sin(a0) * 1.9f), p1 = new Vector3(Mathf.Cos(a1) * 1.9f, 0, Mathf.Sin(a1) * 1.9f), up = Vector3.Up * 1.1f;
                s.Quad(p0, p1, p1 + up, p0 + up, k % 2 == 0 ? Own : White);
                s.Quad(p0 * 0.85f + up, p0 * 1.12f + up, p1 * 1.12f + up, p1 * 0.85f + up, Wood);
                Vector3 stool = (p0 + p1) * 0.5f * 1.45f;
                s.Tube(stool, stool + Vector3.Up * 0.75f, 0.05f, 0.05f, 4, Wood);
                s.Tube(stool + Vector3.Up * 0.75f, stool + Vector3.Up * 0.82f, 0.22f, 0.22f, 7, Own, true);
            }

            for (int k = 0; k < 9; k++) s.Tube(new Vector3(-0.8f + k * 0.2f, 1.1f, 0.2f), new Vector3(-0.8f + k * 0.2f, 1.5f, 0.2f), 0.06f, 0.03f, 5, k % 3 == 0 ? Green : (k % 3 == 1 ? Matte(0.75f, 0.3f, 0.12f) : White));
            s.Box(0, 0.55f, 0.2f, 2.0f, 1.1f, 0.4f, Wood);
            return s.Done();
        }

        /// <summary>A volleyball net with its lines on the sand, 8 m wide.</summary>
        public static Mesh Volleyball()
        {
            var s = new Shape();
            foreach (float x in new[] { -4.0f, 4.0f }) s.Tube(new Vector3(x, -0.4f, 0), new Vector3(x, 2.5f, 0), 0.07f, 0.06f, 6, Own);
            s.Bar(new Vector3(-4, 2.42f, 0), new Vector3(4, 2.42f, 0), 0.07f, White);
            s.Bar(new Vector3(-4, 1.45f, 0), new Vector3(4, 1.45f, 0), 0.05f, White);
            for (int k = 1; k < 20; k++) s.Bar(new Vector3(-4 + k * 0.4f, 1.45f, 0), new Vector3(-4 + k * 0.4f, 2.42f, 0), 0.018f, White);
            for (int k = 1; k < 4; k++) s.Bar(new Vector3(-4, 1.45f + k * 0.24f, 0), new Vector3(4, 1.45f + k * 0.24f, 0), 0.018f, White);
            s.Ball(new Vector3(1.0f, 3.1f, -1.2f), Vector3.One * 0.28f, 7, 5, White);
            return s.Done();
        }

        public static Mesh Bollard()
        {
            var s = new Shape();
            s.Tube(new Vector3(0, 0, 0), new Vector3(0, 0.55f, 0), 0.20f, 0.16f, 8, Iron);
            s.Ball(new Vector3(0, 0.60f, 0), new Vector3(0.52f, 0.30f, 0.52f), 8, 4, Iron);
            return s.Done();
        }

        /// <summary>A line of flags one unit long along x with a little sag. Scale x to the span.</summary>
        public static Mesh Bunting()
        {
            var s = new Shape();
            Color[] cloth = { Matte(0.90f, 0.24f, 0.24f), White, Matte(0.12f, 0.52f, 0.72f), Matte(0.99f, 0.76f, 0.20f), White, Matte(0.16f, 0.60f, 0.42f) };
            const int flags = 26;
            Vector3 P(float f) => new Vector3(f - 0.5f, -1.5f * 4.0f * f * (1.0f - f), 0);
            for (int k = 0; k < flags; k++)
            {
                float f0 = k / (float)flags, f1 = (k + 1) / (float)flags;
                Vector3 a = P(f0), b = P(f1);
                s.Quad(a, b, b + Vector3.Up * 0.05f, a + Vector3.Up * 0.05f, White);
                s.Tri(a.Lerp(b, 0.08f), a.Lerp(b, 0.92f), (a + b) * 0.5f + Vector3.Down * 0.85f, cloth[k % cloth.Length]);
            }

            return s.Done();
        }

        // ---- Plants ------------------------------------------------------

        /// <summary>
        /// A fuller palm the same size as the plain one: a ringed, curving trunk
        /// and fronds cut into leaflets. Alpha is how much the breeze moves it.
        /// </summary>
        public static Mesh Palm()
        {
            var s = new Shape();
            const float tall = 9.0f;
            Vector3 Trunk(float f) => new Vector3(f * f * 1.5f, f * tall, 0.0f);
            for (int n = 0; n < 9; n++)
            {
                // Each ring flares a little over the one below it.
                float f0 = n / 9.0f, f1 = (n + 1) / 9.0f, r = Mathf.Lerp(0.34f, 0.17f, Mathf.Sqrt(f0)) + (n == 0 ? 0.12f : 0.0f);
                float shade = n % 2 == 0 ? 1.0f : 0.84f;
                s.Tube(Trunk(f0), Trunk(f1), r * 0.92f, r * 1.12f, 6, new Color(0.60f * shade, 0.49f * shade, 0.36f * shade, 0.0f));
            }

            Vector3 crown = Trunk(1.0f);
            for (int k = 0; k < 5; k++) s.Ball(crown + new Vector3(Mathf.Cos(k * 1.26f) * 0.32f, -0.28f, Mathf.Sin(k * 1.26f) * 0.32f), Vector3.One * 0.36f, 6, 4, new Color(0.42f, 0.30f, 0.15f, 0.0f));
            const int fronds = 14;
            for (int k = 0; k < fronds; k++)
            {
                float angle = Mathf.Tau * k / fronds + (k % 2) * 0.17f, lift = k % 3 == 0 ? 2.1f : (k % 3 == 1 ? 1.1f : 0.15f), reach = k % 3 == 0 ? 3.9f : 4.5f;
                Vector3 way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)), side = new Vector3(-way.Z, 0, way.X);
                Vector3 Rib(float f) => crown + way * f * reach + Vector3.Up * (lift * Mathf.Sin(f * Mathf.Pi * 0.62f) - f * f * 2.5f);
                Color leaf = k % 3 == 0 ? new Color(0.42f, 0.62f, 0.22f) : (k % 3 == 1 ? new Color(0.32f, 0.54f, 0.18f) : new Color(0.22f, 0.44f, 0.15f));
                const int leaflets = 7;
                for (int n = 0; n < leaflets; n++)
                {
                    float f0 = 0.08f + n * 0.92f / leaflets, f1 = f0 + 0.80f / leaflets, tip = Mathf.Min(f0 + 0.17f, 1.06f);
                    float wide = 1.25f * Mathf.Sin(Mathf.Pi * Mathf.Lerp(0.18f, 0.93f, n / (leaflets - 1.0f)));
                    foreach (float w in new[] { -1.0f, 1.0f })
                    {
                        Vector3 end = Rib(tip) + side * w * wide + Vector3.Down * wide * 0.55f;
                        s.Tri(Rib(f0), Rib(f1), end, new Color(leaf * (n % 2 == 0 ? 1.0f : 0.90f), f1));
                    }
                }

                for (int n = 0; n < 3; n++) s.Bar(Rib(n / 3.0f), Rib((n + 1) / 3.0f), 0.05f, new Color(0.55f, 0.60f, 0.28f, n / 3.0f));
            }

            return s.Done();
        }

        /// <summary>A bush made of leafy lumps, one unit across like the plain one. Flowering ones carry the copy's colour.</summary>
        public static Mesh Bush(bool flowers)
        {
            var s = new Shape();
            Color[] greens = { Matte(0.24f, 0.42f, 0.16f), Matte(0.32f, 0.50f, 0.20f), Matte(0.20f, 0.36f, 0.14f), Matte(0.38f, 0.54f, 0.22f) };
            for (int k = 0; k < 7; k++)
            {
                float a = k * 2.4f, r = k == 0 ? 0.0f : 0.26f;
                float size = 0.62f - 0.03f * k;
                s.Ball(new Vector3(Mathf.Cos(a) * r, (k % 3) * 0.12f + (k == 0 ? 0.14f : 0.0f), Mathf.Sin(a) * r), new Vector3(size, size * 0.95f, size), 7, 4, greens[k % 4], -1, 1, d => 0.92f + 0.12f * Mathf.Sin(d.X * 9.0f + k) * Mathf.Cos(d.Z * 8.0f));
            }

            for (int k = 0; flowers && k < 26; k++)
            {
                float a = k * 2.4f, y = 0.05f + 0.9f * k / 26.0f, r = Mathf.Sqrt(Mathf.Max(1.0f - y * y * 0.9f, 0.1f)) * 0.47f;
                s.Ball(new Vector3(Mathf.Cos(a) * r, y * 0.52f, Mathf.Sin(a) * r), Vector3.One * 0.13f, 4, 2, Own);
            }

            return s.Done();
        }

        /// <summary>A cypress one unit tall, centred like the plain cone.</summary>
        public static Mesh Cypress()
        {
            var s = new Shape();
            float[] r = { 0.10f, 0.42f, 0.50f, 0.44f, 0.32f, 0.17f, 0.0f }, y = { -0.5f, -0.40f, -0.20f, 0.02f, 0.22f, 0.40f, 0.54f };
            const int around = 9;
            Vector3 P(int k, int i)
            {
                float a = Mathf.Tau * (i % around) / around + k * 0.35f, w = r[k] * (1.0f + 0.16f * Mathf.Sin(i * 2.3f + k * 1.9f));
                return new Vector3(Mathf.Cos(a) * w, y[k] + 0.03f * Mathf.Sin(i * 3.1f + k), Mathf.Sin(a) * w);
            }

            for (int k = 0; k < 6; k++)
            {
                for (int i = 0; i < around; i++) s.Quad(P(k, i), P(k + 1, i), P(k + 1, i + 1), P(k, i + 1), (i + k) % 2 == 0 ? Matte(0.15f, 0.31f, 0.16f) : Matte(0.12f, 0.26f, 0.14f));
            }

            return s.Done();
        }

        /// <summary>A jagged rock, about one unit across.</summary>
        public static Mesh Rock()
        {
            var s = new Shape();
            s.Ball(Vector3.Zero, Vector3.One, 8, 5, Matte(0.72f, 0.64f, 0.52f), -1, 1, d => 0.80f + 0.32f * Mathf.Abs(Mathf.Sin(d.X * 4.1f + d.Y * 2.7f) * Mathf.Cos(d.Z * 3.7f + 1.0f)));
            return s.Done();
        }

        /// <summary>A gull, wings along x. The shader flaps it and flies it in circles.</summary>
        public static Mesh Gull()
        {
            var s = new Shape();
            s.Ball(Vector3.Zero, new Vector3(0.26f, 0.24f, 0.85f), 6, 4, White);
            s.Ball(new Vector3(0, 0.08f, -0.45f), Vector3.One * 0.20f, 5, 3, White);
            s.Tri(new Vector3(-0.04f, 0.08f, -0.52f), new Vector3(0.04f, 0.08f, -0.52f), new Vector3(0, 0.05f, -0.70f), Matte(0.98f, 0.70f, 0.15f));
            Color grey = Matte(0.62f, 0.67f, 0.72f);
            foreach (float x in new[] { -1.0f, 1.0f })
            {
                s.Quad(new Vector3(0, 0.05f, -0.20f), new Vector3(x * 0.75f, 0.10f, -0.32f), new Vector3(x * 0.75f, 0.10f, 0.05f), new Vector3(0, 0.05f, 0.20f), White);
                s.Quad(new Vector3(x * 0.75f, 0.10f, -0.32f), new Vector3(x * 1.35f, 0.08f, -0.10f), new Vector3(x * 1.30f, 0.08f, 0.02f), new Vector3(x * 0.75f, 0.10f, 0.05f), grey);
                s.Tri(new Vector3(x * 1.35f, 0.08f, -0.10f), new Vector3(x * 1.75f, 0.05f, 0.14f), new Vector3(x * 1.30f, 0.08f, 0.02f), Iron);
            }

            s.Tri(new Vector3(0, 0.02f, 0.32f), new Vector3(-0.20f, 0.02f, 0.62f), new Vector3(0.20f, 0.02f, 0.62f), White);
            return s.Done();
        }

        // ---- Under the sea -----------------------------------------------

        public static Mesh Coral(int kind)
        {
            var s = new Shape();
            if (kind == 0)
            {
                // Branching.
                var random = new Random(3);
                void Grow(Vector3 from, Vector3 way, float length, float thick, int left)
                {
                    Vector3 to = from + way * length;
                    s.Tube(from, to, thick, thick * 0.7f, 4, left > 1 ? Own : OwnDark);
                    if (left == 0) { s.Tube(to, to + way * thick, thick * 0.9f, 0.0f, 4, White); return; }
                    for (int k = 0; k < 2; k++)
                    {
                        var turn = new Vector3((float)random.NextDouble() - 0.5f, 0.35f, (float)random.NextDouble() - 0.5f) * 1.5f;
                        Grow(to, (way + turn).Normalized(), length * 0.74f, thick * 0.7f, left - 1);
                    }
                }

                for (int k = 0; k < 4; k++) Grow(Vector3.Zero, new Vector3(Mathf.Cos(k * 1.6f) * 0.5f, 0.9f, Mathf.Sin(k * 1.6f) * 0.5f).Normalized(), 0.75f, 0.13f, 3);
            }
            else if (kind == 1)
            {
                // Stacked plates.
                for (int k = 0; k < 4; k++)
                {
                    var c = new Vector3(Mathf.Cos(k * 2.2f) * 0.35f, 0.5f + k * 0.42f, Mathf.Sin(k * 2.2f) * 0.35f);
                    float r = 1.35f - k * 0.22f;
                    s.Tube(c, c + Vector3.Up * 0.10f, r * 0.9f, r, 11, k % 2 == 0 ? Own : OwnDark, true);
                    s.Tube(new Vector3(c.X * 0.4f, 0, c.Z * 0.4f), c, 0.20f, 0.14f, 5, OwnDark);
                }
            }
            else
            {
                // Brain coral and tube sponges.
                s.Ball(new Vector3(0, 0.35f, 0), new Vector3(1.9f, 1.5f, 1.9f), 12, 7, Own, -0.3f, 1, d => 0.96f + 0.05f * Mathf.Sin(d.X * 20.0f + Mathf.Sin(d.Z * 14.0f) * 2.0f));
                for (int k = 0; k < 5; k++)
                {
                    var c = new Vector3(1.2f + Mathf.Cos(k * 1.3f) * 0.3f, 0, 0.4f + Mathf.Sin(k * 1.3f) * 0.3f);
                    s.Tube(c, c + Vector3.Up * (0.9f + 0.3f * (k % 3)), 0.15f, 0.21f, 7, Matte(0.96f, 0.76f, 0.30f));
                }
            }

            return s.Done();
        }

        /// <summary>A tall strand of kelp. Its shader sways it more the higher up.</summary>
        public static Mesh Kelp()
        {
            var s = new Shape();
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2.1f, tall = 8.0f + k * 1.5f;
                Vector3 P(float f) => new Vector3(Mathf.Cos(a) * 0.35f + Mathf.Sin(f * 5.0f + k) * 0.25f, f * tall, Mathf.Sin(a) * 0.35f + Mathf.Cos(f * 4.0f + k) * 0.25f);
                for (int n = 0; n < 11; n++)
                {
                    float f0 = n / 11.0f, f1 = (n + 1) / 11.0f;
                    s.Bar(P(f0), P(f1), 0.07f, Matte(0.30f, 0.42f, 0.14f));
                    var way = new Vector3(Mathf.Cos(n * 2.0f + k), 0.45f, Mathf.Sin(n * 2.0f + k));
                    var side = new Vector3(-way.Z, 0, way.X) * 0.16f;
                    Vector3 p = P(f1);
                    s.Quad(p, p + way * 0.55f + side, p + way * 1.25f, p + way * 0.55f - side, n % 2 == 0 ? Matte(0.36f, 0.52f, 0.16f) : Matte(0.28f, 0.44f, 0.16f));
                }
            }

            return s.Done();
        }

        /// <summary>Larger animals for outside the glass: 0 a turtle, 1 a ray, 2 a shark. Heads toward -z.</summary>
        public static Mesh SeaAnimal(int kind)
        {
            var s = new Shape();
            if (kind == 0)
            {
                Color shell = Matte(0.45f, 0.36f, 0.18f), skin = Matte(0.42f, 0.58f, 0.32f);
                s.Ball(Vector3.Zero, new Vector3(1.5f, 0.9f, 1.9f), 9, 5, shell, -0.15f, 1);
                s.Ball(Vector3.Zero, new Vector3(1.4f, 0.4f, 1.8f), 9, 3, Matte(0.85f, 0.78f, 0.52f), -1, 0);
                s.Ball(new Vector3(0, 0.05f, -1.2f), new Vector3(0.42f, 0.38f, 0.55f), 7, 4, skin);
                foreach (float x in new[] { -1.0f, 1.0f })
                {
                    s.Quad(new Vector3(x * 0.55f, 0, -0.7f), new Vector3(x * 1.6f, 0.15f, -0.65f), new Vector3(x * 1.75f, 0.12f, -0.15f), new Vector3(x * 0.6f, 0, -0.25f), skin);
                    s.Quad(new Vector3(x * 0.45f, 0, 0.7f), new Vector3(x * 0.95f, 0, 1.05f), new Vector3(x * 0.80f, 0, 1.3f), new Vector3(x * 0.3f, 0, 0.9f), skin);
                }
            }
            else if (kind == 1)
            {
                Color top = Matte(0.20f, 0.28f, 0.40f), edge = Matte(0.30f, 0.40f, 0.52f);
                foreach (float x in new[] { -1.0f, 1.0f })
                {
                    s.Quad(new Vector3(0, 0.22f, -1.1f), new Vector3(x * 1.1f, 0.10f, -0.9f), new Vector3(x * 1.0f, 0.08f, 0.8f), new Vector3(0, 0.22f, 1.1f), top);
                    s.Quad(new Vector3(x * 1.1f, 0.10f, -0.9f), new Vector3(x * 2.7f, 0.0f, 0.1f), new Vector3(x * 2.4f, 0.0f, 0.35f), new Vector3(x * 1.0f, 0.08f, 0.8f), edge);
                    s.Tri(new Vector3(x * 0.25f, 0.1f, -1.05f), new Vector3(x * 0.55f, 0.1f, -0.98f), new Vector3(x * 0.42f, 0.0f, -1.6f), edge);
                }

                s.Tube(new Vector3(0, 0.15f, 1.0f), new Vector3(0, 0.1f, 3.4f), 0.07f, 0.02f, 4, top);
            }
            else
            {
                Color back = Matte(0.40f, 0.48f, 0.56f), belly = Matte(0.86f, 0.89f, 0.90f);
                s.Ball(Vector3.Zero, new Vector3(1.0f, 1.1f, 5.2f), 9, 7, back, -0.2f, 1);
                s.Ball(Vector3.Zero, new Vector3(1.0f, 1.0f, 5.2f), 9, 5, belly, -1, -0.2f);
                s.Tri(new Vector3(0, 0.45f, -0.6f), new Vector3(0, 0.45f, 0.5f), new Vector3(0, 1.35f, 0.55f), back);
                s.Tri(new Vector3(0, 0.0f, 2.2f), new Vector3(0, 1.35f, 3.4f), new Vector3(0, 0.1f, 2.8f), back);
                s.Tri(new Vector3(0, 0.0f, 2.2f), new Vector3(0, -0.7f, 3.0f), new Vector3(0, 0.1f, 2.8f), back);
                foreach (float x in new[] { -1.0f, 1.0f }) s.Tri(new Vector3(x * 0.35f, -0.15f, -0.9f), new Vector3(x * 0.4f, -0.15f, 0.0f), new Vector3(x * 1.5f, -0.45f, 0.35f), back);
            }

            return s.Done();
        }

        /// <summary>An old wooden wreck on the sea bed, 26 m long, broken in the middle.</summary>
        public static Mesh Wreck()
        {
            var s = new Shape();
            Color plank = Matte(0.72f, 0.56f, 0.38f), dark = Matte(0.52f, 0.40f, 0.28f), weed = Matte(0.36f, 0.62f, 0.36f);
            for (int part = 0; part < 2; part++)
            {
                s.At = new Transform3D(Basis.FromEuler(new Vector3(part == 0 ? 0.08f : -0.14f, part == 0 ? 0.0f : 0.22f, part == 0 ? 0.30f : 0.42f)), new Vector3(part * 1.8f, 0, part == 0 ? -7.5f : 7.5f));
                float bow = part == 0 ? 1.0f : 0.0f;
                Vector3 P(int n, int k, float side)
                {
                    float t = n / 7.0f, half = Mathf.Lerp(3.3f, 0.2f, bow * Mathf.Pow(t, 2.2f)) * (part == 1 ? Mathf.Lerp(1.0f, 0.8f, t) : 1.0f), v = k / 4.0f;
                    return new Vector3(side * half * Mathf.Sin(v * Mathf.Pi * 0.5f), v * v * 4.6f + bow * t * t * 1.4f, (part == 0 ? -1.0f : 1.0f) * t * 11.0f);
                }

                for (int n = 0; n < 7; n++)
                {
                    foreach (float side in new[] { -1.0f, 1.0f })
                    {
                        for (int k = 0; k < 4; k++)
                        {
                            if ((n * 7 + k * 3 + (side > 0 ? 2 : 0)) % 9 == 0) continue; // missing planks
                            s.Quad(P(n, k, side), P(n + 1, k, side), P(n + 1, k + 1, side), P(n, k + 1, side), (n + k) % 4 == 0 ? weed : ((n + k) % 2 == 0 ? plank : dark));
                        }

                        for (int k = 0; k < 4; k++) s.Bar(P(n, k, side) * 0.97f, P(n, k + 1, side) * 0.97f, 0.26f, dark);
                        s.Bar(P(n, 4, side), P(n + 1, 4, side), 0.30f, dark);
                    }

                    if (n % 2 == 0) s.Bar(P(n, 3, -1), P(n, 3, 1), 0.28f, plank);
                }

                s.Tube(new Vector3(0, 0.5f, part == 0 ? -4.0f : 4.0f), new Vector3(part == 0 ? 1.5f : -5.5f, part == 0 ? 10.5f : 6.5f, part == 0 ? -4.6f : 6.0f), 0.32f, 0.20f, 7, plank, true);
            }

            s.At = Transform3D.Identity;
            return s.Done();
        }

        /// <summary>A whale's tail, 11 m tall, for the front of the aquarium.</summary>
        public static Mesh WhaleTail()
        {
            var s = new Shape();
            Color skin = Shape.Of(new Color(0.10f, 0.34f, 0.52f), Shape.Gloss), pale = Shape.Of(new Color(0.30f, 0.62f, 0.76f), Shape.Gloss);
            Vector3 low = new Vector3(0, 0, 0);
            for (int k = 0; k < 6; k++)
            {
                float f0 = k / 6.0f, f1 = (k + 1) / 6.0f;
                Vector3 a = new Vector3(0, f0 * 8.0f, Mathf.Sin(f0 * 2.4f) * 1.6f), b = new Vector3(0, f1 * 8.0f, Mathf.Sin(f1 * 2.4f) * 1.6f);
                s.Tube(low + a, low + b, Mathf.Lerp(2.0f, 0.55f, f0), Mathf.Lerp(2.0f, 0.55f, f1), 10, k % 2 == 0 ? skin : pale);
            }

            Vector3 root = new Vector3(0, 7.7f, 1.0f);
            foreach (float x in new[] { -1.0f, 1.0f })
            {
                Vector3 a = root + new Vector3(x * 2.6f, 2.0f, 0.5f), tip = root + new Vector3(x * 5.4f, 2.9f, 1.9f), notch = root + new Vector3(0, 1.7f, 0.5f), under = root + new Vector3(x * 2.4f, 0.6f, 0.4f);
                foreach (float z in new[] { -0.22f, 0.22f })
                {
                    var o = new Vector3(0, 0, z);
                    s.Quad(root + o, under + o, a + o * 0.6f, notch + o, skin);
                    s.Tri(under + o, tip, a + o * 0.6f, pale);
                }
            }

            return s.Done();
        }

        /// <summary>Iron and glass for the lighthouse top, its gallery rail, a door and windows up the shaft. Heights match the plain tower: lamp is the top of the shaft.</summary>
        public static Mesh LighthouseDetail(float lamp)
        {
            var s = new Shape();
            var ring = new Vector3[19];
            foreach (float r in new[] { 4.1f })
            {
                for (int k = 0; k <= 18; k++) ring[k] = new Vector3(Mathf.Cos(Mathf.Tau * k / 18.0f) * r, lamp + 0.75f, Mathf.Sin(Mathf.Tau * k / 18.0f) * r);
                s.Rail(ring, 1.2f, 0.08f, Iron, 2);
            }

            for (int k = 0; k < 12; k++)
            {
                float a = Mathf.Tau * k / 12.0f, b = Mathf.Tau * (k + 1) / 12.0f;
                Vector3 P(float t, float r, float y) => new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r);
                s.Bar(P(a, 2.15f, lamp + 0.7f), P(a, 2.15f, lamp + 4.4f), 0.12f, Iron);
                s.Bar(P(a, 2.15f, lamp + 2.6f), P(b, 2.15f, lamp + 2.6f), 0.08f, Iron);
                s.Quad(P(a, 3.9f, lamp + 0.1f), P(b, 3.9f, lamp + 0.1f), P(b, 2.9f, lamp - 1.3f), P(a, 2.9f, lamp - 1.3f), White); // the flare under the gallery
            }

            s.Tube(new Vector3(0, lamp + 7.4f, 0), new Vector3(0, lamp + 9.4f, 0), 0.08f, 0.04f, 5, Iron);
            s.Ball(new Vector3(0, lamp + 7.6f, 0), Vector3.One * 0.8f, 8, 5, Iron);
            for (int k = 0; k < 5; k++)
            {
                float up = 5.5f + k * 5.8f, wide = Mathf.Lerp(4.5f, 2.8f, (up - 3.4f) / (lamp - 3.4f)) + 0.05f, a = k * 1.35f;
                s.At = new Transform3D(new Basis(Vector3.Up, a), Vector3.Zero);
                s.Box(0, up + 2.0f, wide, 1.2f, 2.0f, 0.35f, White);
                s.Box(0, up + 2.0f, wide + 0.12f, 0.8f, 1.5f, 0.2f, Glass);
            }

            foreach (float turn in new[] { 0.6f, 3.7f })
            {
                s.At = new Transform3D(new Basis(Vector3.Up, turn), Vector3.Zero);
                s.Box(0, 4.7f, 4.4f, 1.9f, 2.7f, 0.6f, White);
                s.Box(0, 4.5f, 4.65f, 1.2f, 2.3f, 0.2f, Matte(0.10f, 0.36f, 0.52f));
                for (int k = 0; k < 6; k++) s.Box(0, 3.2f - k * 0.55f, 5.4f + k * 0.55f, 2.4f, 0.55f, 0.8f, Stone);
            }

            s.At = Transform3D.Identity;
            return s.Done();
        }
    }
}
