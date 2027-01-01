using Godot;

namespace HoverRacer
{
    /// <summary>Light, sky and shaders for Snow tracks: a clear, bitter afternoon with the sun low.</summary>
    public static partial class SnowScenery
    {
        public const float SunEnergy = 1.35f;
        public static readonly Color SunColor = new Color(1.0f, 0.86f, 0.70f);
        public static readonly Vector3 SunAngle = new Vector3(-27.0f, 128.0f, 0.0f);
        public static readonly Color HazeColor = new Color(0.72f, 0.82f, 0.93f);

        private static Vector3 ToSun => Basis.FromEuler(SunAngle * (Mathf.Pi / 180.0f)).Z;

        public static Godot.Environment MakeEnvironment()
        {
            return new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky,
                Sky = new Sky { SkyMaterial = SkyMaterial(), RadianceSize = Sky.RadianceSizeEnum.Size32, ProcessMode = Sky.ProcessModeEnum.Quality },
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.62f, 0.80f, 1.0f),
                AmbientLightEnergy = 0.62f,
                ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
                TonemapMode = Godot.Environment.ToneMapper.Linear,
                AdjustmentEnabled = true,
                AdjustmentSaturation = 1.12f,
                AdjustmentContrast = 1.05f,
                FogEnabled = true,
                FogDensity = 0.00075f,
                FogLightColor = HazeColor,
                FogSkyAffect = 0.0f,
            };
        }

        /// <summary>
        /// Cold blue overhead, a warm band low down round the sun, thin high cloud and, at no
        /// cost in triangles, two ranges of snowy peaks along the horizon.
        /// </summary>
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
// A jagged skyline round the whole horizon: d is the flat direction, so its ends meet.
float ridge(vec2 d, float seed, float size) {
    vec2 p = d * size + seed;
    float h = 1.0 - abs(noise(p) * 2.0 - 1.0);
    h += (1.0 - abs(noise(p * 2.7 + 3.0) * 2.0 - 1.0)) * 0.42;
    h += (1.0 - abs(noise(p * 6.9 + 7.0) * 2.0 - 1.0)) * 0.17;
    h += noise(p * 19.0) * 0.06;
    return h / 1.65;
}
vec3 peaks(vec3 base, vec2 d, float y, float seed, float size, float tall, float foot, vec3 lit, vec3 shade, float mist) {
    float h = foot + tall * pow(ridge(d, seed, size), 1.7);
    float inside = smoothstep(-0.0015, 0.0015, h - y);
    vec2 side = vec2(-d.y, d.x) * 0.012;
    float slope = ridge(d + side, seed, size) - ridge(d - side, seed, size);
    float face = noise(d * size * 9.0 + vec2(y * 60.0, seed)) - 0.5;
    float light = smoothstep(-0.10, 0.12, slope * sign(dot(vec2(-d.y, d.x), sun.xz)) + face * 0.16);
    float rock = smoothstep(0.60, 0.74, noise(vec2(atan(d.y, d.x) * size * 9.0, y * 120.0)) ) * 0.45;
    vec3 c = mix(shade, lit, light) * (1.0 - rock * 0.5);
    c = mix(haze, c, mix(1.0 - mist, 1.0, smoothstep(foot * 0.2, h, y)) );
    c = mix(haze, c, 1.0 - mist * 0.6);
    return mix(base, c, inside);
}
void sky() {
    float h = max(EYEDIR.y, 0.0);
    vec2 d = normalize(EYEDIR.xz + vec2(1e-5, 0.0));
    float toward = max(dot(EYEDIR, sun), 0.0), around = max(dot(d, normalize(sun.xz)), 0.0);
    vec3 c = mix(haze, vec3(0.22, 0.46, 0.78), smoothstep(0.02, 0.38, h));
    c = mix(c, vec3(0.05, 0.19, 0.50), smoothstep(0.25, 1.0, h));
    c = mix(c, vec3(1.0, 0.72, 0.50), pow(around, 2.0) * 0.55 * (1.0 - smoothstep(0.04, 0.40, h)));
    c = mix(c, vec3(0.86, 0.66, 0.74), (1.0 - around) * 0.25 * (1.0 - smoothstep(0.05, 0.30, h)));
    c += vec3(1.0, 0.86, 0.64) * (pow(toward, 1200.0) * 3.5 + pow(toward, 40.0) * 0.22);
    vec2 at = EYEDIR.xz / (h + 0.22);
    float streak = noise(at * vec2(1.1, 3.4) + 4.0) * 0.6 + noise(at * vec2(2.7, 8.0)) * 0.4;
    c = mix(c, vec3(1.0, 0.95, 0.92), smoothstep(0.52, 0.86, streak) * smoothstep(0.08, 0.25, h) * 0.42);
    c = peaks(c, d, EYEDIR.y, 11.0, 5.0, 0.20, 0.02, vec3(0.88, 0.82, 0.84), vec3(0.42, 0.56, 0.80), 0.55);
    c = peaks(c, d, EYEDIR.y, 37.0, 7.5, 0.125, 0.005, vec3(0.95, 0.88, 0.84), vec3(0.32, 0.47, 0.73), 0.28);
    COLOR = EYEDIR.y < 0.0 ? haze : c;
}" } };
            material.SetShaderParameter("haze", HazeColor);
            material.SetShaderParameter("sun", ToSun);
            return material;
        }

        /// <summary>A groomed ski run: fine ribs down the slope, a seam every pass of the machine, and the tracks skiers leave. UV is metres across and down.</summary>
        internal static ShaderMaterial GroomedMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_schlick_ggx;
