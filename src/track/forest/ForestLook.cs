using Godot;

namespace HoverRacer
{
    /// <summary>Light, haze and shaders for Forest tracks: a misty morning with the sun coming down between the trees.</summary>
    public static partial class ForestScenery
    {
        public const float SunEnergy = 5.0f;
        public static readonly Color SunColor = new Color(1.0f, 0.80f, 0.52f);
        public static readonly Vector3 SunAngle = new Vector3(-46.0f, -125.0f, 0.0f);
        private const float MistFrom = 0.625f; // from this DETAIL level on the sunbeams are real light in real mist; drawn beams below it

        private static Vector3 ToSun => Basis.FromEuler(SunAngle * (Mathf.Pi / 180.0f)).Z;

        public static Godot.Environment MakeEnvironment()
        {
            return new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(0.80f, 0.86f, 0.80f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.55f, 0.68f, 0.62f),
                AmbientLightEnergy = 0.95f,
                ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
                TonemapMode = Godot.Environment.ToneMapper.Filmic,
                TonemapExposure = 1.35f,
                TonemapWhite = 5.0f,
                FogEnabled = true,
                FogDensity = 0.0021f,
                FogLightColor = new Color(0.62f, 0.68f, 0.56f),
                FogSunScatter = 0.05f,
                VolumetricFogDensity = 0.0032f,
                VolumetricFogAnisotropy = 0.35f,
                VolumetricFogLength = 170.0f,
                VolumetricFogAmbientInject = 0.05f,
            };
        }

        /// <summary>The parts of the light that follow the DETAIL level.</summary>
        public static void SetLight(float level, Godot.Environment forest, DirectionalLight3D sun)
        {
            forest.VolumetricFogEnabled = level >= MistFrom;
            forest.GlowEnabled = level >= 0.25f;
            forest.GlowIntensity = 0.4f;
            forest.SsaoRadius = 2.5f;
            sun.LightVolumetricFogEnergy = 1.5f; // only the forest has mist
        }

        /// <summary>What a stretch of road is laid with, for the road's shader: 0 tarmac, 1 the planks of the High Walk.</summary>
        public static int LaidWith(TrackPath main, TrackPath path, int i) { return ForestTerrain.OnDeck(main, path, i) ? 1 : 0; }

        private const string RoadVertex = @"
varying vec4 at;
varying float wood;
void vertex() { at = CUSTOM0; wood = CUSTOM3.r * 255.0; }
";

        /// <summary>The plain look: tarmac with leaves along its edges, and planks on the High Walk.</summary>
        public static Material RoadMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_disabled;
" + RoadSurface.Common + RoadVertex + @"
void fragment() {
    float side = at.x, wy = fwidth(at.y), edge = at.z - abs(side);
    vec3 tar = mix(vec3(0.050, 0.047, 0.044), vec3(0.062, 0.058, 0.054), bars(at.y, wy, 8.0, 4.0));
    tar = mix(tar, vec3(0.13, 0.06, 0.025), 1.0 - smoothstep(0.3, 1.6, edge));
    tar = mix(tar, vec3(0.60, 0.50, 0.26), bars(at.y, wy, 9.0, 4.0) * band(abs(side), fwidth(side), 0.0, 0.13));
    vec3 plank = vec3(0.17, 0.082, 0.038) * mix(1.0, 0.25, lines(at.y, wy, 0.7, 0.07));
    ALBEDO = wood > 0.5 ? plank : tar;
}");
        }

        /// <summary>Above PLAIN: worn tarmac with needles blown in from the sides, and planks that each have their own shade.</summary>
        public static ShaderMaterial FineRoadMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled;
" + RoadSurface.Common + RoadVertex + @"
void fragment() {
    float side = at.x, wy = fwidth(at.y), edge = at.z - abs(side);
    vec4 g = texture(grain, at.xy / 3.0), w = texture(wear, at.xy / vec2(27.0, 43.0)), w2 = texture(wear, at.xy / vec2(6.0, 11.0) + 0.4);
    if (wood > 0.5) {
        float n = floor(at.y / 0.7), shade = 0.72 + 0.5 * hash(vec2(n, 3.0));
        vec4 along = texture(grain, vec2(at.x / 7.0 + hash(vec2(n, 9.0)), at.y / 0.9));
        vec3 c = mix(vec3(0.19, 0.095, 0.045), vec3(0.14, 0.095, 0.06), w.r) * shade * (0.55 + 0.9 * along.b);
        c = mix(c, vec3(0.05, 0.09, 0.02), smoothstep(0.62, 0.8, w2.a) * 0.45 * (1.0 - smoothstep(0.5, 2.5, edge)));
        ALBEDO = c * mix(1.0, 0.18, lines(at.y, wy, 0.7, 0.06));
        ROUGHNESS = 0.85;
        SPECULAR = 0.2;
    } else {
        vec3 c = vec3(0.075, 0.07, 0.065) * (0.55 + 0.9 * g.b) * mix(0.7, 1.25, w.r);
        float leaf = smoothstep(0.35, 1.0, 1.15 - edge * 0.42 + (w2.r - 0.5) * 1.7);
        c = mix(c, vec3(0.20, 0.085, 0.03) * (0.5 + g.b), leaf * 0.9);
        c = mix(c, vec3(0.22, 0.10, 0.035), smoothstep(0.66, 0.8, w2.a) * 0.35 * smoothstep(0.4, 0.7, w.a));
        float mark = bars(at.y, wy, 9.0, 4.0) * band(abs(side), fwidth(side), 0.0, 0.13);
        ALBEDO = mix(c, vec3(0.75, 0.62, 0.32), mark * (0.7 - 0.5 * w2.b));
        ROUGHNESS = mix(0.55, 0.95, leaf);
        SPECULAR = 0.25;
    }
    NORMAL = normalize(NORMAL + (g.r - 0.5) * TANGENT * 0.4 * smoothstep(0.1, 0.5, detail));
}");
        }

        /// <summary>The forest floor: fallen needles, with moss taking over away from the road.</summary>
        private static ShaderMaterial LandMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap;
