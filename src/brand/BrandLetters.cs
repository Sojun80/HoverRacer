using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>Heavy angular capitals, drawn by hand for the makers' names: only the letters those need. Each is 1 high.</summary>
    public static class BrandLetters
    {
        /// <summary>A word as triangles, from (0, 0) to the right. `slant` leans it forward. Gives back how wide it is.</summary>
        public static float Write(List<Vector2> to, string word, float slant, float gap)
        {
            float x = 0.0f;
            foreach (char letter in word)
            {
                int first = to.Count;
                float wide = Draw(to, letter);
                for (int i = first; i < to.Count; i++) to[i] += new Vector2(x + to[i].Y * slant, 0.0f);
                x += wide + gap;
            }

            return x - gap + slant;
        }

        private static float Draw(List<Vector2> to, char letter)
        {
            void Quad(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy)
            {
                Vector2 a = new Vector2(ax, ay), b = new Vector2(bx, by), c = new Vector2(cx, cy), d = new Vector2(dx, dy);
                to.AddRange(new[] { a, b, c, a, c, d });
            }

            void Bar(float x0, float y0, float x1, float y1) { Quad(x0, y0, x1, y0, x1, y1, x0, y1); }

            // A band between an outer and an inner outline: x, y, x, y...
            void Band(bool closed, float[] o, float[] n)
            {
                int count = o.Length / 2;
                for (int k = 0; k < (closed ? count : count - 1); k++)
                {
                    int a = k * 2, b = (k + 1) % count * 2;
                    Quad(o[a], o[a + 1], o[b], o[b + 1], n[b], n[b + 1], n[a], n[a + 1]);
                }
            }

            switch (letter)
            {
                case 'V':
                    Quad(0.0f, 1.0f, 0.28f, 1.0f, 0.56f, 0.0f, 0.30f, 0.0f);
                    Quad(0.86f, 1.0f, 0.58f, 1.0f, 0.30f, 0.0f, 0.56f, 0.0f);
                    return 0.86f;
                case 'A':
                    Quad(0.0f, 0.0f, 0.27f, 0.0f, 0.56f, 1.0f, 0.30f, 1.0f);
                    Quad(0.86f, 0.0f, 0.59f, 0.0f, 0.30f, 1.0f, 0.56f, 1.0f);
                    Quad(0.18f, 0.17f, 0.68f, 0.17f, 0.62f, 0.36f, 0.24f, 0.36f);
                    return 0.86f;
                case 'W':
                    Quad(0.0f, 1.0f, 0.26f, 1.0f, 0.46f, 0.0f, 0.22f, 0.0f);
                    Quad(0.22f, 0.0f, 0.46f, 0.0f, 0.72f, 0.82f, 0.49f, 0.82f);
                    Quad(1.21f, 1.0f, 0.95f, 1.0f, 0.75f, 0.0f, 0.99f, 0.0f);
                    Quad(0.99f, 0.0f, 0.75f, 0.0f, 0.49f, 0.82f, 0.72f, 0.82f);
                    return 1.21f;
                case 'R':
                    Bar(0.0f, 0.0f, 0.25f, 1.0f);
                    Bar(0.2f, 0.80f, 0.60f, 1.0f);
                    Quad(0.56f, 0.84f, 0.80f, 0.84f, 0.64f, 1.0f, 0.56f, 1.0f);
                    Bar(0.56f, 0.52f, 0.80f, 0.86f);
                    Quad(0.2f, 0.36f, 0.64f, 0.36f, 0.80f, 0.54f, 0.2f, 0.56f);
                    Quad(0.30f, 0.38f, 0.58f, 0.38f, 0.84f, 0.0f, 0.55f, 0.0f);
                    return 0.84f;
                case 'O':
                    Band(true, new[] { 0.2f, 0, 0.64f, 0, 0.84f, 0.2f, 0.84f, 0.8f, 0.64f, 1, 0.2f, 1, 0, 0.8f, 0, 0.2f },
                        new[] { 0.29f, 0.21f, 0.55f, 0.21f, 0.60f, 0.27f, 0.60f, 0.73f, 0.55f, 0.79f, 0.29f, 0.79f, 0.24f, 0.73f, 0.24f, 0.27f });
                    return 0.84f;
                case 'D':
                    Band(true, new[] { 0, 0, 0.62f, 0, 0.84f, 0.22f, 0.84f, 0.78f, 0.62f, 1, 0, 1 }, new[] { 0.25f, 0.21f, 0.53f, 0.21f, 0.60f, 0.29f, 0.60f, 0.71f, 0.53f, 0.79f, 0.25f, 0.79f });
                    return 0.84f;
                case 'U':
                    Band(false, new[] { 0, 1, 0, 0.2f, 0.2f, 0, 0.64f, 0, 0.84f, 0.2f, 0.84f, 1 }, new[] { 0.25f, 1, 0.25f, 0.27f, 0.30f, 0.21f, 0.54f, 0.21f, 0.59f, 0.27f, 0.59f, 1 });
                    return 0.84f;
                case 'M':
                    Bar(0.0f, 0.0f, 0.24f, 1.0f);
                    Bar(0.80f, 0.0f, 1.04f, 1.0f);
                    Quad(0.0f, 1.0f, 0.26f, 1.0f, 0.52f, 0.58f, 0.52f, 0.22f);
                    Quad(1.04f, 1.0f, 0.78f, 1.0f, 0.52f, 0.58f, 0.52f, 0.22f);
                    return 1.04f;
                case 'L':
                    Bar(0.0f, 0.0f, 0.25f, 1.0f);
                    Bar(0.2f, 0.0f, 0.70f, 0.21f);
                    return 0.70f;
                case 'K':
                    Bar(0.0f, 0.0f, 0.25f, 1.0f);
                    Quad(0.22f, 0.34f, 0.84f, 1.0f, 0.54f, 1.0f, 0.22f, 0.66f);
                    Quad(0.44f, 0.60f, 0.88f, 0.0f, 0.57f, 0.0f, 0.27f, 0.42f);
                    return 0.88f;
                default:
                    return 0.5f;
            }
        }
    }
}
