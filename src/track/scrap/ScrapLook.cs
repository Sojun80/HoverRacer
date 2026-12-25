using Godot;

namespace HoverRacer
{
    /// <summary>The surfaces of a Scrap track, and its light: wet steel, slag and rust just after sunset.</summary>
    public static partial class ScrapScenery
    {
        /// <summary>The road: dark tarmac patched with steel plates, wet in places, with worn amber edge lines.</summary>
        public static ShaderMaterial RoadMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled;
" + RoadSurface.Common + @"
varying vec4 at;
void vertex() { at = CUSTOM0; }
void fragment() {
    float side = at.x, wy = fwidth(at.y), edge = at.z - abs(side);
    vec4 g = texture(grain, at.xy / 3.0), w = texture(wear, at.xy / vec2(29.0, 47.0)), w2 = texture(wear, at.xy / vec2(9.0, 15.0) + 0.4);
    vec3 c = vec3(0.105, 0.10, 0.10) * (0.6 + 0.8 * g.b) * mix(0.65, 1.25, w.r);
    c = mix(c, vec3(0.17, 0.075, 0.035), smoothstep(0.5, 0.75, w2.a) * 0.55);
    // Here and there the road is a steel plate instead.
    vec2 cell = floor(vec2(side / 6.0 + 20.0, at.y / 12.0));
    float plate = step(0.86, hash(cell));
    vec2 f = fract(vec2(side / 6.0 + 20.0, at.y / 12.0));
    float seam = 1.0 - smoothstep(0.0, 0.03, min(min(f.x, 1.0 - f.x), min(f.y, 1.0 - f.y) * 2.0));
    c = mix(c, mix(vec3(0.22, 0.20, 0.19), vec3(0.24, 0.12, 0.07), w2.r) * (1.0 - 0.7 * seam), plate);
    float wet = smoothstep(0.52, 0.7, w.a * 0.6 + w2.r * 0.4);
    c *= mix(1.0, 0.6, wet);
    float line = band(edge, fwidth(edge), 0.35, 0.65) * (1.0 - 0.5 * w2.b);
    float dash = bars(at.y, wy, 12.0, 5.0) * band(abs(side), fwidth(side), 0.0, 0.14) * (1.0 - 0.5 * w2.b);
    ALBEDO = mix(c, vec3(0.85, 0.47, 0.08), max(line, dash * 0.75));
    ROUGHNESS = mix(mix(0.85, 0.55, plate), 0.30, wet * 0.85);
    METALLIC = plate * 0.2;
    SPECULAR = 0.3;
    NORMAL = normalize(NORMAL + (g.r - 0.5) * TANGENT * 0.35 * (1.0 - wet) * smoothstep(0.1, 0.5, detail));
}");
        }

        /// <summary>A short cut: chequered steel plates with a chevron every 24 m, so it reads as a way to go.</summary>
        private static ShaderMaterial CutMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled;
" + RoadSurface.Common + @"
void fragment() {
    vec4 g = texture(grain, UV / 2.5), w = texture(wear, UV / vec2(11.0, 19.0));
    vec3 c = mix(vec3(0.20, 0.19, 0.19), vec3(0.30, 0.13, 0.06), smoothstep(0.35, 0.75, w.r)) * (0.7 + 0.5 * g.b);
    c *= 1.0 - 0.75 * lines(UV.y, fwidth(UV.y), 6.0, 0.16);
    c *= 1.0 - 0.6 * lines(UV.x, fwidth(UV.x), 3.0, 0.10);
    float v = UV.y - abs(UV.x) * -0.8, arrow = bars(v, fwidth(v), 24.0, 2.0) * step(abs(UV.x), UV2.x - 1.2);
    float rim = band(UV2.x - abs(UV.x), fwidth(UV.x), 0.15, 0.55) * bars(UV.y, fwidth(UV.y), 4.0, 2.0);
    ALBEDO = mix(c, vec3(0.95, 0.55, 0.06), max(arrow * (0.85 - 0.4 * w.b), rim));
    ROUGHNESS = 0.45;
    METALLIC = 0.3;
}");
        }

        /// <summary>The inside of a bowl: big riveted plates, scraped bright where cars ride, with lines up the wall to show the speed.</summary>
        private static ShaderMaterial PlateMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled;
" + RoadSurface.Common + @"
void fragment() {
    vec4 g = texture(grain, UV / 2.5), w = texture(wear, UV / vec2(13.0, 31.0)), w2 = texture(wear, UV.yx / vec2(37.0, 9.0));
    vec2 cell = floor(UV / vec2(3.6, 8.0));
    float up = UV2.y;
    vec3 c = mix(vec3(0.25, 0.27, 0.29), vec3(0.36, 0.16, 0.075), smoothstep(0.35, 0.8, w.r * 0.6 + hash(cell) * 0.5)) * (0.75 + 0.35 * g.b) * (0.8 + 0.4 * hash(cell + 7.0));
    float ride = smoothstep(1.0, 5.0, up) * (1.0 - smoothstep(9.0, 14.0, up));
    c = mix(c, vec3(0.46, 0.47, 0.48), ride * smoothstep(0.4, 0.8, w2.a) * 0.7);
    float sx = lines(UV.x, fwidth(UV.x), 3.6, 0.12), sy = lines(UV.y, fwidth(UV.y), 8.0, 0.16);
    c *= 1.0 - 0.7 * max(sx, sy);
    // Rivets along the seams, close by only.
    vec2 r = vec2(abs(fract(UV.x / 3.6 + 0.5) - 0.5) * 3.6 - 0.25, fract(UV.y / 0.8) * 0.8 - 0.4);
    c *= 1.0 + 0.6 * (1.0 - smoothstep(0.05, 0.09, length(r))) * (1.0 - smoothstep(0.02, 0.08, fwidth(UV.y)));
    float mark = lines(UV.y, fwidth(UV.y), 24.0, 1.2) * band(up, fwidth(up), 1.5, 30.0);
    ALBEDO = mix(c, vec3(0.92, 0.50, 0.07), mark * 0.8);
    ROUGHNESS = mix(0.7, 0.45, ride);
    METALLIC = 0.3;
}");
        }

        /// <summary>Slag, ash and rust, black and wet by the water, with bare streaked rock where it is steep.</summary>
        private static ShaderMaterial LandMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap;
