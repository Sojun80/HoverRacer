using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The shapes of the forest's trees. A trunk is a closed, solid shape seen from outside, with
    /// roots at its foot, folds in its bark and real branches. Its triangles have to go clockwise seen
    /// from outside: the other way round the near side isn't drawn, and you look into a hollow tree
    /// whose far side seems to turn with you. tools/test/Solid.cs.txt checks that.
    /// </summary>
    public static class ForestTrees
    {
        private static float[] Heights(float tall) => new[] { -3.0f, 0.0f, 0.7f, 1.6f, 2.8f, 4.5f, 7.0f, 11.0f, 17.0f, tall * 0.4f, tall * 0.62f, tall * 0.84f, tall };

        /// <summary>The trunk's radius going up, before roots and folds.</summary>
        private static float Round(float radius, float tall, float y)
        {
            float thin = 1.0f - 0.72f * y / tall, point = Mathf.Clamp((tall - y) / (tall * 0.16f), 0.0f, 1.0f);
            return radius * thin * point * (1.0f + 0.55f * Mathf.Exp(-y / (radius * 0.85f)));
        }

        private static float RootShare(float radius, float y) => 0.36f * Mathf.Exp(-y / (radius * 0.95f));
        private const float FoldShare = 0.065f;

        /// <summary>Roots and folds, as a share of the radius: 0 on average.</summary>
        private static float Swell(float radius, float y, float t, int seed)
        {
            float wander = 0.35f * Mathf.Sin(y * 0.13f + seed);
            float root = (Mathf.Sqrt(Mathf.Abs(Mathf.Cos(t * 3.5f + seed + 0.5f * Mathf.Sin(t * 2.0f + seed)))) * 2.0f - 1.2f) * 0.8f + Mathf.Sin(t * 3.0f + seed * 2.3f) * 0.2f;
            float fold = Mathf.Sin(t * 11.0f + seed * 1.7f + wander) * 0.6f + Mathf.Sin(t * 7.0f - seed + wander * 1.6f) * 0.4f;
            return RootShare(radius, y) * root + FoldShare * fold;
        }

        /// <summary>Draws the widest roots in, so none reaches past the part a car bumps into.</summary>
        private static float Within(float solid, float r)
        {
            float from = solid * 0.7f, room = solid - from;
            return r <= from ? r : from + room * (1.0f - Mathf.Exp(-(r - from) / room));
        }

        /// <summary>How far a trunk's bark reaches at most, for the camera to keep out of.</summary>
        public static CameraTrunks.Outline Outline(float radius, float tall, float solid)
        {
            float[] heights = Heights(tall);
            return new CameraTrunks.Outline(heights, System.Array.ConvertAll(heights, h =>
            {
                float y = Mathf.Max(h, 0.0f);
                return Within(solid, Round(radius, tall, y) * (1.0f + RootShare(radius, y) + FoldShare));
            }));
        }

        /// <summary>
        /// A trunk with its branches. `solid` is the radius a car bumps into, `round` how many sides it has. The bark's
        /// coordinates are about metres, and go a whole number of tens round, so its texture has no seam.
        /// </summary>
        public static Mesh Trunk(float radius, float tall, float solid, int seed, int round, List<Bough> boughs, int stubs)
        {
            float[] heights = Heights(tall);
            Vector3 P(int j, int k)
            {
                float y = Mathf.Max(heights[j], 0.0f), t = Mathf.Tau * (k % round) / round;
                float r = Within(solid, Round(radius, tall, y) * (1.0f + Swell(radius, y, t, seed)));
                return new Vector3(Mathf.Cos(t) * r, heights[j], Mathf.Sin(t) * r);
            }

            float sides = Mathf.Max(Mathf.Round(radius * Mathf.Tau / 10.0f), 1.0f) * 10.0f;
            int last = heights.Length - 1;
            var st = CoastKit.Begin();
            void Point(int j, int k)
            {
                Vector3 p = P(j, k), outward = new Vector3(p.X, 0.0f, p.Z), along = P(j, k + 1) - P(j, k + round - 1), up = P(Mathf.Min(j + 1, last), k) - P(Mathf.Max(j - 1, 0), k);
                float t = Mathf.Tau * (k % round) / round, y = Mathf.Max(heights[j], 0.0f);
                Vector3 n = j == last ? Vector3.Up : up.Cross(along).Normalized();
                if (j < last && n.Dot(outward) < 0.0f) n = -n;
                float shade = 1.0f + Swell(radius, y, t, seed) * 1.9f; // darker down between the roots and folds
                st.SetNormal(n);
                st.SetUV(new Vector2(k / (float)round * sides, heights[j]));
                st.SetColor(new Color(shade, shade, shade));
                st.AddVertex(p);
            }

            for (int j = 0; j < last; j++)
            {
                for (int k = 0; k < round; k++)
                {
                    Point(j, k); Point(j + 1, k + 1); Point(j + 1, k);
                    if (j == last - 1) { Point(j, k); Point(j, k + 1); Point(j + 1, k + 1); continue; }
                    Point(j, k); Point(j, k + 1); Point(j + 1, k + 1);
                }
            }

            // Broken-off branches lower down, then the ones that carry the needles.
            var random = new RandomNumberGenerator { Seed = (ulong)seed + 60 };
            for (int i = 0; i < stubs; i++)
            {
                float y = tall * random.RandfRange(0.17f, 0.42f), t = random.Randf() * Mathf.Tau, r = Round(radius, tall, y);
                var way = new Vector3(Mathf.Cos(t), random.RandfRange(-0.25f, 0.2f), Mathf.Sin(t));
                Limb(st, way * r * 0.8f + Vector3.Up * y, way * (r + radius * random.RandfRange(0.35f, 1.1f)) + Vector3.Up * y, radius * 0.09f, radius * 0.045f);
            }

            foreach (Bough b in boughs) Limb(st, b.From, b.To, b.Thick, b.Thick * 0.25f);
            st.GenerateTangents();
            return st.Commit();
        }

        private static void Limb(SurfaceTool st, Vector3 a, Vector3 b, float r0, float r1)
        {
            const int sides = 5;
            Vector3 z = (b - a).Normalized(), x = z.Cross(Vector3.Up).Normalized(), y = z.Cross(x);
            float length = a.DistanceTo(b);
            void Point(float share, int k)
            {
                float t = Mathf.Tau * k / sides;
                Vector3 n = x * Mathf.Cos(t) + y * Mathf.Sin(t);
                st.SetNormal(n);
                st.SetUV(new Vector2(k * 2.0f, 30.0f + share * length));
                st.SetColor(new Color(0.8f, 0.8f, 0.8f));
                st.AddVertex(a.Lerp(b, share) + n * Mathf.Lerp(r0, r1, share));
            }

            for (int k = 0; k < sides; k++)
            {
                Point(0, k); Point(1, k); Point(1, k + 1);
                Point(0, k); Point(1, k + 1); Point(0, k + 1);
            }
        }

        /// <summary>One branch of a crown, from inside the trunk to its tip.</summary>
        public record struct Bough(Vector3 From, Vector3 To, float Thick);

        /// <summary>Branches all round, longest low down and shorter toward the top, hanging a little.</summary>
        public static List<Bough> Boughs(int count, float radius, float tall, float reach, float low, int seed)
        {
            var random = new RandomNumberGenerator { Seed = (ulong)seed };
            var boughs = new List<Bough>();
            for (int i = 0; i < count; i++)
            {
                // Round the trunk by the golden angle, so no side is bare.
                float f = (i + random.Randf()) / count, t = i * 2.39996f + random.RandfRange(-0.4f, 0.4f), y = Mathf.Lerp(low, tall * 0.97f, f);
                float length = reach * (1.0f - 0.80f * f) * random.RandfRange(0.70f, 1.12f);
                var way = new Vector3(Mathf.Cos(t), 0.0f, Mathf.Sin(t));
                float droop = Mathf.Lerp(-0.30f, 0.25f, f) + random.RandfRange(-0.08f, 0.08f);
                boughs.Add(new Bough(way * Round(radius, tall, y) * 0.7f + Vector3.Up * y, way * length + Vector3.Up * (y + length * droop), radius * Mathf.Lerp(0.085f, 0.03f, f)));
            }

            return boughs;
        }

        /// <summary>Sprays of needles along every branch, out to both sides and over its tip.</summary>
        public static Mesh Crown(List<Bough> boughs, int sprays, float size, int seed)
        {
            var random = new RandomNumberGenerator { Seed = (ulong)seed + 11 };
            var st = CoastKit.Begin();
            foreach (Bough bough in boughs)
            {
                Vector3 along = (bough.To - bough.From).Normalized(), side = along.Cross(Vector3.Up).Normalized();
                float scale = Mathf.Clamp(bough.From.DistanceTo(bough.To) / (size * 3.0f), 0.55f, 1.2f);
                for (int n = 0; n < sprays; n++)
                {
                    bool tip = n == sprays - 1;
                    float f = tip ? 0.92f : Mathf.Lerp(0.30f, 0.88f, n / Mathf.Max(sprays - 2.0f, 1.0f)), s = size * scale * random.RandfRange(0.8f, 1.2f);
                    Vector3 root = bough.From.Lerp(bough.To, f);
                    Vector3 way = (along * (tip ? 1.0f : 0.75f) + side * (tip ? 0.0f : (n % 2 == 0 ? 1.0f : -1.0f)) + Vector3.Down * random.RandfRange(0.12f, 0.40f)).Normalized();
                    Vector3 across = way.Cross(Vector3.Up).Normalized().Rotated(way, random.RandfRange(-0.5f, 0.5f)) * s * 0.62f;
                    Vector3 normal = (Vector3.Up * 1.3f + new Vector3(along.X, 0.0f, along.Z)).Normalized();
                    float shade = random.RandfRange(0.78f, 1.12f) * Mathf.Lerp(0.72f, 1.0f, f); // darker in by the trunk
                    foreach (var (u, v) in new[] { (0, 0), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1) })
                    {
                        st.SetNormal(normal);
                        st.SetUV(new Vector2(u, v));
                        st.SetColor(new Color(shade, shade, shade));
                        st.AddVertex(root + way * s * v * 2.0f + across * (u * 2 - 1));
                    }
                }
            }

            return st.Commit();
        }

        /// <summary>The simple version for further off: the same trunk with fewer sides, and drooping tiers of needles. Slightly slimmer, so its shadow stays off the full one.</summary>
        public static Mesh Far(float radius, float tall, float solid, float reach, float low, Color green, int seed)
        {
            var random = new RandomNumberGenerator { Seed = (ulong)seed + 30 };
            var st = CoastKit.Begin();
            const int round = 10, tiers = 8, points = 10;
            float[] rings = { -3.0f, 0.0f, 1.6f, 4.5f, 11.0f, tall * 0.4f, tall * 0.96f };
            void Point(int j, int k)
            {
                float t = Mathf.Tau * k / round, y = Mathf.Max(rings[j], 0.0f), shade = k % 2 == 0 ? 1.12f : 0.86f;
                var n = new Vector3(Mathf.Cos(t), 0.0f, Mathf.Sin(t));
                st.SetNormal(n);
                st.SetColor(new Color(0.150f * shade, 0.056f * shade, 0.026f * shade, 0.0f));
                st.AddVertex(n * Within(solid, Round(radius, tall, y)) * 0.95f + Vector3.Up * rings[j]);
            }

            for (int j = 0; j < rings.Length - 1; j++)
            {
                for (int k = 0; k < round; k++)
                {
                    Point(j, k); Point(j + 1, k + 1); Point(j + 1, k);
                    Point(j, k); Point(j, k + 1); Point(j + 1, k + 1);
                }
            }

            for (int tier = 0; tier < tiers; tier++)
            {
                float f = tier / (float)tiers, y = Mathf.Lerp(low, tall, f), step = (tall - low) / tiers, r = reach * (1.0f - 0.78f * f);
                Vector3 Rim(int k)
                {
                    float t = Mathf.Tau * k / points + tier * 1.3f, out_ = (k % 2 == 0 ? 1.0f : 0.52f) * (0.85f + 0.3f * Mathf.PosMod(k * 0.37f + tier * 0.61f, 1.0f));
                    return new Vector3(Mathf.Cos(t) * r * out_, y - r * 0.30f * out_, Mathf.Sin(t) * r * out_);
                }

                for (int k = 0; k < points; k++)
                {
                    float shade = random.RandfRange(0.7f, 1.2f);
                    foreach (Vector3 p in new[] { new Vector3(0.0f, y + step * 1.25f, 0.0f), Rim(k), Rim(k == points - 1 ? 0 : k + 1) })
                    {
                        st.SetNormal((Vector3.Up * 1.2f + new Vector3(p.X, 0.0f, p.Z).Normalized()).Normalized());
                        st.SetColor(new Color(green.R * shade, green.G * shade, green.B * shade, 1.0f));
                        st.AddVertex(p);
                    }
                }
            }

            return st.Commit();
        }
    }
}
