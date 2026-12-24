using Godot;
using System;

namespace HoverRacer
{
    /// <summary>
    /// What the food court is made of: stalls, the giant dishes on the signs,
    /// a drum tower, cherry trees and the houses round the outside. Pieces
    /// stand on y = 0 and face +z. Lantern light is cream and coral, never the
    /// amber, red or mint that mean something on the road.
    /// </summary>
    public static class CourtProps
    {
        private static Color Matte(float r, float g, float b) { return Shape.Of(new Color(r, g, b), Shape.Matte); }
        private static Color Lit(float r, float g, float b) { return Shape.Of(new Color(r, g, b), Shape.Light); }

        private static readonly Color Timber = Matte(0.54f, 0.36f, 0.26f), DarkTimber = Matte(0.38f, 0.27f, 0.25f), PaleTimber = Matte(0.78f, 0.60f, 0.43f);
        private static readonly Color Plaster = Matte(0.76f, 0.69f, 0.62f), Tile = Matte(0.32f, 0.37f, 0.54f), TileEdge = Matte(0.48f, 0.54f, 0.72f), Black = Matte(0.10f, 0.09f, 0.12f);
        private static readonly Color China = Matte(0.93f, 0.92f, 0.95f), Steel = Matte(0.58f, 0.60f, 0.68f), Leaf = Matte(0.30f, 0.52f, 0.34f), Skin = Matte(0.80f, 0.62f, 0.52f);
        private static readonly Color Cream = Lit(0.95f, 0.80f, 0.63f), Paper = Lit(0.90f, 0.72f, 0.55f), DimPaper = Lit(0.40f, 0.32f, 0.29f), Coral = Lit(0.94f, 0.50f, 0.49f), White = Lit(1.0f, 0.97f, 0.92f);
        private static readonly Color Rice = Lit(0.80f, 0.78f, 0.76f), Salmon = Lit(0.90f, 0.44f, 0.34f), SalmonLine = Lit(0.98f, 0.74f, 0.64f), Seaweed = Matte(0.10f, 0.16f, 0.15f);

        public enum Dish { Sushi, Ramen, Yakitori, Takoyaki, Udon, Tempura, Oden, Dango, Gyoza }

        public static readonly string[] Names = { "すし", "ラーメン", "やきとり", "たこやき", "うどん", "天ぷら", "おでん", "だんご", "餃子" };
        private static readonly Color[] Cloths =
        {
            Matte(0.20f, 0.28f, 0.62f), Matte(0.72f, 0.18f, 0.22f), Matte(0.62f, 0.22f, 0.24f), Matte(0.76f, 0.24f, 0.34f), Matte(0.22f, 0.36f, 0.58f),
            Matte(0.42f, 0.24f, 0.52f), Matte(0.18f, 0.42f, 0.48f), Matte(0.80f, 0.44f, 0.56f), Matte(0.34f, 0.24f, 0.56f),
        };
        public static readonly Color[] Neons =
        {
            Lit(0.25f, 0.72f, 1.0f), Lit(1.0f, 0.30f, 0.60f), Lit(1.0f, 0.80f, 0.58f), Lit(1.0f, 0.40f, 0.72f), Lit(0.45f, 0.60f, 1.0f),
            Lit(0.72f, 0.42f, 1.0f), Lit(0.30f, 0.80f, 1.0f), Lit(1.0f, 0.56f, 0.76f), Lit(0.60f, 0.40f, 1.0f),
        };

