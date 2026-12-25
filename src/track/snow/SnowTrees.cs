using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The mountain's spruces: real drooping branches with snow lying on them for close by, and
    /// ragged tiers in the same colours for further off. The needles are cut out in SpruceMaterial.
    /// </summary>
    public static class SnowTrees
    {
        private static readonly Color Needle = new Color(0.030f, 0.075f, 0.050f), Snow = new Color(0.80f, 0.85f, 0.93f);

        /// <summary>How far the branches reach at a height, 0 at the tip.</summary>
        private static float Reach(float wide, float low, float tall, float y) => wide * Mathf.Pow(Mathf.Clamp((tall - y) / (tall - low), 0.0f, 1.0f), 0.85f);

        /// <summary>Just the wood.</summary>
        public static Mesh Trunk(float tall, float thick)
        {
            var s = new Shape();
            s.Tube(new Vector3(0, -1.2f, 0), new Vector3(0, tall * 0.35f, 0), thick * 1.25f, thick * 0.75f, 7, new Color(0.115f, 0.075f, 0.055f));
            s.Tube(new Vector3(0, tall * 0.35f, 0), new Vector3(0, tall * 0.95f, 0), thick * 0.75f, 0.03f, 5, new Color(0.095f, 0.065f, 0.050f));
            return s.Done();
        }

        /// <summary>
        /// Whorls of branches, each a little roof: a spine that droops and lifts again at its tip, falling away to both
        /// sides. COLOR.a is how much snow lies on it. The top side is clockwise, so the shader can tell it from the underside.
        /// </summary>
        public static Mesh Branches(float tall, float wide, float low, int whorls, int around, float snow, int seed)
        {
            var random = new RandomNumberGenerator { Seed = (ulong)seed };
            var st = CoastKit.Begin();
            for (int w = 0; w < whorls; w++)
            {
                float f = w / (float)(whorls - 1), y = Mathf.Lerp(low, tall * 0.95f, Mathf.Pow(f, 0.9f));
                int count = f > 0.8f ? around - 2 : around;
                for (int k = 0; k < count; k++)
                {
                    float t = Mathf.Tau * (k + 0.5f * (w % 2)) / count + random.RandfRange(-0.22f, 0.22f), length = Mathf.Max(Reach(wide, low, tall, y), 0.30f) * random.RandfRange(0.82f, 1.14f);
                    var way = new Vector3(Mathf.Cos(t), 0.0f, Mathf.Sin(t));
                    var side = new Vector3(-way.Z, 0.0f, way.X);
                    float droop = Mathf.Lerp(0.42f, 0.10f, f) * random.RandfRange(0.8f, 1.2f), half = length * 0.40f + 0.10f, base_ = y + random.RandfRange(-0.12f, 0.12f);
                    float shade = random.RandfRange(0.80f, 1.12f), lies = Mathf.Clamp(snow + random.RandfRange(-0.18f, 0.18f), 0.0f, 1.0f);
                    // Out along the spine: how far, how much lower, and how wide.
                    var spine = new (float Out, float Down, float Wide)[] { (0.02f, 0.0f, 0.42f), (0.52f, 0.62f, 1.0f), (1.0f, 0.86f, 0.30f) };
                    Vector3 P(int j, int s) => way * (length * spine[j].Out) + side * (s * half * spine[j].Wide) + Vector3.Up * (base_ - length * droop * spine[j].Down - (s == 0 ? 0.0f : half * spine[j].Wide * 0.45f));
                    void Point(int j, int s)
                    {
                        st.SetNormal((Vector3.Up * 1.1f + way * 0.7f + side * s * 0.5f).Normalized());
                        st.SetUV(new Vector2(s, spine[j].Out));
                        st.SetColor(new Color(shade, shade, shade, lies));
                        st.AddVertex(P(j, s));
                    }

                    for (int j = 0; j < 2; j++)
                    {
                        Point(j, 0); Point(j + 1, 0); Point(j + 1, 1); Point(j, 0); Point(j + 1, 1); Point(j, 1);
                        Point(j, 0); Point(j + 1, -1); Point(j + 1, 0); Point(j, 0); Point(j, -1); Point(j + 1, -1);
                    }
                }
            }

            return st.Commit();
        }

        /// <summary>The whole tree for further off: ragged skirts, white where the snow lies and dark at the hem.</summary>
        public static Mesh Far(float tall, float wide, float low, float snow, int seed)
        {
            var random = new RandomNumberGenerator { Seed = (ulong)seed + 9 };
            var st = CoastKit.Begin();
            const int tiers = 7, points = 8;
            void Point(Vector3 p, Color c)
            {
                st.SetNormal((Vector3.Up * 0.9f + new Vector3(p.X, 0.0f, p.Z).Normalized()).Normalized());
                st.SetColor(new Color(c.R, c.G, c.B, 0.6f));
                st.AddVertex(p);
            }

            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Tau * k / 5.0f, b = Mathf.Tau * (k + 1) / 5.0f, r = wide * 0.09f;
                var wood = new Color(0.095f, 0.065f, 0.050f);
                Vector3 A = new Vector3(Mathf.Cos(a) * r, -1.2f, Mathf.Sin(a) * r), B = new Vector3(Mathf.Cos(b) * r, -1.2f, Mathf.Sin(b) * r), up = Vector3.Up * (low + 2.0f);
                Point(A, wood); Point(A + up, wood); Point(B + up, wood); Point(A, wood); Point(B + up, wood); Point(B, wood);
            }

            for (int tier = 0; tier < tiers; tier++)
            {
                float f = tier / (float)tiers, y = Mathf.Lerp(low, tall, f), step = (tall - low) / tiers, r = Mathf.Max(Reach(wide, low, tall, y), 0.3f), turn = tier * 0.9f + seed;
                var top = new Vector3(0.0f, y + step * 1.5f, 0.0f);
                Vector3 Rim(int k, float share, float down)
                {
                    float t = Mathf.Tau * (k % points) / points + turn, out_ = r * share * (k % 2 == 0 ? 1.08f : 0.74f);
                    return new Vector3(Mathf.Cos(t) * out_, y - r * down * (k % 2 == 0 ? 1.0f : 0.55f), Mathf.Sin(t) * out_);
                }

                for (int k = 0; k < points; k++)
                {
                    float shade = random.RandfRange(0.82f, 1.10f), white = Mathf.Clamp(snow + random.RandfRange(-0.25f, 0.2f), 0.0f, 1.0f);
                    Color hem = Needle * shade, lying = hem.Lerp(Snow * shade, white), high = hem.Lerp(Snow * shade, white * 0.45f);
                    Vector3 a = Rim(k, 1.0f, 0.36f), b = Rim(k + 1, 1.0f, 0.36f), c = Rim(k, 0.66f, 0.02f), d = Rim(k + 1, 0.66f, 0.02f);
                    Point(top, high); Point(d, lying); Point(c, lying);
                    Point(c, lying); Point(d, lying); Point(b, hem);
                    Point(c, lying); Point(b, hem); Point(a, hem);
                }
            }

            return st.Commit();
        }

        /// <summary>Needles cut out along both edges of a branch, with snow lying on its top side and none under it.</summary>
        public static ShaderMaterial SpruceMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap;