" + RoadSurface.Common + @"
varying vec3 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    vec4 a = texture(wear, world.xz / 41.0), b = texture(wear, world.xz / 7.0 + 0.3), g = texture(grain, world.xz / 2.1);
    vec3 litter = vec3(0.17, 0.075, 0.03) * (0.55 + 0.9 * g.b) * (0.7 + 0.6 * b.r);
    vec3 moss = vec3(0.055, 0.125, 0.02) * (0.5 + 1.0 * g.b);
    ALBEDO = mix(litter, moss, smoothstep(0.42, 0.60, a.r * 0.55 + b.a * 0.45 + COLOR.r * 0.08));
    vec3 n = normalize(NORMAL);
    if (detail > 0.1) n = normalize(n + (VIEW_MATRIX * vec4(g.r - 0.5, 0.0, g.g - 0.5, 0.0)).xyz * 0.9 * smoothstep(0.1, 0.5, detail));
    NORMAL = n;
    ROUGHNESS = 0.95;
    SPECULAR = 0.1;
}");
        }

        /// <summary>
        /// Still or running water: pale sky from above the trees in it, dark brown below, and the
        /// light blue rim that says slippery on every track.
        /// </summary>
        private static ShaderMaterial WaterMaterial(float flow, float blue)
        {
            ShaderMaterial material = RoadSurface.Make(@"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
" + RoadSurface.Common + @"
global uniform vec3 sun;
global uniform vec3 glint;
uniform float flow;
uniform float blue;
varying vec3 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    vec3 look = normalize(world - CAMERA_POSITION_WORLD);
    vec2 a = texture(wear, world.xz / 11.0 + TIME * flow * vec2(0.031, 0.022)).rb, b = texture(wear, world.xz / 6.0 - TIME * vec2(0.009, 0.013) * (1.0 + flow)).br;
    vec3 n = normalize(vec3((a.x - b.y) * 0.22, 1.0, (a.y - b.x) * 0.14));
    vec3 back = reflect(look, n);
    float edge = pow(1.0 - clamp(-look.y, 0.0, 1.0), 3.0);
    vec3 deep = mix(vec3(0.035, 0.055, 0.035), vec3(0.09, 0.25, 0.36), blue);
    vec3 c = mix(deep, mix(vec3(0.42, 0.52, 0.42), vec3(0.45, 0.66, 0.78), blue), 0.25 + 0.65 * edge) * (0.85 + 0.45 * (a.x - b.y));
    c += vec3(0.55) * flow * smoothstep(0.62, 0.74, a.x * 0.6 + b.x * 0.4);
    c = c * unlit + vec3(1.0, 0.85, 0.6) * glint * pow(max(dot(back, sun), 0.0), 260.0) * 1.2;
    ALBEDO = c;
    ALPHA = mix(0.74, 0.96, edge);
}");
            material.SetShaderParameter("flow", flow);
            material.SetShaderParameter("blue", blue);
            return material;
        }

        /// <summary>Water lying on the road.</summary>
        public static ShaderMaterial PuddleMaterial() { return WaterMaterial(0.4f, 1.0f); }

        /// <summary>Redwood bark: long strips, moss round the foot. UV is metres round (a whole number of tens) and metres up, and the mesh needs tangents.</summary>
        internal static ShaderMaterial BarkMaterial(bool twoSided = false)
        {
            return RoadSurface.Make(@"
shader_type spatial;
" + (twoSided ? "render_mode cull_disabled;" : "") + RoadSurface.Common + @"
varying float up;
void vertex() { up = VERTEX.y; }
// How high the bark stands: long ridges that wander, part and join again, with fibres in them. w is how much bark a pixel covers.
float ridges(vec2 p, float w) {
    float wander = texture(wear, p * vec2(0.1, 0.018)).r * 2.2 + texture(wear, p * vec2(0.2, 0.05) + 0.4).g * 0.6;
    float a = abs(fract(p.x * 0.8 + wander) * 2.0 - 1.0), b = abs(fract(p.x * 1.3 - wander * 1.4 + 0.3) * 2.0 - 1.0);
    float cut = smoothstep(0.0, 0.55, a) * (0.55 + 0.45 * smoothstep(0.0, 0.6, b));
    return mix(cut, 0.62, smoothstep(0.25, 0.9, w)) * 0.8 + texture(grain, vec2(p.x * 0.7, p.y * 0.06)).r * 0.2;
}
void fragment() {
    float w = max(fwidth(UV.x), 0.0001), h = ridges(UV, w), patch = texture(wear, UV * vec2(0.1, 0.05) + 0.3).b, fibre = texture(grain, UV * vec2(1.3, 0.12)).b;
    vec3 c = mix(vec3(0.042, 0.017, 0.010), mix(vec3(0.33, 0.112, 0.050), vec3(0.37, 0.165, 0.090), smoothstep(0.30, 0.75, patch)), smoothstep(0.12, 0.85, h)) * (0.7 + 0.6 * fibre) * COLOR.rgb;
    float moss = smoothstep(4.0, 0.2, up) * smoothstep(0.30, 0.80, patch * 0.6 + fibre * 0.4) * (0.3 + 0.7 * h);
    ALBEDO = mix(c, vec3(0.065, 0.125, 0.022) * (0.6 + 0.6 * fibre), moss * 0.75);
    ROUGHNESS = 0.95;
    SPECULAR = 0.1;
    // Bumps that belong to the bark: worked out along it, so they stay put as you drive past.
    if (detail > 0.1) {
        const float e = 0.05;
        vec2 slope = vec2(ridges(UV + vec2(e, 0.0), w) - h, ridges(UV + vec2(0.0, e * 4.0), w) - h);
        NORMAL = normalize(NORMAL - (TANGENT * slope.x * 4.5 + BINORMAL * slope.y * 1.2) * smoothstep(0.1, 0.5, detail) * smoothstep(0.6, 0.1, w));
    }
}");
        }

        /// <summary>Sprays of needles or a fern's leaflets, cut out of flat pieces.</summary>
        internal static ShaderMaterial LeafMaterial(Color color, bool fern)
        {
            string cut = fern ? "s > lim * 0.95 || (s > 0.06 && comb < 0.42)" : "s > 0.12 && comb < 0.30";
            ShaderMaterial material = RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap;
" + RoadSurface.Common + @"
uniform vec3 color;
varying vec3 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    float s = abs(UV.x - 0.5) * 2.0, comb = abs(fract(UV.y * " + (fern ? "9.0" : "7.0") + @" + s * 1.4) - 0.5) * 2.0;
    float lim = (1.0 - UV.y * 0.75) * sin(min(UV.y * 4.0 + 0.35, 1.57));
    if (" + cut + @") discard;
    vec3 c = color * COLOR.rgb * (0.7 + 0.6 * hash(floor(world.xz * 0.4)));
    ALBEDO = c;
    BACKLIGHT = c * 1.4;
    ROUGHNESS = 0.8;
    SPECULAR = 0.15;
    if (!FRONT_FACING) NORMAL = -NORMAL;
}");
            material.SetShaderParameter("color", new Vector3(color.R, color.G, color.B));
            return material;
        }

        /// <summary>Whole trees far off, trunk and needles in one: plain colours from the mesh, nothing cut out.</summary>
        internal static ShaderMaterial FarTreeMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_disabled;