        /// <summary>A stall 5.4 m wide and 3.4 m to the top of its sign: counter, hanging cloth, tiled roof, lanterns and stools.</summary>
        public static Mesh Stall(Dish dish)
        {
            const float w = 5.4f;
            var s = new Shape();
            string name = Names[(int)dish];
            Color cloth = Cloths[(int)dish], neon = Neons[(int)dish];

            // Counter with an upright-board front and a pale top.
            s.Box(0, 0.5f, 0.85f, w, 1.0f, 0.6f, DarkTimber);
            for (int k = 0; k < 9; k++) s.Box(-2.4f + k * 0.6f, 0.5f, 1.17f, 0.34f, 0.92f, 0.05f, k % 2 == 0 ? Timber : PaleTimber);
            s.Box(0, 1.05f, 0.95f, w + 0.2f, 0.09f, 0.95f, PaleTimber);

            // Back wall with a lit shelf, ends, and posts.
            s.Box(0, 1.3f, -1.3f, w, 2.6f, 0.12f, DarkTimber);
            s.Box(0, 1.78f, -1.22f, w - 0.5f, 1.1f, 0.04f, Paper);
            foreach (float y in new[] { 1.45f, 1.95f }) s.Box(0, y, -1.12f, w - 0.5f, 0.06f, 0.24f, DarkTimber);
            foreach (float x in new[] { -w * 0.5f, w * 0.5f })
            {
                s.Box(x, 1.1f, -0.55f, 0.08f, 2.2f, 1.5f, Timber);
                s.Bar(new Vector3(x, 1.0f, 1.2f), new Vector3(x, 2.5f, 1.2f), 0.13f, Timber);
            }

            // Roof: tiles in front, a ridge, and a lit strip under the eave.
            for (int k = 0; k < 10; k++)
            {
                float x0 = -3.0f + k * 0.6f, x1 = x0 + 0.6f;
                s.Quad(new Vector3(x0, 3.05f, -0.1f), new Vector3(x1, 3.05f, -0.1f), new Vector3(x1, 2.48f, 1.95f), new Vector3(x0, 2.48f, 1.95f), k % 2 == 0 ? Tile : TileEdge);
            }

            s.Quad(new Vector3(3.0f, 3.05f, -0.1f), new Vector3(-3.0f, 3.05f, -0.1f), new Vector3(-3.0f, 2.55f, -1.6f), new Vector3(3.0f, 2.55f, -1.6f), Tile);
            s.Box(0, 3.08f, -0.1f, 6.1f, 0.12f, 0.24f, TileEdge);
            s.Box(0, 2.45f, 1.95f, 6.0f, 0.09f, 0.10f, DarkTimber);
            s.Box(0, 2.41f, 1.0f, w - 0.4f, 0.05f, 0.16f, Cream);

            // The noren: a letter to a panel, or plain between them.
            int panels = Mathf.Max(name.Length, 4);
            float each = (w - 0.7f) / panels;
            for (int k = 0; k < panels; k++)
            {
                float x = -(w - 0.7f) * 0.5f + (k + 0.5f) * each, sway = 0.04f * Mathf.Sin(k * 2.3f);
                s.Quad(new Vector3(x - each * 0.47f, 2.42f, 1.45f), new Vector3(x + each * 0.47f, 2.42f, 1.45f), new Vector3(x + each * 0.45f, 1.72f, 1.50f + sway), new Vector3(x - each * 0.45f, 1.72f, 1.50f + sway), cloth);
                int letter = name.Length == 2 ? k - 1 : k;
                if (letter >= 0 && letter < name.Length) SignLetters.Write(s, name.Substring(letter, 1), new Vector3(x, 2.07f, 1.52f + sway), 0.56f, White, true);
            }

            // The name again on a lit board standing on the roof edge.
            float board = name.Length * 0.78f + 0.5f;
            Board(s, new Vector3(0, 3.0f, 1.72f), board, 0.88f, neon);
            SignLetters.Write(s, name, new Vector3(0, 3.0f, 1.81f), 0.72f, neon);

            foreach (float x in new[] { -2.75f, 2.75f }) Lantern(s, new Vector3(x, 2.02f, 1.75f), 0.50f, x < 0 ? Coral : Cream);
            for (int k = 0; k < 4; k++)
            {
                float x = -1.95f + k * 1.3f;
                s.Tube(new Vector3(x, 0, 1.95f), new Vector3(x, 0.58f, 1.95f), 0.06f, 0.06f, 5, Steel);
                s.Tube(new Vector3(x, 0.56f, 1.95f), new Vector3(x, 0.68f, 1.95f), 0.23f, 0.23f, 8, cloth, true);
            }

            return s.Done();
        }