" + RoadSurface.Common + @"
varying vec3 world;
varying vec3 slope;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; slope = NORMAL; }
void fragment() {
    vec4 a = texture(wear, world.xz / 53.0), b = texture(wear, world.xz / 11.0 + 0.3), g = texture(grain, world.xz / 2.6);
    vec3 ash = vec3(0.115, 0.112, 0.115) * (0.5 + 1.0 * g.b), rust = vec3(0.19, 0.082, 0.038) * (0.5 + 1.0 * g.b) * (0.7 + 0.6 * b.r);
    vec3 c = mix(ash, rust, smoothstep(0.46, 0.68, a.r * 0.6 + b.a * 0.4));
    c = mix(c, vec3(0.075, 0.16, 0.145), smoothstep(0.62, 0.78, a.a * 0.5 + b.r * 0.5) * 0.35); // old copper
    float steep = 1.0 - smoothstep(0.55, 0.85, slope.y);
    float bands = 0.6 + 0.4 * sin(world.y * 1.7 + 3.0 * a.r) + 0.3 * sin(world.y * 0.6);
    c = mix(c, mix(vec3(0.15, 0.07, 0.038), vec3(0.09, 0.088, 0.095), clamp(bands, 0.0, 1.0)) * (0.6 + 0.8 * texture(grain, vec2(world.x + world.z, world.y) / 4.0).b), steep);
    c *= mix(1.0, 0.45, COLOR.g);
    float pool = (1.0 - steep) * smoothstep(0.60, 0.72, b.a * 0.5 + a.r * 0.5) * (1.0 - 0.6 * COLOR.r);
    ALBEDO = c * mix(1.0, 0.45, pool);
    vec3 n = normalize(NORMAL);
    if (detail > 0.1) n = normalize(n + (VIEW_MATRIX * vec4(g.r - 0.5, 0.0, g.g - 0.5, 0.0)).xyz * 0.8 * (1.0 - pool) * smoothstep(0.1, 0.5, detail));
    NORMAL = n;
    ROUGHNESS = mix(0.95, 0.38, max(pool, COLOR.g * 0.6));
    SPECULAR = 0.2;
}");
        }

        /// <summary>The flood: dark, still and oily.</summary>
        private static ShaderMaterial FloodMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled;
" + RoadSurface.Common + @"
varying vec3 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    vec4 a = texture(grain, world.xz / 23.0 + TIME * 0.012), b = texture(grain, world.zx / 37.0 - TIME * 0.009), w = texture(wear, world.xz / 170.0);
    vec3 film = 0.5 + 0.5 * cos(6.28 * (vec3(0.0, 0.33, 0.67) + w.r * 3.0 + w.a));
    ALBEDO = mix(vec3(0.018, 0.055, 0.065), film * vec3(0.10, 0.09, 0.13), smoothstep(0.55, 0.8, w.a) * 0.6);
    NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4((a.r + b.r - 1.0) * 0.16, 0.0, (a.g + b.g - 1.0) * 0.16, 0.0)).xyz);
    ROUGHNESS = 0.08;
    METALLIC = 0.35;
    SPECULAR = 0.8;
}");
        }

        /// <summary>The light when the map's own time is chosen: a cold sky after sunset with a warm glow low in the west.</summary>
        public static Godot.Environment BlueHour(Godot.Environment source, DirectionalLight3D sun)
        {
            var sky = (Godot.Environment)source.Duplicate();
            sun.RotationDegrees = new Vector3(-27.0f, 121.0f, 0.0f);
            sun.LightColor = new Color(0.95f, 0.84f, 0.74f);
            sun.LightEnergy = 1.05f;
            sun.LightSpecular = 0.22f; // low ahead on a wet road it would only blind
            var haze = new Color(0.27f, 0.36f, 0.41f);
            sky.BackgroundMode = Godot.Environment.BGMode.Sky;
            sky.Sky = DaySky.Make(new Color(0.07f, 0.11f, 0.17f), new Color(0.22f, 0.32f, 0.38f), new Color(0.46f, 0.42f, 0.38f), new Color(0.95f, 0.80f, 0.62f), new Color(0.25f, 0.30f, 0.35f), sun.Basis.Z, false, false);
            sky.FogEnabled = true;
            sky.FogDensity = 0.0025f;
            sky.FogLightColor = haze;
            sky.FogSkyAffect = 0.0f;
            sky.AmbientLightSource = Godot.Environment.AmbientSource.Color;
            sky.AmbientLightColor = new Color(0.62f, 0.74f, 0.90f);
            sky.AmbientLightEnergy = 0.85f;
            return sky;
        }
    }
}
