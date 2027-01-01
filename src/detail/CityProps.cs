using Godot;
using System;

namespace HoverRacer
{
    /// <summary>
    /// The small things of Midnight Skyway. Pieces that go on a wall have the
    /// wall at z = 0 and stick out toward +z; the rest stand on y = 0. Lights
    /// here are never amber, red or mint, which mean something on the road.
    /// </summary>
    public static class CityProps
    {
        private static Color Matte(float r, float g, float b) { return Shape.Of(new Color(r, g, b), Shape.Matte); }

        private static readonly Color Steel = Matte(0.46f, 0.46f, 0.58f);
        private static readonly Color Dark = Matte(0.24f, 0.24f, 0.34f);
        private static readonly Color Pale = Matte(0.70f, 0.68f, 0.82f);
        private static readonly Color Gloss = Shape.Of(new Color(0.30f, 0.30f, 0.42f), Shape.Gloss);
        private static readonly Color Glass = Shape.Of(new Color(0.06f, 0.07f, 0.14f), Shape.Glass);
        private static readonly Color Own = Shape.Of(Colors.White, Shape.MatteTint);
        private static readonly Color OwnGloss = Shape.Of(Colors.White, Shape.GlossTint);
        private static readonly Color Lit = Shape.Of(Colors.White, Shape.LightTint);
        private static readonly Color Warm = Shape.Of(new Color(1.0f, 0.86f, 0.70f), Shape.Light);
        private static readonly Color Cool = Shape.Of(new Color(0.72f, 0.88f, 1.0f), Shape.Light);
        private static readonly Color Pink = Shape.Of(new Color(1.0f, 0.22f, 0.62f), Shape.Light);

        /// <summary>A plain unit box; scale it for ledges, fins and parapets.</summary>
        public static Mesh Trim() { var s = new Shape(); s.Box(0, 0, 0, 1, 1, 1, Own); return s.Done(); }

        /// <summary>A unit box of light.</summary>
        public static Mesh Glow() { var s = new Shape(); s.Box(0, 0, 0, 1, 1, 1, Lit); return s.Done(); }

        // ---- On the roofs ------------------------------------------------

        /// <summary>Fans, ducts and a stair house, about 9 by 7 m.</summary>
        public static Mesh RoofPlant()
        {
            var s = new Shape();
            s.Box(-2.6f, 1.6f, 0, 3.2f, 3.2f, 4.2f, Dark);
            s.Box(-2.6f, 3.3f, 0, 3.6f, 0.2f, 4.6f, Steel);
            s.Box(-0.97f, 1.2f, 0.8f, 0.08f, 2.1f, 1.0f, Warm);
            foreach (float z in new[] { -1.9f, 0.1f, 2.1f })
            {
                s.Box(2.4f, 0.85f, z, 2.6f, 1.3f, 1.7f, Steel);
                s.Tube(new Vector3(2.4f, 1.5f, z), new Vector3(2.4f, 1.75f, z), 0.72f, 0.72f, 10, Dark, true);
                for (int k = 0; k < 3; k++) s.Box(1.08f, 0.55f + k * 0.32f, z, 0.05f, 0.12f, 1.4f, Dark);
            }

            s.Tube(new Vector3(-1.0f, 0.5f, -2.6f), new Vector3(3.8f, 0.5f, -3.3f), 0.32f, 0.32f, 7, Pale);
            s.Tube(new Vector3(3.8f, 0.5f, -3.3f), new Vector3(3.8f, 2.2f, -3.3f), 0.32f, 0.32f, 7, Pale, true);
            return s.Done();
        }