        /// <summary>What is on a stall's counter and shelves, its menu strips, and the cook.</summary>
        public static Mesh Goods(Dish dish)
        {
            var s = new Shape();
            var random = new Random(40 + (int)dish);
            Color[] strips = { White, Lit(1.0f, 0.88f, 0.60f), Lit(1.0f, 0.70f, 0.72f) };
            for (int k = 0; k < 12; k++)
            {
                // Menu strips over the shelf, each with a few made-up strokes.
                float x = -2.2f + k * 0.4f;
                s.Box(x, 2.32f, -1.16f, 0.17f, 0.36f, 0.02f, strips[k % 3]);
                s.Box(x, 2.34f, -1.14f, 0.05f, 0.24f, 0.02f, Black);
            }

            Color[] bottles = { Matte(0.24f, 0.46f, 0.38f), Matte(0.52f, 0.32f, 0.24f), China, Matte(0.36f, 0.46f, 0.76f) };
            for (int k = 0; k < 15; k++)
            {
                float x = -2.3f + k * 0.33f, h = 0.22f + 0.12f * (float)random.NextDouble();
                s.Tube(new Vector3(x, k % 2 == 0 ? 1.48f : 1.98f, -1.08f), new Vector3(x, (k % 2 == 0 ? 1.48f : 1.98f) + h, -1.08f), 0.06f, 0.035f, 5, bottles[random.Next(4)]);
            }

            const float top = 1.10f;
            for (int k = 0; k < 4; k++)
            {
                var c = new Vector3(-1.95f + k * 1.3f, top, 1.08f);
                switch (dish)
                {
                    case Dish.Sushi:
                        s.Box(c + Vector3.Up * 0.05f, new Vector3(0.72f, 0.05f, 0.34f), Timber);
                        for (int n = 0; n < 3; n++) Nigiri(s, c + new Vector3(-0.22f + n * 0.22f, 0.07f, 0), 0.10f, (n + k) % 3);
                        break;
                    case Dish.Dango:
                        for (int n = 0; n < 3; n++) Skewer(s, c + new Vector3(-0.2f + n * 0.2f, 0.02f, 0), 0.12f, true);
                        break;
                    case Dish.Yakitori:
                        s.Box(c + Vector3.Up * 0.04f, new Vector3(0.8f, 0.06f, 0.34f), Black);
                        s.Box(c + Vector3.Up * 0.075f, new Vector3(0.7f, 0.02f, 0.24f), Coral);
                        for (int n = 0; n < 5; n++) s.Tube(c + new Vector3(-0.3f + n * 0.15f, 0.12f, -0.2f), c + new Vector3(-0.3f + n * 0.15f, 0.12f, 0.22f), 0.035f, 0.035f, 5, Matte(0.62f, 0.36f, 0.22f), true);
                        break;
                    case Dish.Takoyaki:
                        for (int n = 0; n < 6; n++) s.Ball(c + new Vector3(-0.24f + (n % 3) * 0.24f, 0.08f, -0.10f + n / 3 * 0.22f), Vector3.One * 0.19f, 6, 4, Matte(0.74f, 0.46f, 0.26f));
                        break;
                    case Dish.Tempura:
                    case Dish.Gyoza:
                        s.Tube(c, c + Vector3.Up * 0.05f, 0.26f, 0.28f, 9, China, true);
                        for (int n = 0; n < 4; n++) s.Ball(c + new Vector3(-0.15f + n * 0.10f, 0.09f, 0), new Vector3(0.09f, 0.10f, 0.32f), 5, 3, Matte(0.86f, 0.66f, 0.38f));
                        break;
                    default:
                        s.Tube(c, c + Vector3.Up * 0.16f, 0.12f, 0.22f, 9, dish == Dish.Ramen ? Cloths[1] : China);
                        s.Tube(c + Vector3.Up * 0.13f, c + Vector3.Up * 0.14f, 0.20f, 0.20f, 9, Matte(0.86f, 0.62f, 0.38f), true);
                        break;
                }
            }

            if (dish is Dish.Ramen or Dish.Udon or Dish.Oden)
            {
                foreach (float x in new[] { -1.3f, 0.0f, 1.3f }) s.Tube(new Vector3(x, 1.0f, 0.45f), new Vector3(x, 1.42f, 0.45f), 0.28f, 0.30f, 9, Steel, true);
            }

            foreach (float x in new[] { -1.0f, 1.2f })
            {
                // The cook: white jacket and headband.
                s.Frustum(new Vector3(x, 0.8f, -0.1f), 0.50f, 0.32f, 0.42f, 0.26f, 0.72f, Vector3.Zero, China);
                s.Ball(new Vector3(x, 1.70f, -0.1f), new Vector3(0.25f, 0.29f, 0.26f), 6, 4, Skin);
                s.Tube(new Vector3(x, 1.76f, -0.1f), new Vector3(x, 1.82f, -0.1f), 0.135f, 0.135f, 7, x < 0 ? White : Coral);
                s.Ball(new Vector3(x, 1.77f, -0.12f), new Vector3(0.26f, 0.20f, 0.27f), 6, 2, Black, 0, 1);
                s.Tube(new Vector3(x + 0.24f, 1.40f, -0.05f), new Vector3(x + 0.18f, 1.18f, 0.45f), 0.07f, 0.05f, 5, China);
            }

            return s.Done();
        }

        /// <summary>A sign's dark box with a lit rim, facing +z.</summary>
        public static void Board(Shape s, Vector3 c, float wide, float high, Color rim, float deep = 0.14f, float thick = 0.06f)
        {
            s.Box(c, new Vector3(wide, high, deep), Black);
            float z = c.Z + deep * 0.5f;
            foreach (int k in new[] { -1, 1 })
            {
                s.Box(new Vector3(c.X, c.Y + k * (high - thick) * 0.5f, z), new Vector3(wide, thick, 0.05f), rim);
                s.Box(new Vector3(c.X + k * (wide - thick) * 0.5f, c.Y, z), new Vector3(thick, high, 0.05f), rim);
            }
        }

        public static void Lantern(Shape s, Vector3 c, float size, Color color)
        {
            // Brightest round the middle, where the lamp is.
            Color end = new Color(color.R * 0.78f, color.G * 0.68f, color.B * 0.64f, color.A);
            foreach ((float from, float to) in new[] { (-0.88f, -0.45f), (-0.45f, 0.45f), (0.45f, 0.88f) }) s.Ball(c, new Vector3(size, size * 1.25f, size), 7, from < -0.4f && to > 0 ? 2 : 1, to - from > 0.6f ? color : end, from, to);
            foreach (float y in new[] { -0.56f, 0.56f }) s.Tube(c + Vector3.Up * (y - 0.05f) * size, c + Vector3.Up * (y + 0.05f) * size, size * 0.27f, size * 0.27f, 7, Black, true);
        }