" + RoadSurface.Common + @"
varying vec3 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    float s = abs(UV.x), v = UV.y;
    // Twigs slant forward off the spine, each with a pointed tip.
    float twig = abs(fract(v * 6.5 - s * 1.5) - 0.5) * 2.0;
    if (s > 0.30 && twig < smoothstep(0.30, 1.0, s) * 0.95) discard;
    float n = texture(wear, world.xz * 0.21 + world.y * 0.13).r * 0.55 + texture(grain, world.xz * 0.9 + world.y * 0.4).g * 0.45;
    bool over = FRONT_FACING;
    float lies = over ? smoothstep(1.10, 0.85, s * 0.62 + n * 0.75 + (1.0 - COLOR.a) * 0.75) * smoothstep(0.0, 0.18, v) : 0.0;
    vec3 green = mix(vec3(0.018, 0.050, 0.034), vec3(0.055, 0.130, 0.075), s * 0.6 + twig * 0.4) * COLOR.rgb * mix(0.55, 1.0, smoothstep(0.0, 0.6, v)) * (over ? 1.0 : 0.6);
    vec3 snow = vec3(0.80, 0.84, 0.90) * mix(0.88, 1.04, n) * mix(0.75, 1.0, smoothstep(0.0, 0.5, v));
    ALBEDO = mix(green, snow, lies);
    BACKLIGHT = green * 0.8 * (1.0 - lies);
    ROUGHNESS = 0.9;
    SPECULAR = 0.12;
    if (!FRONT_FACING) NORMAL = -NORMAL;
}");
        }
    }
}