        /// <summary>A round water tank on legs.</summary>
        public static Mesh Tank()
        {
            var s = new Shape();
            foreach (float x in new[] { -1.1f, 1.1f }) foreach (float z in new[] { -1.1f, 1.1f }) s.Bar(new Vector3(x, 0, z), new Vector3(x * 0.85f, 2.6f, z * 0.85f), 0.18f, Dark);
            for (int k = 0; k < 4; k++) s.Bar(new Vector3(k < 2 ? -1.1f : 1.1f, 0, -1.1f), new Vector3(k % 2 == 0 ? -0.95f : 0.95f, 2.4f, 1.0f), 0.07f, Dark);
            s.Tube(new Vector3(0, 2.6f, 0), new Vector3(0, 5.4f, 0), 1.6f, 1.6f, 14, Own, true);
            foreach (float y in new[] { 3.2f, 4.7f }) s.Tube(new Vector3(0, y, 0), new Vector3(0, y + 0.14f, 0), 1.66f, 1.66f, 14, Dark);
            s.Tube(new Vector3(0, 5.4f, 0), new Vector3(0, 6.5f, 0), 1.75f, 0.1f, 14, Steel);
            return s.Done();
        }

        /// <summary>A lattice mast 16 m tall with dishes and a blinking lamp.</summary>
        public static Mesh Mast()
        {
            var s = new Shape();
            Vector3 P(int k, float y) => new Vector3(Mathf.Cos(k * 2.094f), 0, Mathf.Sin(k * 2.094f)) * Mathf.Lerp(0.9f, 0.12f, y / 14.0f) + Vector3.Up * y;
            for (int k = 0; k < 3; k++)
            {
                s.Bar(P(k, 0), P(k, 14), 0.12f, Steel);
                for (int n = 0; n < 7; n++)
                {
                    s.Bar(P(k, n * 2), P(k + 1, n * 2 + 2), 0.06f, Steel);
                    s.Bar(P(k, n * 2 + 2), P(k + 1, n * 2 + 2), 0.06f, Steel);
                }
            }

            s.Bar(new Vector3(0, 14, 0), new Vector3(0, 17.5f, 0), 0.08f, Pale);
            s.Ball(new Vector3(0, 17.6f, 0), Vector3.One * 0.55f, 6, 4, Lit);
            s.Ball(new Vector3(0, 9.0f, 0), Vector3.One * 0.45f, 6, 4, Lit);
            for (int k = 0; k < 2; k++)
            {
                var c = new Vector3(k == 0 ? 0.7f : -0.6f, 6.0f + k * 4.0f, 0.4f);
                s.Tube(c, c + new Vector3(k == 0 ? 0.35f : -0.35f, 0, 0.25f), 0.15f, 0.75f, 10, Pale, true);
            }

            return s.Done();
        }

        /// <summary>A landing pad ringed with lights, 13 m across.</summary>
        public static Mesh LandingPad()
        {
            var s = new Shape();
            s.Tube(new Vector3(0, 0, 0), new Vector3(0, 1.4f, 0), 3.0f, 6.3f, 18, Dark);
            s.Tube(new Vector3(0, 1.4f, 0), new Vector3(0, 1.7f, 0), 6.5f, 6.5f, 18, Steel, true);
            for (int k = 0; k < 18; k++)
            {
                float a0 = Mathf.Tau * k / 18.0f, a1 = Mathf.Tau * (k + 0.55f) / 18.0f;
                Vector3 P(float a, float r) => new Vector3(Mathf.Cos(a) * r, 1.73f, Mathf.Sin(a) * r);
                s.Quad(P(a0, 5.8f), P(a0, 6.3f), P(a1, 6.3f), P(a1, 5.8f), Lit);
                if (k % 3 == 0) s.Quad(P(a0, 3.2f), P(a0, 3.6f), P(a1, 3.6f), P(a1, 3.2f), Pale);
            }

            foreach (float x in new[] { -1.0f, 1.0f }) s.Box(x, 1.73f, 0, 0.35f, 0.05f, 2.8f, Pale);
            s.Box(0, 1.73f, 0, 1.7f, 0.05f, 0.35f, Pale);
            return s.Done();
        }