        public static void Nigiri(Shape s, Vector3 foot, float size, int kind)
        {
            Color top = kind == 0 ? Salmon : (kind == 1 ? Lit(0.86f, 0.26f, 0.32f) : Lit(0.98f, 0.82f, 0.50f)), line = kind == 0 ? SalmonLine : (kind == 1 ? Lit(0.92f, 0.42f, 0.44f) : Lit(1.0f, 0.90f, 0.66f));
            s.Ball(foot + Vector3.Up * 0.45f * size, new Vector3(1.0f, 0.95f, 2.1f) * size, 9, 5, Rice);
            // The slice lies along z, bent over the rice, in stripes.
            for (int k = 0; k < 10; k++)
            {
                float a0 = Mathf.Lerp(-1.18f, 1.18f, k / 10.0f), a1 = Mathf.Lerp(-1.18f, 1.18f, (k + 1) / 10.0f);
                Vector3 P(float a, float x, float r) => foot + new Vector3(x * 0.58f, 0.30f + Mathf.Cos(a) * r, Mathf.Sin(a) * r * 1.55f) * size;
                Color c = k % 3 == 1 ? line : top;
                s.Quad(P(a0, -1, 0.80f), P(a1, -1, 0.80f), P(a1, 1, 0.80f), P(a0, 1, 0.80f), c);
                s.Quad(P(a0, -1, 0.62f), P(a1, -1, 0.62f), P(a1, -1, 0.80f), P(a0, -1, 0.80f), top);
                s.Quad(P(a1, 1, 0.62f), P(a0, 1, 0.62f), P(a0, 1, 0.80f), P(a1, 1, 0.80f), top);
            }

            s.Box(foot + Vector3.Up * 0.60f * size, new Vector3(1.24f, 1.06f, 0.26f) * size, Seaweed);
        }

        /// <summary>A ramen bowl two units across at size 1, with an egg, a slice of fishcake, seaweed and chopsticks.</summary>
        public static void Bowl(Shape s, Vector3 foot, float size)
        {
            Vector3 At(float x, float y, float z) => foot + new Vector3(x, y, z) * size;
            Color red = Lit(0.80f, 0.20f, 0.30f), broth = Lit(0.88f, 0.60f, 0.36f), noodle = Lit(1.0f, 0.88f, 0.60f);
            s.Tube(At(0, 0, 0), At(0, 0.16f, 0), 0.46f * size, 0.42f * size, 16, red, true);
            s.Tube(At(0, 0.14f, 0), At(0, 0.62f, 0), 0.50f * size, 0.90f * size, 16, red);
            s.Tube(At(0, 0.62f, 0), At(0, 0.88f, 0), 0.90f * size, 1.02f * size, 16, White);
            for (int k = 0; k < 16; k++)
            {
                float a = Mathf.Tau * k / 16.0f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                s.Box(foot + (d * 0.985f + Vector3.Up * (k % 2 == 0 ? 0.70f : 0.80f)) * size, Vector3.One * 0.11f * size, red);
            }

            s.Tube(At(0, 0.80f, 0), At(0, 0.82f, 0), 0.97f * size, 0.97f * size, 16, broth, true);
            for (int k = 0; k < 7; k++) s.Tube(At(-0.75f + k * 0.12f, 0.84f, -0.55f), At(-0.55f + k * 0.12f, 0.88f, 0.55f), 0.045f * size, 0.045f * size, 5, noodle);
            s.Ball(At(0.35f, 0.88f, 0.42f), new Vector3(0.52f, 0.34f, 0.40f) * size, 9, 4, White);
            s.Ball(At(0.35f, 1.00f, 0.44f), new Vector3(0.28f, 0.16f, 0.24f) * size, 7, 3, Lit(1.0f, 0.66f, 0.30f));
            s.Tube(At(0.45f, 0.90f, -0.30f), At(0.45f, 0.98f, -0.26f), 0.27f * size, 0.27f * size, 10, White, true);
            s.Tube(At(0.45f, 0.98f, -0.26f), At(0.45f, 1.00f, -0.25f), 0.13f * size, 0.13f * size, 8, Lit(1.0f, 0.45f, 0.62f), true);
            s.Box(At(-0.05f, 1.14f, -0.72f), new Vector3(0.60f, 0.72f, 0.05f) * size, Seaweed);
            foreach (float x in new[] { -0.16f, 0.06f }) s.Tube(At(-0.25f + x, 0.90f, 0.10f), At(0.95f + x * 0.5f, 1.95f, 0.35f), 0.035f * size, 0.055f * size, 5, Lit(0.62f, 0.34f, 0.24f));
        }

