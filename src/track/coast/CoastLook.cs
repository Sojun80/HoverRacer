using Godot;

namespace HoverRacer
{
    /// <summary>Light, sky and shaders for Coast tracks: a bright mid-morning by the sea.</summary>
    public static partial class CoastScenery
    {
        public const float SunEnergy = 1.02f;
        public static readonly Color SunColor = new Color(1.0f, 0.95f, 0.86f);
        public static readonly Vector3 SunAngle = new Vector3(-48.0f, 145.0f, 0.0f);
        public static readonly Color HazeColor = new Color(0.66f, 0.83f, 0.93f);
        public static readonly Color DeepColor = new Color(0.015f, 0.27f, 0.38f); // looking through the water
        private static readonly Color SandColor = new Color(0.95f, 0.87f, 0.72f);
        public const float ClearHaze = 0.00042f;

        /// <summary>Direction toward the sun.</summary>
        private static Vector3 ToSun => Basis.FromEuler(SunAngle * (Mathf.Pi / 180.0f)).Z;

        public static Godot.Environment MakeEnvironment()
        {
            return new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky,
                Sky = new Sky { SkyMaterial = SkyMaterial(), RadianceSize = Sky.RadianceSizeEnum.Size32, ProcessMode = Sky.ProcessModeEnum.Quality },
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.80f, 0.86f, 0.95f),
                AmbientLightEnergy = 0.66f,
                ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
                TonemapMode = Godot.Environment.ToneMapper.Linear, // the others wash out the blues and pastels
                AdjustmentEnabled = true,
                AdjustmentSaturation = 1.22f,
                AdjustmentContrast = 1.04f,
                FogEnabled = true,
                FogDensity = ClearHaze,
                FogLightColor = HazeColor,
                FogSkyAffect = 0.0f,
            };
        }

        /// <summary>Blue overhead, pale at the horizon, a soft sun and a few flat-bottomed clouds. It never moves, so it is drawn cheaply.</summary>
        private static Material SkyMaterial()
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type sky;
uniform vec3 haze : source_color;
uniform vec3 sun;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}
float cloud(vec2 p) { return noise(p) * 0.52 + noise(p * 2.3 + 5.0) * 0.28 + noise(p * 5.1 + 9.0) * 0.14 + noise(p * 11.0) * 0.06; }
void sky() {
    float h = max(EYEDIR.y, 0.0);
    vec3 c = mix(haze, vec3(0.16, 0.45, 0.80), smoothstep(0.0, 0.30, h));
    c = mix(c, vec3(0.035, 0.20, 0.58), smoothstep(0.18, 0.95, h));
    float toward = max(dot(EYEDIR, sun), 0.0);
    c += vec3(1.0, 0.86, 0.62) * (pow(toward, 900.0) * 3.0 + pow(toward, 24.0) * 0.16);
    vec2 at = EYEDIR.xz / (h + 0.16) * 1.15 + vec2(3.0, 1.0);
    float thick = cloud(at), lit = cloud(at + sun.xz * 0.10);
    float cover = smoothstep(0.53, 0.70, thick) * smoothstep(0.015, 0.10, h) * (1.0 - smoothstep(0.55, 0.9, h));
    vec3 white = mix(vec3(0.66, 0.74, 0.84), vec3(1.0, 0.99, 0.96), clamp(0.75 + (thick - lit) * 3.5, 0.0, 1.0));
    c = mix(c, white, cover * 0.88);
    COLOR = c;
}" } };
            material.SetShaderParameter("haze", HazeColor);
            material.SetShaderParameter("sun", ToSun);
            return material;
        }

        public static Material RoadMaterial()
        {
            // Pale tarmac with soft cross bands for a sense of speed and a broken white centre line.
            const int w = 64, h = 64;
            var img = Image.CreateEmpty(w, h, false, Image.Format.Rgb8);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = y < h / 2 ? new Color(0.36f, 0.38f, 0.42f) : new Color(0.41f, 0.43f, 0.47f);
                    if ((x == w / 2 || x == w / 2 - 1) && y < h / 2) c = new Color(0.93f, 0.93f, 0.90f);
                    img.SetPixel(x, y, c);
                }
            }

            img.GenerateMipmaps();
            return new StandardMaterial3D
            {
                AlbedoTexture = ImageTexture.CreateFromImage(img),
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
                Roughness = 0.9f,
                EmissionEnabled = true, // a little light of its own, so the road reads in tunnels and shade
                EmissionTexture = ImageTexture.CreateFromImage(img),
                EmissionEnergyMultiplier = 0.22f,
            };
        }

        /// <summary>A tileable normal map of small waves, used by the sea and by the light patterns on the sea bed.</summary>
        private static ImageTexture WaveTexture()
        {
            const int size = 128;
            var height = new float[size * size];
            var random = new System.Random(5);
            for (int k = 0; k < 26; k++)
            {
                // Whole numbers of waves across the tile, so its edges meet.
                int fx = random.Next(-7, 8), fz = random.Next(-7, 8);
                if (fx == 0 && fz == 0) continue;
                float phase = (float)random.NextDouble() * Mathf.Tau, tall = 1.0f / (1.0f + Mathf.Sqrt(fx * fx + fz * fz));
                for (int z = 0; z < size; z++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        height[z * size + x] += Mathf.Sin((fx * x + fz * z) * Mathf.Tau / size + phase) * tall;
                    }
                }
            }

            var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
            for (int z = 0; z < size; z++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = height[z * size + (x + 1) % size] - height[z * size + (x + size - 1) % size];
                    float dz = height[((z + 1) % size) * size + x] - height[((z + size - 1) % size) * size + x];
                    img.SetPixel(x, z, new Color(0.5f + dx * 0.55f, 0.5f + dz * 0.55f, Mathf.Clamp(0.5f + height[z * size + x] * 0.12f, 0.0f, 1.0f), 1.0f));
                }
            }

            img.GenerateMipmaps();
            return ImageTexture.CreateFromImage(img);
        }

        private static ImageTexture _waves;
        private static ImageTexture Waves => _waves ??= WaveTexture();

        /// <summary>
        /// The sea. Opaque and unlit, so it costs little: its colour comes from
        /// how deep the water is there, the sky it reflects and the sun's
        /// glitter. From below it is a bright, moving ceiling.
        /// </summary>
        private static Material SeaMaterial(CoastTerrain land)
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
uniform sampler2D waves : repeat_enable, filter_linear_mipmap;
uniform sampler2D depth_map : repeat_disable, filter_linear;
uniform vec2 low;
uniform vec2 high;
global uniform vec3 haze;
global uniform vec3 sun;
global uniform vec3 unlit;
global uniform vec3 glint;
uniform vec3 deep_water : source_color;
uniform float detail = 0.0;
varying vec3 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    vec3 away = world - CAMERA_POSITION_WORLD;
    float distance_to = length(away);
    vec3 look = away / distance_to;
    vec2 p = world.xz;
    vec3 a = texture(waves, p / 46.0 + TIME * vec2(0.011, 0.007)).xyz;
    vec3 b = texture(waves, p / 17.0 - TIME * vec2(0.016, 0.021)).xyz;
    vec3 c = texture(waves, p / 190.0 + TIME * vec2(-0.003, 0.004)).xyz;
    vec2 slope = (a.xy - 0.5) + (b.xy - 0.5) * 0.7 + (c.xy - 0.5) * 1.2;
    float fine = 0.0;
    if (detail > 0.01) {
        // Higher detail: small ripples close by, fading with distance.
        vec3 r = texture(waves, p / 5.5 + TIME * vec2(0.05, -0.035)).xyz;
        vec3 r2 = texture(waves, p / 2.3 - TIME * vec2(0.07, 0.06)).xyz;
        fine = detail * (1.0 - smoothstep(40.0, 220.0, distance_to));
        slope += ((r.xy - 0.5) * 0.55 + (r2.xy - 0.5) * 0.35) * fine;
    }
    if (CAMERA_POSITION_WORLD.y < world.y) {
        // From underneath: brightest overhead, gone into the blue further off.
        float up = clamp(look.y, 0.0, 1.0);
        float shimmer = smoothstep(0.52, 0.80, a.z * 0.5 + b.z * 0.5 + slope.x * 0.25);
        vec3 light = mix(vec3(0.03, 0.36, 0.46), vec3(0.34, 0.86, 0.90), smoothstep(0.2, 0.95, up)) + vec3(0.42, 0.50, 0.44) * shimmer * up;
        ALBEDO = mix(light, deep_water, 1.0 - exp(-distance_to * 0.011)) * mix(unlit, vec3(1.0), 0.12);
    } else {
        vec2 uv = (p - low) / (high - low);
        float outside = max(max(-uv.x, uv.x - 1.0), max(-uv.y, uv.y - 1.0));
        float depth = outside > 0.0 ? 1.0 : texture(depth_map, uv).r;
        vec3 normal = normalize(vec3(-slope.x * 0.34, 1.0, -slope.y * 0.34));
        float facing = max(-dot(look, normal), 0.0);
        float mirror = 0.03 + 0.62 * pow(1.0 - facing, 5.0);
        vec3 water = mix(vec3(0.30, 0.80, 0.74), vec3(0.03, 0.50, 0.60), smoothstep(0.05, 0.45, depth));
        water = mix(water, vec3(0.008, 0.19, 0.40), smoothstep(0.35, 1.0, depth));
        water *= 0.90 + 0.35 * (c.z - 0.5) + 0.25 * (a.z - 0.5);
        water *= unlit;
        vec3 back = reflect(look, normal);
        vec3 sky = mix(haze, vec3(0.13, 0.42, 0.80) * unlit, smoothstep(0.0, 0.45, back.y));
        vec3 result = mix(water, sky, mirror);
        result += vec3(1.0, 0.93, 0.78) * glint * pow(max(dot(back, sun), 0.0), 190.0) * 1.5;
        if (detail > 0.01) {
            // Glitter where ripples catch the sun, and a brighter sky in the waves facing away from it.
            float spark = pow(max(dot(back, sun), 0.0), 900.0) * 6.0 * detail;
            result += vec3(1.0, 0.96, 0.85) * glint * spark;
            result = mix(result, sky * 1.08, mirror * 0.35 * detail);
            float crest = smoothstep(0.62, 0.82, a.z * 0.6 + b.z * 0.4) * 0.10 * fine;
            result += crest * unlit;
        }
        // Surf: two broken white lines that wash in and out along the shore.
        float wash = depth * 14.0 + sin(TIME * 0.7 + p.x * 0.05 + p.y * 0.04) * 0.22 + (b.z - 0.5) * 1.3;
        float foam = smoothstep(0.42, 0.10, wash) + 0.55 * smoothstep(0.18, 0.0, abs(wash - 1.15));
        result = mix(result, vec3(0.96, 0.99, 0.98) * unlit, clamp(foam, 0.0, 1.0) * 0.85 * (1.0 - smoothstep(300.0, 700.0, distance_to)));
        ALBEDO = result;
    }
}" } };
            material.SetShaderParameter("waves", Waves);
            material.SetShaderParameter("depth_map", land.DepthTexture());
            material.SetShaderParameter("low", land.Min);
            material.SetShaderParameter("high", land.Max);
            material.SetShaderParameter("deep_water", DeepColor);
            material.SetShaderParameter("detail", SceneryDetail.Level);
            _sea = material;
            return material;
        }

        private static ShaderMaterial _sea;

        /// <summary>Ripples and glints on the sea follow the detail slider.</summary>
        public static void SetSeaDetail(float level)
        {
            _sea?.SetShaderParameter("detail", level);
        }

        /// <summary>Sand, grass and pale cliffs above the water; a sunlit sandy bed fading into blue below it.</summary>
        private static ShaderMaterial LandMaterial(float sea)
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode diffuse_lambert, specular_disabled;
uniform sampler2D waves : repeat_enable, filter_linear_mipmap;
global uniform vec3 unlit;
uniform float sea;
uniform float detail = 0.0;
uniform vec3 deep_water : source_color;
varying vec3 world;
varying vec3 up;
" + Turf + @"
void vertex() { world = VERTEX; up = NORMAL; }
void fragment() {
    vec3 grain = texture(waves, world.xz / 37.0).xyz, broad = texture(waves, world.xz / 151.0).xyz;
    float height = world.y - sea;
    vec3 sand = vec3(0.80, 0.66, 0.44) * (0.94 + 0.22 * (grain.z - 0.5));
    if (height < -0.6) {
        vec3 bed = mix(sand * vec3(0.55, 0.85, 0.80), vec3(0.10, 0.34, 0.27), smoothstep(0.52, 0.66, broad.z + (grain.z - 0.5) * 0.4));
        // Sunlight focused by the waves overhead.
        float light = texture(waves, world.xz / 23.0 + TIME * 0.02).z + texture(waves, world.xz / 31.0 - TIME * 0.017).z;
        bed *= 0.75 + 0.9 * smoothstep(0.98, 1.22, light);
        float far = 1.0 - exp(-length(VERTEX) * 0.011);
        ALBEDO = vec3(0.0);
        EMISSION = mix(bed, deep_water, far) * mix(unlit, vec3(1.0), 0.12);
    } else {
        vec3 grass = mix(vec3(0.13, 0.23, 0.07), vec3(0.30, 0.30, 0.11), smoothstep(0.35, 0.65, broad.z + (grain.z - 0.5) * 0.5));
        if (detail > 0.0) {
            float small = texture(waves, world.zx / 9.0).z, fine = texture(waves, world.xz / 2.3).z;
            grass = turf(broad.z, grain.z, small) * (0.76 + 0.48 * smoothstep(0.30, 0.70, fine));
        }
        vec3 rock = vec3(0.60, 0.51, 0.39) * (0.80 + 0.5 * texture(waves, vec2(world.x + world.z, world.y * 2.6) / 29.0).z);
        float steep = 1.0 - normalize(up).y;
        vec3 ground = mix(grass, sand, COLOR.r);
        ground = mix(ground, rock, smoothstep(0.16, 0.34, steep) * (1.0 - COLOR.r * 0.7));
        ground = mix(sand * vec3(0.74, 0.70, 0.66), ground, smoothstep(0.2, 1.6, height)); // wet at the water's edge
        ALBEDO = ground;
    }
}" } };
            material.SetShaderParameter("waves", Waves);
            material.SetShaderParameter("sea", sea);
            material.SetShaderParameter("deep_water", DeepColor);
            return material;
        }

        /// <summary>
        /// House and hotel fronts worked out from position, so there are no
        /// textures. The colour's alpha picks the kind: 0 to 0.2 an old town
        /// house, 0.2 to 0.4 a beach hotel, 0.4 to 0.6 the Grand Hotel, more
        /// than that plain wall. Far off, windows fade to their average tone.
        /// </summary>
        private static Material FrontMaterial()
        {
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode diffuse_lambert, specular_disabled;
global uniform float windows;
varying vec3 local;
varying vec3 size;
varying flat vec3 face;
varying flat vec4 tint;
varying flat float seed;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float box(float v, float a, float b, float soft) { return smoothstep(a - soft, a + soft, v) * (1.0 - smoothstep(b - soft, b + soft, v)); }
void vertex() {
    size = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
    local = (VERTEX + 0.5) * size;
    face = NORMAL;
    tint = COLOR;
    seed = fract(dot(MODEL_MATRIX[3].xz, vec2(0.137, 0.271)));
}
void fragment() {
    vec3 wall = pow(tint.rgb, vec3(2.2));
    wall = max(mix(vec3(dot(wall, vec3(0.3, 0.6, 0.1))), wall, tint.a < 0.2 ? 1.35 : 1.15), vec3(0.0));
    vec3 c = wall;
    float pane = 0.0;
    if (abs(face.y) < 0.5 && tint.a < 0.6) {
        bool sideways = abs(face.x) > 0.5;
        float wide = sideways ? size.z : size.x, along = sideways ? local.z : local.x;
        float y = size.y - local.y; // down from the roof, so floors line up with it
        vec3 dark = vec3(0.035, 0.075, 0.11);
        float blur;
        if (tint.a < 0.2) {
            float n = max(floor(wide / 3.1), 1.0), bay = wide / n, tall = 3.4;
            vec2 cell = vec2(along / bay, (y - 0.7) / tall), id = floor(cell), f = fract(cell) * vec2(bay, tall);
            vec2 aa = clamp(vec2(fwidth(along), fwidth(y)) * 0.6, vec2(0.01), vec2(2.0));
            blur = clamp(max(aa.x, aa.y) * 1.1 - 0.15, 0.0, 1.0);
            float m = bay * 0.5;
            float window = box(f.x, m - 0.48, m + 0.48, aa.x) * box(f.y, 0.75, 2.45, aa.y);
            float shutter = box(abs(f.x - m), 0.52, 1.02, aa.x) * box(f.y, 0.70, 2.50, aa.y);
            float sill = box(f.x, m - 0.7, m + 0.7, aa.x) * box(f.y, 2.5, 2.68, aa.y);
            float pick = hash(vec2(floor(seed * 91.0), 3.0));
            vec3 paint = pick < 0.35 ? vec3(0.05, 0.22, 0.17) : (pick < 0.7 ? vec3(0.07, 0.22, 0.40) : vec3(0.40, 0.13, 0.07));
            float on = step(0.0, y - 0.7);
            vec3 fine = mix(c, paint, shutter * on);
            fine = mix(fine, dark + vec3(0.10, 0.16, 0.20) * step(0.6, hash(id + seed * 40.0)), window * on);
            fine = mix(fine, vec3(0.80), sill * on);
            pane = mix(window * on, 0.15, blur) * step(0.5, mix(hash(id + seed * 40.0 + 7.0), 1.0, blur));
            c = mix(fine, mix(c, paint * 0.6 + dark * 0.4, 0.30), blur);
        } else if (tint.a < 0.4) {
            // Rounded-era beach hotel: long window bands, white ledges and a tall fin of colour.
            float tall = 3.6, f = fract((y - 1.6) / tall) * tall;
            vec2 aa = clamp(vec2(fwidth(along), fwidth(y)) * 0.6, vec2(0.01), vec2(2.0));
            blur = clamp(aa.y * 0.9 - 0.15, 0.0, 1.0);
            float inner = box(along, 1.4, wide - 1.4, aa.x), on = step(1.6, y);
            float bars = box(fract(along / 1.5) * 1.5, 0.0, 0.12, aa.x);
            float band = box(f, 1.0, 2.6, aa.y) * inner * on;
            float ledge = box(f, 2.65, 3.05, aa.y) * on;
            vec3 fine = mix(c, mix(vec3(0.05, 0.17, 0.23), vec3(0.75), bars * (1.0 - blur)), band);
            fine = mix(fine, vec3(0.86), ledge);
            pane = mix(band * (1.0 - bars), 0.18, blur) * step(0.5, mix(hash(vec2(floor(along / 3.0), floor((y - 1.6) / tall)) + seed * 40.0), 1.0, blur));
            c = mix(fine, mix(c, vec3(0.30, 0.40, 0.44), 0.42), blur);
            float mid = wide * mix(0.30, 0.70, step(0.5, seed));
            vec3 accent = seed < 0.33 ? vec3(0.85, 0.20, 0.25) : (seed < 0.66 ? vec3(0.02, 0.42, 0.46) : vec3(0.90, 0.45, 0.10));
            c = mix(c, vec3(0.88), box(along, mid - 2.2, mid + 2.2, aa.x));
            c = mix(c, accent, box(abs(along - mid), 0.35, 0.95, aa.x) * step(2.0, y));
        } else {
            // The Grand Hotel: tall arched windows, balconies and stone courses.
            float n = max(floor(wide / 4.4), 1.0), bay = wide / n, tall = 5.6;
            vec2 f = vec2(fract(along / bay) * bay, fract((y - 1.8) / tall) * tall);
            vec2 aa = clamp(vec2(fwidth(along), fwidth(y)) * 0.6, vec2(0.01), vec2(2.0));
            blur = clamp(max(aa.x, aa.y) * 0.8 - 0.12, 0.0, 1.0);
            float m = bay * 0.5, on = step(1.8, y);
            float arch = 1.0 - smoothstep(0.98 - aa.x, 0.98 + aa.x, length(vec2(f.x - m, min(f.y - 1.9, 0.0))));
            float window = max(arch * step(f.y, 1.95), box(f.x, m - 0.98, m + 0.98, aa.x) * box(f.y, 1.9, 4.4, aa.y));
            float rail = box(f.x, m - 1.5, m + 1.5, aa.x) * box(f.y, 3.6, 4.5, aa.y) * step(0.35, fract(along * 2.6));
            float course = box(f.y, 5.0, 5.4, aa.y);
            vec3 fine = mix(c, vec3(0.05, 0.12, 0.17), window * on);
            fine = mix(fine, vec3(0.90, 0.86, 0.74), rail * on * 0.8);
            fine = mix(fine, vec3(0.92, 0.90, 0.84), course * on);
            pane = mix(window * on, 0.15, blur) * step(0.35, mix(hash(vec2(floor(along / bay), floor((y - 1.8) / tall)) + seed * 40.0), 1.0, blur));
            c = mix(fine, mix(c, vec3(0.20, 0.24, 0.26), 0.25), blur);
        }
        c *= mix(0.80, 1.0, smoothstep(size.y, size.y - 6.0, y)); // a little darker at the foot
    }
    ALBEDO = c * 0.76;
    EMISSION = vec3(1.0, 0.60, 0.26) * pane * windows * 0.9;
}" } };
        }

        /// <summary>Palm leaves and flags: painted, and swaying a little in the breeze (alpha = how much).</summary>
        private static Material SwayMaterial()
        {
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_disabled;
varying vec3 tint;
void vertex() {
    float phase = dot(MODEL_MATRIX[3].xz, vec2(0.13, 0.17));
    VERTEX.x += sin(TIME * 1.7 + phase) * 0.35 * COLOR.a;
    VERTEX.y += sin(TIME * 2.3 + phase * 1.7 + VERTEX.x) * 0.16 * COLOR.a;
    tint = pow(COLOR.rgb, vec3(2.2));
}
void fragment() { ALBEDO = tint; }" } };
        }

        /// <summary>Fish and weed seen through the glass: lit by the water, fading into it.</summary>
        private static Material SeaLifeMaterial()
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
global uniform vec3 unlit;
uniform vec3 deep_water : source_color;
varying vec3 tint;
void vertex() {
    float phase = dot(MODEL_MATRIX[3].xyz, vec3(0.31, 0.7, 0.23));
    float moving = COLOR.a;
    if (moving > 0.9) {
        // A fish: swims a slow circle, tail wagging.
        float turn = TIME * 0.35 + phase;
        VERTEX.x += sin(VERTEX.z * 2.2 - TIME * 7.0 + phase) * 0.10 * clamp(VERTEX.z + 0.5, 0.0, 1.0);
        mat2 spin = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn)));
        VERTEX.xz = spin * (VERTEX.xz + vec2(9.0, 0.0));
        VERTEX.y += sin(TIME * 0.6 + phase) * 0.8;
    } else {
        VERTEX.x += sin(TIME * 0.9 + phase + VERTEX.y * 0.5) * 0.22 * max(VERTEX.y, 0.0) * moving;
    }
    tint = pow(COLOR.rgb, vec3(2.2));
}
void fragment() { ALBEDO = mix(tint, deep_water, 1.0 - exp(-length(VERTEX) * 0.013)) * mix(unlit, vec3(1.0), 0.12); }" } };
            material.SetShaderParameter("deep_water", DeepColor);
            return material;
        }
    }

    /// <summary>Turns the clear air to blue haze while the camera is under the sea, and back.</summary>
    public partial class CoastAir : Node3D
    {
        public float WaterLevel { get; set; }

        public override void _Process(double delta)
        {
            Camera3D camera = GetViewport().GetCamera3D();
            Godot.Environment air = GetWorld3D().Environment;
            if (camera == null || air == null)
            {
                return;
            }

            float under = Mathf.Clamp((WaterLevel - 2.0f - camera.GlobalPosition.Y) / 6.0f, 0.0f, 1.0f);
            Color deep = CoastScenery.DeepColor * Colors.White.Lerp(DayLight.Brightness, 0.5f);
            air.FogDensity = Mathf.Lerp(DayLight.AirFog, 0.0032f, under);
            air.FogLightColor = DayLight.AirColor.Lerp(deep, under);
            air.FogSkyAffect = Mathf.Lerp(DayLight.AirSky, 1.0f, under);
            air.BackgroundColor = air.FogLightColor; // seen in fog, when there's no sky
        }
    }
}