        /// <summary>Two rows of solar panels.</summary>
        public static Mesh Solar()
        {
            var s = new Shape();
            for (int row = 0; row < 2; row++)
            {
                for (int k = 0; k < 4; k++)
                {
                    float x = -3.3f + k * 2.2f, z = -1.5f + row * 3.0f;
                    s.Quad(new Vector3(x - 1.0f, 0.5f, z + 0.9f), new Vector3(x + 1.0f, 0.5f, z + 0.9f), new Vector3(x + 1.0f, 1.5f, z - 0.6f), new Vector3(x - 1.0f, 1.5f, z - 0.6f), Glass);
                    s.Bar(new Vector3(x, 0, z - 0.5f), new Vector3(x, 1.45f, z - 0.5f), 0.08f, Steel);
                    s.Bar(new Vector3(x - 1.0f, 0.5f, z + 0.9f), new Vector3(x + 1.0f, 0.5f, z + 0.9f), 0.06f, Pale);
                    s.Bar(new Vector3(x - 1.0f, 1.5f, z - 0.6f), new Vector3(x + 1.0f, 1.5f, z - 0.6f), 0.06f, Pale);
                }
            }

            return s.Done();
        }

        /// <summary>A roof garden with small trees, benches and strings of lamps, 9 by 6 m.</summary>
        public static Mesh Garden()
        {
            var s = new Shape();
            Color[] leaves = { Matte(0.22f, 0.44f, 0.42f), Matte(0.30f, 0.36f, 0.56f), Matte(0.50f, 0.28f, 0.52f) };
            for (int k = 0; k < 4; k++)
            {
                float x = -3.6f + k * 2.4f, z = k % 2 == 0 ? -1.8f : 1.8f;
                s.Box(x, 0.35f, z, 1.8f, 0.7f, 1.6f, Dark);
                s.Tube(new Vector3(x, 0.7f, z), new Vector3(x + 0.1f, 2.2f, z), 0.12f, 0.08f, 5, Steel);
                for (int n = 0; n < 3; n++) s.Ball(new Vector3(x + Mathf.Cos(n * 2.1f) * 0.5f, 2.6f + n * 0.3f, z + Mathf.Sin(n * 2.1f) * 0.5f), new Vector3(1.6f, 1.3f, 1.6f), 7, 4, leaves[(k + n) % 3]);
            }

            foreach (float z in new[] { -2.9f, 2.9f })
            {
                foreach (float x in new[] { -4.5f, 4.5f }) s.Bar(new Vector3(x, 0, z), new Vector3(x, 3.6f, z), 0.08f, Steel);
                for (int k = 0; k < 12; k++)
                {
                    float f = (k + 0.5f) / 12.0f;
                    s.Ball(new Vector3(-4.5f + 9.0f * f, 3.5f - 2.4f * f * (1.0f - f), z * (1.0f - 0.0f)), Vector3.One * 0.24f, 5, 3, k % 3 == 0 ? Pink : Warm);
                }
            }

            s.Box(0, 0.45f, 0, 2.4f, 0.12f, 0.6f, Pale);
            return s.Done();
        }

        /// <summary>A dome of glass with light in it.</summary>
        public static Mesh Skylight()
        {
            var s = new Shape();
            s.Tube(new Vector3(0, 0, 0), new Vector3(0, 0.6f, 0), 2.4f, 2.4f, 12, Dark);
            s.Ball(new Vector3(0, 0.6f, 0), new Vector3(4.6f, 3.2f, 4.6f), 12, 5, Lit, 0, 1);
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.Tau / 6.0f;
                for (int n = 0; n < 4; n++)
                {
                    float b0 = n * Mathf.Pi / 8.0f, b1 = (n + 1) * Mathf.Pi / 8.0f;
                    s.Bar(new Vector3(Mathf.Cos(a) * Mathf.Cos(b0) * 2.36f, 0.6f + Mathf.Sin(b0) * 1.66f, Mathf.Sin(a) * Mathf.Cos(b0) * 2.36f), new Vector3(Mathf.Cos(a) * Mathf.Cos(b1) * 2.36f, 0.6f + Mathf.Sin(b1) * 1.66f, Mathf.Sin(a) * Mathf.Cos(b1) * 2.36f), 0.13f, Dark);
                }
            }