        public static void Skewer(Shape s, Vector3 foot, float size, bool three)
        {
            Color[] balls = { Lit(0.52f, 0.74f, 0.48f), Rice, Lit(1.0f, 0.56f, 0.70f) };
            s.Tube(foot, foot + Vector3.Up * 3.6f * size, 0.08f * size, 0.08f * size, 5, PaleTimber);
            for (int k = 0; k < (three ? 3 : 2); k++) s.Ball(foot + Vector3.Up * (1.1f + k * 0.95f) * size, Vector3.One * 1.08f * size, 9, 5, balls[k]);
        }

        // ---- In the middle -----------------------------------------------

        /// <summary>The drum tower: open timber legs, a railed deck with the drum on it and a tiled roof. 11 m tall.</summary>
        public static Mesh DrumTower()
        {
            var s = new Shape();
            Color paint = Matte(0.72f, 0.24f, 0.26f);
            foreach (float x in new[] { -1.7f, 1.7f })
            {
                foreach (float z in new[] { -1.7f, 1.7f })
                {
                    s.Bar(new Vector3(x, 0, z), new Vector3(x * 0.82f, 9.0f, z * 0.82f), 0.26f, paint);
                    Lantern(s, new Vector3(x * 0.86f, 5.95f, z * 1.12f), 0.62f, x * z > 0 ? Coral : Cream);
                }
            }

            foreach (int k in new[] { -1, 1 })
            {
                s.Bar(new Vector3(-1.6f, 0.4f, k * 1.62f), new Vector3(1.5f, 6.2f, k * 1.5f), 0.12f, paint);
                s.Bar(new Vector3(k * 1.62f, 0.4f, 1.6f), new Vector3(k * 1.5f, 6.2f, -1.5f), 0.12f, paint);
            }

            s.Box(0, 6.5f, 0, 4.1f, 0.22f, 4.1f, Timber);
            for (int k = 0; k < 4; k++)
            {
                // Hangings in two colours round the deck, and a rail.
                var turn = new Transform3D(new Basis(Vector3.Up, k * Mathf.Pi * 0.5f), Vector3.Zero);
                s.At = turn;
                for (int n = 0; n < 8; n++) s.Quad(new Vector3(-2.0f + n * 0.5f, 6.6f, 2.08f), new Vector3(-1.5f + n * 0.5f, 6.6f, 2.08f), new Vector3(-1.5f + n * 0.5f, 7.35f, 2.08f), new Vector3(-2.0f + n * 0.5f, 7.35f, 2.08f), n % 2 == 0 ? Lit(0.86f, 0.24f, 0.34f) : White);
                s.Box(0, 6.36f, 2.08f, 4.1f, 0.07f, 0.08f, Cream);
                // Roof slope with a wide eave.
                s.Quad(new Vector3(-0.35f, 10.7f, 0.35f), new Vector3(0.35f, 10.7f, 0.35f), new Vector3(2.7f, 9.05f, 2.7f), new Vector3(-2.7f, 9.05f, 2.7f), k % 2 == 0 ? Tile : TileEdge);
                s.Box(0, 9.03f, 2.66f, 5.3f, 0.08f, 0.10f, Cream);
            }

            s.At = Transform3D.Identity;
            s.Box(0, 10.8f, 0, 0.9f, 0.25f, 0.9f, TileEdge);
            s.Tube(new Vector3(-0.75f, 7.7f, 0), new Vector3(0.75f, 7.7f, 0), 0.72f, 0.72f, 14, paint);
            foreach (int k in new[] { -1, 1 }) s.Tube(new Vector3(k * 0.75f, 7.7f, 0), new Vector3(k * 0.80f, 7.7f, 0), 0.68f, 0.68f, 14, Lit(0.94f, 0.86f, 0.74f), true);
            return s.Done();
        }

        /// <summary>A cherry tree in flower, its canopy between 6 and 9 m up so you can see the road under it.</summary>
        public static Mesh CherryTree()
        {
            var s = new Shape();
            Color bark = Matte(0.30f, 0.20f, 0.22f);
            Color[] flower = { Matte(1.0f, 0.62f, 0.78f), Matte(0.98f, 0.74f, 0.86f), Matte(0.88f, 0.48f, 0.68f) };
            s.Tube(new Vector3(0, 0.3f, 0), new Vector3(0.25f, 3.6f, 0.1f), 0.30f, 0.20f, 7, bark);
            s.Tube(Vector3.Zero, new Vector3(0, 0.45f, 0), 1.3f, 1.2f, 10, Matte(0.44f, 0.42f, 0.50f), true);
            for (int k = 0; k < 17; k++)
            {
                float a = k * 2.4f, r = 0.75f * Mathf.Sqrt(k);
                var c = new Vector3(0.25f + Mathf.Cos(a) * r, 8.1f - 0.12f * r * r + (k * 7 % 5) * 0.16f, 0.1f + Mathf.Sin(a) * r);
                if (k % 3 == 0) s.Tube(new Vector3(0.25f, 3.6f, 0.1f), c, 0.15f, 0.05f, 5, bark);
                s.Ball(c, new Vector3(1.9f, 1.25f, 1.8f), 8, 4, flower[k % 3], -1, 1, d => 1.0f + 0.12f * Mathf.Sin(d.X * 9.0f + k) * Mathf.Cos(d.Z * 8.0f + d.Y * 5.0f));
            }

            return s.Done();
        }