" + RoadSurface.Common + @"
void fragment() {
    float w = fwidth(UV.x), ribs = 0.5 + 0.5 * sin(UV.x * 21.0) * (1.0 - smoothstep(0.05, 0.16, w));
    float seam = lines(UV.x, w, 5.0, 0.28);
    float bend = UV.x + 3.2 * sin(UV.y * 0.13) + 1.1 * sin(UV.y * 0.31 + 2.0), tracks = lines(bend, w, 6.1, 0.22) + lines(UV.x - 2.7 * sin(UV.y * 0.17 + 1.0), w, 7.3, 0.20);
    float n = texture(wear, UV / vec2(17.0, 29.0)).r;
    vec3 c = mix(vec3(0.70, 0.78, 0.88), vec3(0.90, 0.92, 0.95), ribs * 0.6 + n * 0.4);
    c *= 1.0 - 0.14 * seam - 0.12 * clamp(tracks, 0.0, 1.0);
    ALBEDO = c;
    ROUGHNESS = 0.8;
    SPECULAR = 0.25;
}");
        }

        /// <summary>Snow: soft drifts, blue in the shade, rock where it is too steep to lie, and the lake's bare ice (COLOR.r).</summary>
        private static ShaderMaterial LandMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_schlick_ggx;
" + RoadSurface.Common + @"
global uniform vec3 glint;
varying vec3 world;
varying vec3 up;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; up = NORMAL; }
void fragment() {
    vec3 n = normalize(up);
    if (n.y < 0.0) n = -n;
    vec4 broad = texture(wear, world.xz / 97.0), mid = texture(wear, world.xz / 23.0 + 0.3);
    vec3 snow = vec3(0.80, 0.83, 0.86) * mix(0.93, 1.05, broad.r) * mix(0.95, 1.03, mid.r);
    // A cool tint on the packed flanks keeps the white crests readable in daylight.
    float steep = 1.0 - n.y;
    snow *= mix(vec3(1.0), vec3(0.61, 0.75, 0.92), COLOR.g * smoothstep(0.005, 0.09, steep));
    vec4 cliff = texture(wear, vec2(world.x + world.z, world.y * 1.7) / 31.0);
    vec3 rock = vec3(0.17, 0.18, 0.22) * (0.65 + 0.8 * cliff.r);
    float bare = smoothstep(0.30, 0.46, steep + (cliff.r - 0.5) * 0.22 + (mid.r - 0.5) * 0.10);
    vec3 c = mix(snow, rock, bare);
    // The lake: dark clear ice where the wind has swept it, snow lying on the rest.
    float swept = COLOR.r * smoothstep(0.46, 0.60, broad.r * 0.6 + mid.r * 0.4);
    vec3 ice = vec3(0.10, 0.30, 0.42) * (0.8 + 0.5 * mid.r) + vec3(0.35) * mid.g;
    c = mix(c, ice, swept * 0.8);
    if (detail > 0.1) {
        // Wind ripples and grain close by, and at the top level a few glints.
        vec4 g = texture(grain, world.xz / 4.3);
        float near = 1.0 - smoothstep(20.0, 110.0, length(VERTEX));
        vec2 drift = (texture(wear, world.xz / vec2(9.0, 3.1)).ra - 0.5) * 0.5 + (g.rg - 0.5) * 0.35;
        n = normalize(n + vec3(drift.x, 0.0, drift.y) * near * 0.55 * smoothstep(0.1, 0.5, detail) * (1.0 - bare));
        float spark = step(0.985, hash(floor(world.xz * 9.0))) * smoothstep(0.55, 0.9, detail) * (1.0 - smoothstep(6.0, 26.0, length(VERTEX))) * (1.0 - bare);
        EMISSION = vec3(0.45) * glint * spark * step(0.7, fract(dot(floor(world.xz * 9.0), vec2(0.37, 0.71)) + dot(VIEW, vec3(3.0, 5.0, 2.0))));
    }
    NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
    ALBEDO = c;
    ROUGHNESS = mix(0.9, 0.25, swept);
    SPECULAR = 0.25;
}");
        }

        /// <summary>
        /// Slick ice. Everything slippery on the track has this one look: glossy cyan with
        /// white cracks, unlike anything else in the scene. On a run (own = true) it also
        /// has lines along it that show which way it bends and how high up the wall you are.
        /// </summary>
        public static ShaderMaterial IceMaterial(bool own, bool inside = false)
        {
            ShaderMaterial material = RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_schlick_ggx;
" + RoadSurface.Common + @"
uniform bool own;
uniform bool inside = false; // in the cave: no sun
global uniform vec3 sun;
global uniform vec3 haze;
global uniform vec3 glint;
varying vec3 world;
varying vec3 up;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; up = NORMAL; }
void fragment() {
    vec2 p = own ? UV : world.xz;
    vec4 w = texture(wear, p / 19.0), w2 = texture(wear, p.yx / 7.3 + 0.4);
    vec3 look = normalize(world - CAMERA_POSITION_WORLD), n = normalize(up);
    if (dot(n, look) > 0.0) n = -n;
    // Deep blue where it is thick, paler where frost lies on it.
    vec3 c = mix(vec3(0.045, 0.30, 0.46), vec3(0.17, 0.52, 0.66), w.r);
    c = mix(c, vec3(0.46, 0.72, 0.80), smoothstep(0.55, 0.95, w2.r) * 0.40);
    c = mix(c, vec3(0.78, 0.92, 0.96), clamp(w.g * 0.75 + w2.g * 0.5 * smoothstep(0.1, 0.5, detail), 0.0, 1.0) * 0.75);
    float light = 0.12;
    if (own) {
        if (inside) c *= vec3(0.62, 0.78, 0.92); // deeper blue under the glacier
        float wx = fwidth(UV.x), wy = fwidth(UV.y);
        light = mix(0.10, 0.62, UV2.x);
        if (COLOR.r < 0.5 && !inside) c = mix(c * 0.85, vec3(0.80, 0.87, 0.93), smoothstep(0.50, 0.85, up.y + (w.r - 0.5) * 0.9)); // snow on every ledge
        // Skate marks along the run, a pale band every 8 m to read speed by, and course lines under the ice.
        c *= 1.0 + 0.22 * (texture(wear, vec2(UV.x / 5.0, UV.y / 90.0)).a - 0.5);
        c = mix(c, vec3(0.62, 0.84, 0.90), 0.30 * bars(UV.y, wy, 8.0, 1.2) * COLOR.r);
        float wall = step(0.02, UV2.y) * COLOR.r;
        c = mix(c, vec3(0.85, 0.10, 0.09), 0.85 * band(abs(UV.x), wx, 9.2, 9.6) * wall);
        c = mix(c, vec3(0.05, 0.12, 0.45), 0.85 * band(abs(UV.x), wx, 13.6, 14.0) * wall);
        // Snow packed into the top of the wall.
        c = mix(c, vec3(0.80, 0.86, 0.92), smoothstep(0.93, 1.0, UV2.y + (w2.r - 0.5) * 0.12) * wall * 0.8);
    }
    vec3 back = reflect(look, normalize(n + vec3(w2.r - 0.5, 0.0, w.r - 0.5) * 0.10));
    float rim = pow(1.0 - clamp(-dot(look, n), 0.0, 1.0), 4.0);
    vec3 day = inside ? vec3(1.0) : unlit; // the cave has a light of its own
    vec3 sky = mix(haze, vec3(0.16, 0.38, 0.72) * unlit, smoothstep(0.0, 0.5, back.y));
    vec3 shine = sky * (0.05 + 0.55 * rim) * (own ? 0.7 : 1.0);
    shine += vec3(1.0, 0.86, 0.66) * glint * pow(max(dot(back, sun), 0.0), 260.0) * 0.8 * (inside ? 0.0 : 1.0);
    ALBEDO = c * (inside ? 0.22 : 0.80);
    EMISSION = c * light * day + shine * (0.5 + 0.5 * smoothstep(0.0, 0.3, detail));
    NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
    ROUGHNESS = 0.35;
    SPECULAR = 0.05;
}");
            material.SetShaderParameter("own", own);
            material.SetShaderParameter("inside", inside);
            return material;
        }

        /// <summary>The plain look: dark ploughed tarmac, snow along both edges.</summary>
        public static Material RoadMaterial()
        {
            const int w = 64, h = 64;
            var img = Image.CreateEmpty(w, h, false, Image.Format.Rgb8);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = y < h / 2 ? new Color(0.27f, 0.30f, 0.36f) : new Color(0.32f, 0.35f, 0.41f);
                    int edge = Mathf.Min(x, w - 1 - x);
                    c = c.Lerp(new Color(0.86f, 0.90f, 0.96f), Mathf.Clamp((7 - edge) / 7.0f, 0.0f, 0.75f));
                    if ((x == w / 2 || x == w / 2 - 1) && y < h / 2) c = new Color(0.98f, 0.72f, 0.18f);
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
            };
        }

        /// <summary>Above PLAIN: wet dark tarmac with packed snow between the wheel lines and drifts blown in from the sides.</summary>
        public static ShaderMaterial FineRoadMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_schlick_ggx;