            return s.Done();
        }

        // ---- On the walls ------------------------------------------------

        public static Mesh Cooler()
        {
            var s = new Shape();
            s.Box(0, 0, 0.35f, 1.1f, 0.8f, 0.5f, Steel);
            s.Tube(new Vector3(-0.15f, 0, 0.6f), new Vector3(-0.15f, 0, 0.63f), 0.30f, 0.30f, 9, Dark, true);
            s.Box(0, -0.48f, 0.3f, 1.0f, 0.06f, 0.6f, Dark);
            s.Tube(new Vector3(0.45f, -0.4f, 0.1f), new Vector3(0.45f, -2.4f, 0.1f), 0.05f, 0.05f, 4, Dark);
            return s.Done();
        }

        /// <summary>Three floors of fire escape, 3.3 m a floor.</summary>
        public static Mesh FireEscape()
        {
            var s = new Shape();
            for (int n = 0; n < 3; n++)
            {
                float y = n * 3.3f;
                s.Box(0, y, 0.75f, 4.6f, 0.10f, 1.5f, Steel);
                if (n == 1) s.Box(0, y + 2.5f, 0.12f, 0.5f, 0.16f, 0.2f, Warm);
                s.Bar(new Vector3(-2.3f, y + 1.0f, 1.5f), new Vector3(2.3f, y + 1.0f, 1.5f), 0.07f, Steel);
                s.Bar(new Vector3(-2.3f, y + 0.5f, 1.5f), new Vector3(2.3f, y + 0.5f, 1.5f), 0.04f, Steel);
                for (int k = 0; k <= 4; k++) s.Bar(new Vector3(-2.3f + k * 1.15f, y, 1.5f), new Vector3(-2.3f + k * 1.15f, y + 1.0f, 1.5f), 0.05f, Steel);
                foreach (float x in new[] { -2.3f, 2.3f }) s.Bar(new Vector3(x, y + 1.0f, 0), new Vector3(x, y + 1.0f, 1.5f), 0.06f, Steel);
                if (n == 2) continue;
                float a = n % 2 == 0 ? -1.7f : 1.7f;
                foreach (float z in new[] { 0.5f, 1.2f }) s.Bar(new Vector3(a, y, z), new Vector3(-a, y + 3.3f, z), 0.09f, Steel);
                for (int k = 1; k < 9; k++) s.Box(Mathf.Lerp(a, -a, k / 9.0f), y + 3.3f * k / 9.0f, 0.85f, 0.34f, 0.04f, 0.7f, Dark);
            }

            return s.Done();
        }

        /// <summary>A sloping awning 4 m wide over a shop, with a lit edge in the copy's colour.</summary>
        public static Mesh Awning()
        {
            var s = new Shape();
            for (int k = 0; k < 6; k++)
            {
                float x0 = -2.0f + k * 4.0f / 6.0f, x1 = x0 + 4.0f / 6.0f;
                s.Quad(new Vector3(x0, 0.6f, 0), new Vector3(x1, 0.6f, 0), new Vector3(x1, 0, 1.6f), new Vector3(x0, 0, 1.6f), k % 2 == 0 ? Own : Dark);
            }

            s.Box(0, -0.06f, 1.6f, 4.0f, 0.12f, 0.08f, Lit);
            return s.Done();
        }