        /// <summary>A table for four with bowls on it, a paper lamp and benches.</summary>
        public static Mesh Table()
        {
            var s = new Shape();
            s.Box(0, 0.70f, 0, 1.9f, 0.08f, 0.85f, PaleTimber);
            foreach (float x in new[] { -0.75f, 0.75f }) s.Box(x, 0.35f, 0, 0.10f, 0.70f, 0.60f, Timber);
            foreach (float z in new[] { -0.80f, 0.80f }) { s.Box(0, 0.42f, z, 1.8f, 0.07f, 0.34f, Timber); foreach (float x in new[] { -0.7f, 0.7f }) s.Box(x, 0.2f, z, 0.08f, 0.4f, 0.28f, DarkTimber); }
            s.Box(0, 0.90f, 0, 0.20f, 0.30f, 0.20f, Cream);
            foreach (float x in new[] { -0.55f, 0.55f }) foreach (float z in new[] { -0.22f, 0.22f }) s.Tube(new Vector3(x, 0.74f, z), new Vector3(x, 0.86f, z), 0.08f, 0.13f, 7, x * z > 0 ? China : Cloths[1], true);
            return s.Done();
        }

        /// <summary>Someone sitting on a stool or bench 0.6 m high, leaning over the food.</summary>
        public static Mesh Diner()
        {
            var s = new Shape();
            Color own = Shape.Of(Colors.White, Shape.MatteTint);
            s.Frustum(new Vector3(0, 0.60f, 0), 0.46f, 0.34f, 0.44f, 0.26f, 0.62f, new Vector3(0, 0, 0.10f), own);
            foreach (float x in new[] { -0.11f, 0.11f })
            {
                s.Box(x, 0.62f, 0.24f, 0.15f, 0.15f, 0.42f, Black);
                s.Box(x, 0.34f, 0.40f, 0.12f, 0.50f, 0.12f, Black);
                s.Tube(new Vector3(x * 2.0f, 1.14f, 0.12f), new Vector3(x * 1.6f, 1.02f, 0.52f), 0.06f, 0.05f, 5, own);
            }

            s.Ball(new Vector3(0, 1.38f, 0.17f), new Vector3(0.24f, 0.28f, 0.25f), 6, 4, Skin);
            s.Ball(new Vector3(0, 1.42f, 0.14f), new Vector3(0.28f, 0.28f, 0.29f), 6, 3, Black, -0.1f, 1);
            return s.Done();
        }

        /// <summary>Paper lanterns on a line from a to b, sagging in the middle, one every so many metres.</summary>
        public static void LanternLine(Shape s, Vector3 a, Vector3 b, float sag, float every, float size)
        {
            int n = Mathf.Max(2, Mathf.RoundToInt(a.DistanceTo(b) / every));
            Vector3 P(float f) => a.Lerp(b, f) + Vector3.Down * sag * 4.0f * f * (1.0f - f);
            for (int k = 0; k < n; k++)
            {
                s.Bar(P(k / (float)n), P((k + 1) / (float)n), 0.04f, Black);
                if (k > 0) Lantern(s, P(k / (float)n) + Vector3.Down * size * 0.72f, size, k % 3 == 1 ? Coral : Cream);
            }
        }

        // ---- Round the outside -------------------------------------------