void fragment() {
    ALBEDO = COLOR.rgb;
    BACKLIGHT = COLOR.rgb * COLOR.a;
    if (!FRONT_FACING) NORMAL = -NORMAL;
}");
        }

        /// <summary>A drawn sunbeam for the levels without real mist: it turns to face you and fades close by.</summary>
        internal static ShaderMaterial BeamMaterial()
        {
            ShaderMaterial material = RoadSurface.Make(@"
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;
global uniform vec3 sun;
global uniform vec3 glint;
varying float fade;
void vertex() {
    vec3 foot = MODEL_MATRIX[3].xyz, wide = normalize(cross(sun, CAMERA_POSITION_WORLD - foot));
    vec3 at = foot + sun * VERTEX.y + wide * VERTEX.x * length(MODEL_MATRIX[0].xyz);
    fade = smoothstep(8.0, 40.0, distance(at, CAMERA_POSITION_WORLD)) * (1.0 - smoothstep(110.0, 220.0, distance(at, CAMERA_POSITION_WORLD)));
    POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(at, 1.0);
}
void fragment() {
    float across = 1.0 - abs(UV.x * 2.0 - 1.0);
    ALBEDO = vec3(1.0, 0.82, 0.52) * glint * across * across * smoothstep(0.0, 0.25, UV.y) * smoothstep(1.0, 0.5, UV.y) * fade * 0.13;
}");
            return material;
        }
    }
}