        /// <summary>A sign box hung out from the wall on a bracket, about 1.3 by 3 m, in the copy's colour.</summary>
        public static Mesh HangingSign()
        {
            var s = new Shape();
            s.Bar(new Vector3(0, 1.8f, 0), new Vector3(0, 1.8f, 1.9f), 0.08f, Steel);
            s.Box(0, 0, 1.1f, 0.34f, 3.0f, 1.3f, Dark);
            foreach (float x in new[] { -0.19f, 0.19f })
            {
                foreach (float y in new[] { -1.42f, 1.42f }) s.Box(x, y, 1.1f, 0.04f, 0.10f, 1.3f, Lit);
                foreach (float z in new[] { 0.5f, 1.7f }) s.Box(x, 0, z, 0.04f, 2.9f, 0.10f, Lit);
                // Made-up marks, one to a panel.
                for (int k = 0; k < 3; k++)
                {
                    float y = 0.9f - k * 0.9f;
                    s.Box(x, y + 0.2f, 1.1f, 0.05f, 0.10f, 0.70f, Lit);
                    s.Box(x, y - 0.05f, k == 1 ? 0.88f : 1.1f, 0.05f, 0.55f, 0.10f, Lit);
                    s.Box(x, y - 0.25f, k == 2 ? 1.0f : 1.22f, 0.05f, 0.10f, 0.46f, Lit);
                    if (k == 0) s.Box(x, y - 0.05f, 1.42f, 0.05f, 0.28f, 0.10f, Lit);
                }
            }

            return s.Done();
        }

        /// <summary>The frame, struts and lamps of a screen one unit square; the picture itself is ScreenPicture.</summary>
        public static Mesh ScreenPicture()
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            foreach ((float x, float y) in new[] { (-0.5f, -0.5f), (0.5f, 0.5f), (0.5f, -0.5f), (-0.5f, -0.5f), (-0.5f, 0.5f), (0.5f, 0.5f) })
            {
                st.SetUV(new Vector2(x + 0.5f, 0.5f - y));
                st.SetNormal(Vector3.Back);
                st.AddVertex(new Vector3(x, y, 0));
            }