" + RoadSurface.Common + @"
varying vec4 at;
varying vec2 room; // metres to the left and right edge
varying vec3 up_view;
varying vec3 right_view;
void vertex() {
    at = CUSTOM0;
    room = vec2(CUSTOM1.r, CUSTOM2.r) * 64.0;
    up_view = (MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
    right_view = (MODELVIEW_MATRIX * vec4(TANGENT, 0.0)).xyz;
}
void fragment() {
    float side = at.x, along = at.y, wx = fwidth(at.x), wy = fwidth(at.y), edge = min(room.x, room.y);
    vec4 g = texture(grain, at.xy / 3.0), w = texture(wear, at.xy / vec2(31.0, 47.0)), w2 = texture(wear, at.xy / vec2(9.0, 21.0) + 0.37);
    float stripe = bars(along, wy, 8.0, 4.0);
    vec3 tar = vec3(0.070, 0.082, 0.108) * mix(0.86, 1.14, stripe) * mix(0.75, 1.2, w.r) * (0.5 + 1.0 * g.b);
    tar = mix(tar, tar * 0.35, max(w.g * 0.8, lines(along, wy, 48.0, 0.09)));
    // Packed snow: thick at the edges, thin streaks between the lines everyone drives.
    float used = exp(-pow((abs(side) - at.z * 0.34) / (at.z * 0.20), 2.0));
    float drift = 1.05 - edge * 0.42 + (w2.r - 0.5) * 1.5 + (w.a - 0.5) * 0.9;
    float dust = smoothstep(0.62, 1.0, w2.a * 0.7 + w.r * 0.5) * 0.42 * (1.0 - used);
    float white = clamp(max(smoothstep(0.0, 0.7, drift), dust), 0.0, 1.0);
    vec3 snow = vec3(0.70, 0.75, 0.82) * (0.86 + 0.25 * g.b);
    vec3 c = mix(tar, snow, white * 0.92);
    float mark = band(abs(side), wx, 0.0, 0.26) * stripe * (1.0 - 0.6 * smoothstep(0.55, 0.9, w2.b));
    c = mix(c, vec3(0.85, 0.42, 0.04), mark * (1.0 - white * 0.6));
    vec3 up = normalize(up_view), right = normalize(right_view), ahead = normalize(cross(up, right));
    if (dot(up, VIEW) < 0.0) up = -up;
    vec2 slope = g.rg - 0.5;
    NORMAL = normalize(up - (right * slope.x + ahead * slope.y) * 0.9 * smoothstep(0.1, 0.5, detail));
    ALBEDO = c;
    ROUGHNESS = mix(0.55, 0.92, white);
    SPECULAR = 0.10;
}");
        }
    }

    /// <summary>Light snow falling round the camera, thicker at higher DETAIL levels. None at PLAIN.</summary>
    public partial class Snowfall : Node3D
    {
        private GpuParticles3D _flakes;

        public override void _Ready()
        {
            var flake = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoTexture = new GradientTexture2D
                {
                    Width = 32, Height = 32,
                    Fill = GradientTexture2D.FillEnum.Radial,
                    FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1.0f, 0.5f),
                    Gradient = new Gradient
                    {
                        Offsets = new[] { 0.0f, 0.52f, 1.0f },
                        Colors = new[] { Colors.White, Colors.White, new Color(1, 1, 1, 0) }
                    }
                },
                AlbedoColor = new Color(1.0f, 1.0f, 1.0f, 0.75f),
            };
            _flakes = new GpuParticles3D
            {
                Amount = 900,
                Lifetime = 5.0,
                Preprocess = 5.0,
                LocalCoords = false,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Layers = DetailKit.SmallLayer, // left out of the mirror
                DrawPass1 = new QuadMesh { Size = new Vector2(0.09f, 0.09f), Material = flake },
                VisibilityAabb = new Aabb(new Vector3(-60, -40, -60), new Vector3(120, 80, 120)),
                ProcessMaterial = new ParticleProcessMaterial
                {
                    EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
                    EmissionBoxExtents = new Vector3(42.0f, 16.0f, 42.0f),
                    Direction = new Vector3(0.6f, -1.0f, 0.2f),
                    Spread = 16.0f,
                    InitialVelocityMin = 2.5f,
                    InitialVelocityMax = 5.0f,
                    Gravity = Vector3.Zero,
                    ScaleMin = 0.6f,
                    ScaleMax = 1.5f,
                },
            };
            AddChild(_flakes);
            SceneryDetail.Changed += Follow;
            Follow(SceneryDetail.Level);
        }

        public override void _ExitTree() { SceneryDetail.Changed -= Follow; }

        private void Follow(float level)
        {
            _flakes.Visible = _flakes.Emitting = level > 0.125f;
            _flakes.AmountRatio = Mathf.Clamp(level, 0.25f, 1.0f);
        }

        public override void _Process(double delta)
        {
            // Stay ahead of the camera, so flakes are there to drive into at speed.
            Camera3D camera = GetViewport().GetCamera3D();
            if (camera != null) _flakes.GlobalPosition = camera.GlobalPosition - camera.GlobalBasis.Z * 26.0f + Vector3.Up * 4.0f;
        }
    }
}