        /// <summary>
        /// The front of a narrow timber house with a restaurant in it, 6.2 m
        /// wide. The ground floor is dim on purpose: the corner's arrows stand
        /// in front of it. Look is 0 to 3.
        /// </summary>
        public static Mesh House(int look)
        {
            const float w = 6.2f;
            var s = new Shape();
            bool tall = look % 2 == 0;
            Color wall = look == 1 ? Plaster : (look == 3 ? Matte(0.46f, 0.34f, 0.40f) : Timber);
            float top = tall ? 10.9f : 7.6f;
            s.Box(0, top * 0.5f - 4.0f, -2.6f, w - 0.1f, top + 8.0f, 5.0f, DarkTimber);

            // Ground floor: paper doors, dark posts and a cloth over the way in.
            for (int k = 0; k < 4; k++)
            {
                float x = -2.25f + k * 1.5f;
                s.Box(x, 1.45f, -0.06f, 1.3f, 2.3f, 0.05f, DimPaper);
                s.Box(x, 1.45f, 0.0f, 0.06f, 2.3f, 0.06f, DarkTimber);
                foreach (float y in new[] { 0.9f, 1.5f, 2.1f }) s.Box(x, y, 0.0f, 1.3f, 0.05f, 0.05f, DarkTimber);
            }

            Color cloth = Cloths[look * 2 % 9];
            for (int k = 0; k < 4; k++) s.Quad(new Vector3(-1.45f + k * 0.74f, 2.85f, 0.35f), new Vector3(-0.76f + k * 0.74f, 2.85f, 0.35f), new Vector3(-0.76f + k * 0.74f, 2.0f, 0.42f), new Vector3(-1.45f + k * 0.74f, 2.0f, 0.42f), cloth);

            for (int floor = 0; floor < (tall ? 2 : 1); floor++)
            {
                float y = 3.6f + floor * 3.5f;
                Eave(s, w, y, 1.7f);
                s.Box(0, y + 1.9f, 0.0f, w, 3.0f, 0.12f, wall);
                bool wide = (look + floor) % 2 == 0;
                int panes = wide ? 4 : 2;
                float pane = wide ? 1.25f : 1.7f;
                for (int k = 0; k < panes; k++)
                {
                    float x = (k - (panes - 1) * 0.5f) * (pane + 0.18f);
                    s.Box(x, y + 1.95f, 0.08f, pane, 1.75f, 0.05f, (k + look + floor) % 4 == 3 ? DimPaper : Paper);
                    for (int n = 1; n < 4; n++) s.Box(x - pane * 0.5f + n * pane / 4.0f, y + 1.95f, 0.12f, 0.05f, 1.75f, 0.05f, DarkTimber);
                    foreach (float h in new[] { 1.4f, 2.0f, 2.6f }) s.Box(x, y + h, 0.12f, pane, 0.05f, 0.05f, DarkTimber);
                }

                // A narrow balcony.
                s.Box(0, y + 0.75f, 0.55f, w - 0.4f, 0.08f, 1.0f, Timber);
                s.Box(0, y + 1.35f, 1.0f, w - 0.4f, 0.08f, 0.08f, Timber);
                for (int k = 0; k < 9; k++) s.Box(-2.8f + k * 0.7f, y + 1.05f, 1.0f, 0.06f, 0.55f, 0.06f, Timber);
                if (floor == 0) for (int k = 0; k < 5; k++) Lantern(s, new Vector3(-2.4f + k * 1.2f, y - 0.10f, 1.75f), 0.46f, (k + look) % 2 == 0 ? Coral : Cream);
            }

            Eave(s, w, top, 1.9f);
            s.Quad(new Vector3(-w * 0.5f, top + 1.9f, -2.4f), new Vector3(w * 0.5f, top + 1.9f, -2.4f), new Vector3(w * 0.5f, top + 0.45f, 0.1f), new Vector3(-w * 0.5f, top + 0.45f, 0.1f), Tile);
            s.Quad(new Vector3(w * 0.5f, top + 1.9f, -2.4f), new Vector3(-w * 0.5f, top + 1.9f, -2.4f), new Vector3(-w * 0.5f, top, -5.4f), new Vector3(w * 0.5f, top, -5.4f), Tile);
            s.Box(0, top + 1.95f, -2.4f, w, 0.22f, 0.4f, TileEdge);
            return s.Done();
        }

        private static void Eave(Shape s, float w, float y, float reach)
        {
            for (int k = 0; k < 10; k++)
            {
                float x0 = -w * 0.5f + k * w / 10.0f, x1 = x0 + w / 10.0f;
                s.Quad(new Vector3(x0, y + 0.5f, 0), new Vector3(x1, y + 0.5f, 0), new Vector3(x1, y, reach), new Vector3(x0, y, reach), k % 2 == 0 ? Tile : TileEdge);
            }

            s.Box(0, y - 0.03f, reach, w, 0.10f, 0.08f, TileEdge);
        }

        /// <summary>An upright sign box standing out from a wall on brackets, lit both sides, read along the road.</summary>
        public static Mesh UprightSign(string text, Color color)
        {
            var s = new Shape();
            float high = text.Length * 1.12f + 0.5f;
            const float wide = 1.5f;
            foreach (int k in new[] { 0, 1 })
            {
                // Each side is turned to face along the wall.
                s.At = new Transform3D(new Basis(Vector3.Up, k == 0 ? -Mathf.Pi * 0.5f : Mathf.Pi * 0.5f), new Vector3(0, 0, 1.15f));
                Board(s, new Vector3(0, 0, 0.1f), wide, high, color, 0.2f, 0.09f);
                SignLetters.Write(s, text, new Vector3(0, 0, 0.23f), 1.08f, color, true, 1.03f);
            }

            s.At = Transform3D.Identity;
            foreach (float y in new[] { -high * 0.38f, high * 0.38f }) s.Bar(new Vector3(0, y, 0), new Vector3(0, y, 0.5f), 0.12f, Steel);
            return s.Done();
        }