            return st.Commit();
        }

        // ---- In the street -----------------------------------------------

        /// <summary>A slim lamp post leaning out over the pavement toward +z, with a lit strip.</summary>
        public static Mesh Lamp()
        {
            var s = new Shape();
            s.Tube(new Vector3(0, 0, 0), new Vector3(0, 6.0f, 0), 0.12f, 0.07f, 6, Steel);
            s.Tube(new Vector3(0, 6.0f, 0), new Vector3(0, 6.6f, 1.3f), 0.07f, 0.05f, 6, Steel);
            s.Box(0, 6.62f, 1.7f, 0.22f, 0.08f, 1.1f, Steel);
            s.Box(0, 6.55f, 1.7f, 0.16f, 0.06f, 1.0f, Cool);
            s.Box(0.0f, 2.6f, 0.13f, 0.10f, 1.8f, 0.05f, Lit);
            return s.Done();
        }

        public static Mesh Vending()
        {
            var s = new Shape();
            s.Box(0, 1.0f, 0.4f, 1.1f, 2.0f, 0.8f, Own);
            s.Box(-0.12f, 1.25f, 0.81f, 0.70f, 1.2f, 0.03f, Cool);
            for (int r = 0; r < 3; r++) for (int k = 0; k < 4; k++) s.Box(-0.38f + k * 0.17f, 0.85f + r * 0.40f, 0.84f, 0.09f, 0.24f, 0.03f, (r + k) % 3 == 0 ? Pink : (k % 2 == 0 ? Dark : Pale));
            s.Box(0.40f, 1.2f, 0.82f, 0.16f, 0.5f, 0.03f, Lit);
            s.Box(-0.1f, 0.35f, 0.82f, 0.7f, 0.25f, 0.03f, Dark);
            return s.Done();
        }

        /// <summary>A noodle cart: lit counter, steaming pots and lanterns.</summary>
        public static Mesh FoodCart()
        {
            var s = new Shape();
            s.Box(0, 0.55f, 0, 2.6f, 1.1f, 1.0f, Own);
            s.Box(0, 1.13f, 0.1f, 2.8f, 0.08f, 1.3f, Pale);
            foreach (float x in new[] { -1.25f, 1.25f }) foreach (float z in new[] { -0.45f, 0.55f }) s.Bar(new Vector3(x, 1.1f, z), new Vector3(x, 2.5f, z), 0.07f, Steel);
            s.Frustum(new Vector3(0, 2.5f, 0.05f), 3.2f, 1.9f, 2.4f, 0.4f, 0.55f, Vector3.Zero, Own);
            s.Box(0, 2.42f, 0.05f, 2.5f, 0.06f, 0.9f, Warm);
            for (int k = 0; k < 3; k++) s.Tube(new Vector3(-0.8f + k * 0.8f, 1.17f, -0.1f), new Vector3(-0.8f + k * 0.8f, 1.45f, -0.1f), 0.26f, 0.28f, 9, Pale, true);
            for (int k = 0; k < 4; k++) s.Ball(new Vector3(-1.2f + k * 0.8f, 2.1f, 0.95f), new Vector3(0.32f, 0.42f, 0.32f), 7, 4, Lit);
            foreach (float x in new[] { -0.7f, 0.7f }) s.Tube(new Vector3(x, 0, 1.3f), new Vector3(x, 0.65f, 1.3f), 0.20f, 0.24f, 7, Dark, true);
            return s.Done();
        }

        /// <summary>A planter with a small glowing-edged tree.</summary>
        public static Mesh Planter()
        {
            var s = new Shape();
            s.Frustum(new Vector3(0, 0, 0), 1.0f, 1.0f, 1.3f, 1.3f, 0.7f, Vector3.Zero, Dark);
            s.Box(0, 0.08f, 0, 1.12f, 0.08f, 1.12f, Lit);
            s.Tube(new Vector3(0, 0.6f, 0), new Vector3(0.05f, 2.0f, 0), 0.08f, 0.06f, 5, Steel);
            for (int n = 0; n < 4; n++) s.Ball(new Vector3(Mathf.Cos(n * 1.7f) * 0.35f, 2.2f + n * 0.25f, Mathf.Sin(n * 1.7f) * 0.35f), new Vector3(1.0f, 0.8f, 1.0f), 6, 4, n % 2 == 0 ? Matte(0.24f, 0.46f, 0.46f) : Matte(0.46f, 0.30f, 0.56f));
            return s.Done();
        }

        /// <summary>Someone in a coat, some with a lit umbrella.</summary>
        public static Mesh Person(bool umbrella, int tier = 0)
        {
            if (tier > 0)
            {
                var style = umbrella ? Spectators.Outfit.Umbrella : Spectators.Outfit.Coat;
                return Spectators.Make(tier, style, Own, Dark, Matte(0.72f, 0.56f, 0.50f), Dark, Lit);
            }

            var s = new Shape();
            foreach (float x in new[] { -0.10f, 0.10f }) s.Tube(new Vector3(x, 0, 0), new Vector3(x, 0.7f, 0), 0.07f, 0.09f, 5, Dark);
            s.Frustum(new Vector3(0, 0.55f, 0), 0.50f, 0.34f, 0.44f, 0.26f, 0.90f, Vector3.Zero, Own);
            s.Ball(new Vector3(0, 1.64f, 0), new Vector3(0.24f, 0.28f, 0.25f), 6, 4, Matte(0.72f, 0.56f, 0.50f));
            s.Ball(new Vector3(0, 1.69f, 0.03f), new Vector3(0.28f, 0.27f, 0.29f), 6, 3, Dark, 0, 1);
            s.Box(-0.17f, 1.1f, -0.16f, 0.04f, 0.6f, 0.03f, Lit);
            if (!umbrella) return s.Done();
            s.Bar(new Vector3(0.25f, 1.0f, -0.1f), new Vector3(0.2f, 2.3f, -0.05f), 0.04f, Steel);
            for (int k = 0; k < 8; k++)
            {
                float a0 = k * Mathf.Tau / 8.0f, a1 = (k + 1) * Mathf.Tau / 8.0f;
                Vector3 c = new Vector3(0.2f, 2.32f, -0.05f), r0 = c + new Vector3(Mathf.Cos(a0) * 0.75f, -0.28f, Mathf.Sin(a0) * 0.75f), r1 = c + new Vector3(Mathf.Cos(a1) * 0.75f, -0.28f, Mathf.Sin(a1) * 0.75f);
                s.Tri(c, r0, r1, k % 2 == 0 ? OwnGloss : Gloss);
                s.Bar(r0, r1, 0.03f, Lit);
            }

            return s.Done();
        }

        /// <summary>A line of paper lanterns one unit long along x, sagging. Scale x to the span.</summary>
        public static Mesh Lanterns(float span)
        {
            var s = new Shape();
            const int n = 11;
            Vector3 P(float f) => new Vector3(f - 0.5f, -1.6f * 4.0f * f * (1.0f - f), 0);
            for (int k = 0; k < n; k++)
            {
                s.Quad(P(k / (float)n), P((k + 1) / (float)n), P((k + 1) / (float)n) + Vector3.Up * 0.06f, P(k / (float)n) + Vector3.Up * 0.06f, Dark);
                if (k > 0) s.Ball(P(k / (float)n) + Vector3.Down * 0.45f, new Vector3(0.62f / span, 0.78f, 0.62f), 7, 4, k % 2 == 0 ? Pink : Warm);
            }

            return s.Done();
        }

        /// <summary>A hover car 4.4 m long heading toward +z, with lamps at both ends and, when moving, a streak behind it.</summary>
        public static Mesh Flyer(bool trail)
        {
            var s = new Shape();
            s.Frustum(new Vector3(0, -0.45f, 0), 1.5f, 3.6f, 2.0f, 4.4f, 0.55f, Vector3.Zero, OwnGloss);
            s.Frustum(new Vector3(0, 0.10f, 0), 2.0f, 4.4f, 1.5f, 3.6f, 0.25f, Vector3.Zero, OwnGloss);
            s.Frustum(new Vector3(0, 0.35f, -0.2f), 1.45f, 2.6f, 0.95f, 1.4f, 0.48f, Vector3.Zero, Glass);
            foreach (float x in new[] { -0.7f, 0.7f })
            {
                s.Box(x, 0.05f, 2.2f, 0.50f, 0.18f, 0.12f, Cool);
                s.Box(x, 0.05f, -2.2f, 0.55f, 0.16f, 0.12f, Pink);
                s.Box(x, -0.48f, 0, 0.35f, 0.08f, 2.6f, Shape.Of(new Color(0.35f, 0.60f, 1.0f), Shape.Light));
            }

            if (!trail) return s.Done();
            foreach (float x in new[] { -0.7f, 0.7f }) s.Quad(new Vector3(x - 0.16f, 0.05f, -2.3f), new Vector3(x + 0.16f, 0.05f, -2.3f), new Vector3(x + 0.03f, 0.05f, -9.5f), new Vector3(x - 0.03f, 0.05f, -9.5f), Pink);

            return s.Done();
        }

        /// <summary>A searchlight beam one unit long along +y, widening upward: two crossed sheets.</summary>
        public static Mesh Beam()
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            foreach (Vector3 x in new[] { Vector3.Right, Vector3.Back })
            {
                Vector3 a = -x * 0.004f, b = x * 0.004f, c = x * 0.05f + Vector3.Up, d = -x * 0.05f + Vector3.Up;
                foreach ((Vector3 p, Vector2 uv) in new[] { (a, new Vector2(0, 0)), (b, new Vector2(1, 0)), (c, new Vector2(1, 1)), (a, new Vector2(0, 0)), (c, new Vector2(1, 1)), (d, new Vector2(0, 1)) })
                {
                    st.SetUV(uv);
                    st.AddVertex(p);
                }
            }

            return st.Commit();
        }
    }
}
