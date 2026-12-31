using Godot;

namespace HoverRacer
{
    // Shared proportions, but the clothes, poses and materials belong to each map.
    internal static class Spectators
    {
        public enum Outfit { SunHat, Shorts, Wave, Coat, Umbrella, Ski }

        public static Mesh Make(int tier, Outfit outfit, Color shirt, Color pants, Color skin, Color hair, Color trim)
        {
            var s = new Shape();
            bool ski = outfit == Outfit.Ski;
            bool city = outfit == Outfit.Coat || outfit == Outfit.Umbrella;
            bool coat = ski || city;
            int n = 4 + tier * 2;
            int limbs = 4 + tier;
            float hem = coat ? 0.63f : 0.84f;
            float width = coat ? 0.25f : 0.215f;
            Color shoe = coat ? pants : Colors.White;

            // Horizontal elliptical sections keep the waist and shoulders distinct.
            void Band(float y0, float w0, float d0, float y1, float w1, float d1, Color color)
            {
                Vector3 Point(int k, float y, float w, float d)
                {
                    float a = Mathf.Tau * (k % n) / n;
                    return new Vector3(w * Mathf.Cos(a), y, d * Mathf.Sin(a));
                }

                for (int k = 0; k < n; k++)
                {
                    s.Quad(Point(k, y0, w0, d0), Point(k + 1, y0, w0, d0),
                           Point(k + 1, y1, w1, d1), Point(k, y1, w1, d1), color);
                }
            }

            Band(hem, width, 0.15f, 1.01f, width - 0.045f, 0.13f, shirt);
            Band(1.01f, width - 0.045f, 0.13f, 1.35f, width, 0.155f, shirt);
            Band(1.35f, width, 0.155f, 1.445f, 0.083f, 0.08f, shirt);
            s.Tube(new Vector3(0, 1.41f, 0), new Vector3(0, 1.56f, 0), 0.086f, 0.073f, n, skin);
            s.Ball(new Vector3(0, 1.63f, 0), new Vector3(0.235f, 0.29f, 0.245f), n, tier + 3, skin);
            s.Ball(new Vector3(0, 1.68f, 0.021f), new Vector3(0.27f, 0.25f, 0.28f), n, tier + 2, hair, -0.18f, 1);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.10f;
                float z = side * 0.055f;
                Vector3 knee = new Vector3(x, 0.46f, z - 0.025f);
                Vector3 ankle = new Vector3(x * 1.28f, 0.085f, z);
                s.Tube(ankle, knee, 0.061f, 0.074f, limbs, coat || outfit == Outfit.Shorts ? pants : skin);
                s.Tube(knee, new Vector3(x, 0.91f, 0), 0.086f, 0.103f, limbs, pants, true);
                s.Ball(new Vector3(x * 1.28f, 0.068f, z - 0.046f), new Vector3(0.16f, 0.15f, 0.29f), n, 4, shoe);

                bool wave = (ski && side < 0) || (outfit == Outfit.Wave && side > 0);
                bool grip = outfit == Outfit.Umbrella && side > 0;
                Vector3 shoulder = new Vector3(side * (width - 0.016f), 1.345f, 0);
                Vector3 elbow = new Vector3(side * (wave ? 0.43f : 0.294f), wave ? 1.53f : 1.09f, -0.04f);
                Vector3 hand = new Vector3(side * (wave ? 0.48f : 0.27f), wave ? 1.81f : 0.87f, -0.135f);
                if (grip) hand = new Vector3(0.232f, 1.18f, -0.232f);
                s.Ball(shoulder, new Vector3(0.184f, 0.18f, 0.19f), limbs, 4, shirt);
                s.Tube(shoulder, elbow, 0.094f, 0.072f, limbs, shirt, true);
                s.Tube(elbow, hand, 0.071f, 0.046f, limbs, coat ? shirt : skin);
                s.Ball(hand, new Vector3(0.116f, 0.154f, 0.12f), limbs, 4, ski ? pants : skin);
                if (tier >= 3)
                {
                    s.Ball(new Vector3(x * 1.1f, 1.62f, 0), new Vector3(0.048f, 0.079f, 0.055f), 5, 3, skin);
                }
            }

            if (tier >= 2)
            {
                s.Tube(new Vector3(0, 1.423f, 0), new Vector3(0, 1.47f, 0), 0.125f, 0.108f, n, trim, true);
                s.Box(0, 1.64f, -0.116f, 0.205f, ski ? 0.083f : 0.042f, 0.039f, new Color(0.065f, 0.11f, 0.16f));
                if (coat) s.Box(-0.062f, 1.07f, -0.142f, 0.034f, 0.64f, 0.025f, trim);
            }

            if (ski || outfit == Outfit.SunHat)
            {
                Color hat = ski ? shirt : new Color(0.94f, 0.80f, 0.52f);
                s.Tube(new Vector3(0, 1.711f, 0), new Vector3(0, 1.74f, 0), ski ? 0.155f : 0.26f, ski ? 0.15f : 0.235f, n + 4, hat, true);
                s.Tube(new Vector3(0, 1.74f, 0), new Vector3(0, 1.834f, 0), 0.145f, 0.104f, n + 4, hat, true);
                if (tier >= 2) s.Tube(new Vector3(0, 1.744f, 0), new Vector3(0, 1.775f, 0), 0.149f, 0.134f, n + 4, trim);
                if (ski) s.Ball(new Vector3(0, 1.865f, 0), new Vector3(0.122f, 0.122f, 0.122f), n, 4, trim);
            }

            if (outfit == Outfit.Umbrella) Canopy(s, tier, shirt, trim);
            return s.Done();
        }

        private static void Canopy(Shape s, int tier, Color cloth, Color light)
        {
            var dark = Shape.Of(new Color(0.17f, 0.19f, 0.29f), Shape.Gloss);
            s.Tube(new Vector3(0.232f, 1.01f, -0.232f), new Vector3(0.232f, 2.37f, -0.232f), 0.017f, 0.013f, 6, dark, true);
            int steps = tier + 1;
            Vector3 P(int k, int row)
            {
                float a = Mathf.Tau * k / (8 * steps), r = row / (float)steps;
                float sag = 0.038f * Mathf.Sin(Mathf.Pi * (k % steps) / steps);
                return new Vector3(0.232f + 0.75f * r * Mathf.Cos(a), 2.32f - (0.29f + sag) * r * r, -0.232f + 0.75f * r * Mathf.Sin(a));
            }

            for (int k = 0; k < 8 * steps; k++)
            {
                for (int row = 0; row < steps; row++)
                {
                    s.Quad(P(k, row), P(k, row + 1), P(k + 1, row + 1), P(k + 1, row), k / steps % 2 == 0 ? cloth : dark);
                }
                s.Bar(P(k, steps), P(k + 1, steps), 0.024f, light);
                if (tier == 3 && k % steps == 0) s.Bar(new Vector3(0.232f, 2.02f, -0.232f), P(k, steps - 1), 0.012f, dark);
            }
        }
    }
}