        /// <summary>A billboard for a roof: the dish in big letters with a giant one of it on top.</summary>
        public static Mesh RoofSign(Dish dish)
        {
            var s = new Shape();
            string text = Names[(int)dish];
            Color neon = Neons[(int)dish];
            float size = text.Length > 3 ? 2.0f : 2.7f, wide = text.Length * size * 1.02f + 0.9f, high = size + 0.8f;
            foreach (float x in new[] { -wide * 0.36f, wide * 0.36f })
            {
                s.Bar(new Vector3(x, 0, 0), new Vector3(x, 1.4f, 0), 0.22f, Steel);
                s.Bar(new Vector3(x, 0, -1.6f), new Vector3(x, 1.4f + high * 0.6f, -0.1f), 0.14f, Steel);
            }

            Board(s, new Vector3(0, 1.4f + high * 0.5f, 0), wide, high, neon, 0.3f, 0.14f);
            SignLetters.Write(s, text, new Vector3(0, 1.4f + high * 0.5f, 0.22f), size, dish == Dish.Sushi ? White : neon);
            float up = 1.4f + high;
            if (dish == Dish.Sushi)
            {
                s.At = new Transform3D(new Basis(Vector3.Up, Mathf.Pi * 0.5f), new Vector3(0, up, 0));
                Nigiri(s, Vector3.Zero, 2.0f, 0);
            }
            else if (dish == Dish.Ramen)
            {
                Bowl(s, new Vector3(0, up, 0), 2.1f);
            }
            else if (dish == Dish.Takoyaki)
            {
                for (int k = 0; k < 5; k++)
                {
                    s.Ball(new Vector3(-3.0f + k * 1.5f, up + 0.70f, 0), Vector3.One * 1.5f, 10, 6, Lit(0.80f, 0.50f, 0.32f));
                    s.Ball(new Vector3(-3.0f + k * 1.5f, up + 0.80f, 0), Vector3.One * 1.5f, 10, 3, Lit(0.36f, 0.18f, 0.18f), 0.35f, 1, d => 1.0f + 0.05f * Mathf.Sin(d.X * 15.0f));
                    for (int n = 0; n < 4; n++) s.Box(new Vector3(-3.0f + k * 1.5f + (n - 1.5f) * 0.25f, up + 1.42f, 0.45f), new Vector3(0.12f, 0.08f, 0.30f), Lit(0.56f, 0.78f, 0.46f));
                }
            }
            else if (dish == Dish.Dango)
            {
                foreach (float x in new[] { -1.9f, 0.0f, 1.9f }) Skewer(s, new Vector3(x, up - 0.6f, 0), 1.15f, true);
            }

            s.At = Transform3D.Identity;
            return s.Done();
        }

        /// <summary>The arch over the way in: the court's name in lights, the same from both sides, on two timber posts.</summary>
        public static Mesh NameArch(float span)
        {
            var s = new Shape();
            Color paint = Matte(0.72f, 0.24f, 0.26f);
            foreach (float x in new[] { -span * 0.5f, span * 0.5f })
            {
                s.Tube(new Vector3(x, 0, 0), new Vector3(x, 11.4f, 0), 0.30f, 0.26f, 10, paint);
                s.Tube(new Vector3(x, 0, 0), new Vector3(x, 0.7f, 0), 0.48f, 0.48f, 10, Black, true);
                foreach (float y in new[] { 4.0f, 5.0f, 6.0f }) foreach (float z in new[] { -0.6f, 0.6f }) Lantern(s, new Vector3(x, y, z), 0.70f, y > 4.5f && y < 5.5f ? Coral : Cream);
            }

            foreach (int k in new[] { 0, 1 })
            {
                s.At = new Transform3D(new Basis(Vector3.Up, k * Mathf.Pi), Vector3.Zero);
                Board(s, new Vector3(0, 10.0f, 0.12f), span - 0.4f, 3.3f, Neons[1], 0.24f, 0.14f);
                SignLetters.Write(s, "夜空横丁", new Vector3(0, 10.35f, 0.32f), 2.15f, White, false, 1.12f);
                SignLetters.Write(s, "YOZORA YOKOCHO", new Vector3(0, 8.82f, 0.32f), 0.66f, Neons[0], false, 1.12f);
                s.Quad(new Vector3(-span * 0.5f - 0.8f, 11.8f, 1.1f), new Vector3(span * 0.5f + 0.8f, 11.8f, 1.1f), new Vector3(span * 0.5f + 0.2f, 12.5f, 0), new Vector3(-span * 0.5f - 0.2f, 12.5f, 0), Tile);
                s.Box(0, 11.78f, 1.1f, span + 1.6f, 0.10f, 0.10f, Cream);
            }

            s.At = Transform3D.Identity;
            return s.Done();
        }
    }
}
