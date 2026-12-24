using Godot;

namespace HoverRacer
{
    /// <summary>Shaders for the richer Riviera Keys. The plain ones in CoastLook stay as they are, for level 0.</summary>
    public static partial class CoastScenery
    {
        // Sky seen in glass and gloss paint, without a reflection pass.
        private const string Reflect = @"
global uniform vec3 unlit;
global uniform vec3 glint;
vec3 sky_in(vec3 way, vec3 sun_way) {
    vec3 c = mix(vec3(0.42, 0.58, 0.68), vec3(0.10, 0.34, 0.66), smoothstep(0.0, 0.5, way.y));
    c = mix(vec3(0.20, 0.26, 0.27), c, smoothstep(-0.10, 0.04, way.y));
    c += vec3(0.30, 0.31, 0.31) * smoothstep(0.35, 0.85, sin(way.x * 5.0 + way.y * 3.0) * 0.5 + 0.5) * smoothstep(0.05, 0.25, way.y);
    return c * unlit + vec3(1.0, 0.92, 0.75) * glint * pow(max(dot(way, sun_way), 0.0), 260.0) * 3.0;
}
";

        /// <summary>
        /// Every small piece on the coast. The colour's alpha says what a
        /// surface is made of (see Shape). A copy's number moves it: above 0 it
        /// bobs on the water, below 0 it is a gull circling that many metres out.
        /// </summary>
        private static ShaderMaterial PieceMaterial()
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_disabled;
global uniform vec3 sun;
uniform float detail = 1.0;
varying flat vec4 paint;
" + Reflect + @"
void vertex() {
    float kind = COLOR.a;
    vec3 own = INSTANCE_CUSTOM.rgb;
    bool tinted = (kind > 0.85 && kind < 0.95) || (kind > 0.65 && kind < 0.75) || kind < 0.15;
    paint = vec4(pow(COLOR.rgb * (tinted ? own : vec3(1.0)), vec3(2.2)), kind);
    float move = INSTANCE_CUSTOM.a;
    float phase = dot(MODEL_MATRIX[3].xz, vec2(0.13, 0.17));
    if (move > 0.001) {
        float roll = sin(TIME * 0.9 + phase) * 0.030 * move, pitch = sin(TIME * 0.7 + phase * 1.7) * 0.012 * move;
        VERTEX.y += sin(TIME * 0.8 + phase * 1.3) * 0.13 * move + VERTEX.x * roll + VERTEX.z * pitch;
        VERTEX.x -= VERTEX.y * roll;
    } else if (move < -0.5) {
        float turn = TIME * 9.0 / -move + phase * 5.0;
        VERTEX.y += abs(VERTEX.x) * sin(TIME * 7.0 + phase * 9.0) * 0.45 * smoothstep(-0.3, 0.5, sin(TIME * 0.6 + phase * 3.0));
        VERTEX.y += VERTEX.x * 0.25;
        VERTEX.x += -move;
        VERTEX.xz = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn))) * VERTEX.xz;
        VERTEX.y += sin(TIME * 0.4 + phase) * 2.0;
    }
}
void fragment() {
    float kind = paint.a;
    vec3 way = normalize((INV_VIEW_MATRIX * vec4(reflect(-VIEW, NORMAL), 0.0)).xyz);
    float edge = pow(1.0 - clamp(dot(VIEW, NORMAL), 0.0, 1.0), 4.0);
    if (kind > 0.85) {
        ALBEDO = paint.rgb * 0.88;
    } else if (kind > 0.6) {
        ALBEDO = paint.rgb * 0.86;
        EMISSION = sky_in(way, sun) * (0.05 + 0.40 * edge);
    } else if (kind > 0.45) {
        ALBEDO = paint.rgb * 0.50; // cloth: the light comes through it
        EMISSION = paint.rgb * vec3(0.42, 0.41, 0.39) * unlit;
    } else if (kind > 0.3) {
        ALBEDO = paint.rgb * 0.5;
        EMISSION = sky_in(way, sun) * (0.34 + 0.5 * edge);
    } else {
        ALBEDO = vec3(0.0);
        EMISSION = paint.rgb;
    }
}" } };
            return material;
        }

        /// <summary>
        /// The same house and hotel fronts as FrontMaterial, window for window,
        /// with plaster, stone courses, recessed glass that shows the sky,
        /// glazing bars and curtains. Close up only: far off both look alike.
        /// </summary>
        private static ShaderMaterial FineFrontMaterial()
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode diffuse_lambert, specular_disabled;
global uniform vec3 sun;
global uniform float windows;
uniform float detail = 1.0;
varying vec3 local;
varying vec3 size;
varying flat vec3 face;
varying flat vec4 tint;
varying flat float seed;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}
float box(float v, float a, float b, float soft) { return smoothstep(a - soft, a + soft, v) * (1.0 - smoothstep(b - soft, b + soft, v)); }
" + Reflect + @"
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
    vec3 c = wall, shine = vec3(0.0);
    float lamp = 0.0;
    if (abs(face.y) < 0.5 && tint.a < 0.6) {
        bool sideways = abs(face.x) > 0.5;
        float wide = sideways ? size.z : size.x, along = sideways ? local.z : local.x;
        float y = size.y - local.y; // down from the roof, so floors line up with it
        vec3 dark = vec3(0.035, 0.075, 0.11);
        vec3 way = normalize((INV_VIEW_MATRIX * vec4(reflect(-VIEW, NORMAL), 0.0)).xyz);
        float edge = pow(1.0 - clamp(dot(VIEW, NORMAL), 0.0, 1.0), 4.0);
        vec3 sky = sky_in(way, sun) * (0.26 + 0.6 * edge);
        float blur, pane = 0.0;
        // Plaster: broad weathering, fine grain, and streaks under the eaves.
        vec2 at = vec2(along + seed * 200.0, y);
        float near = 1.0 - clamp((fwidth(along) + fwidth(y)) * 6.0, 0.0, 1.0);
        float worn = noise(at * 0.22) * 0.6 + noise(at * 0.9) * 0.4;
        float grain = noise(at * 7.0) - 0.5;
        float streak = noise(vec2(at.x * 1.7, y * 0.10)) * smoothstep(9.0, 0.0, y);
        c *= 1.0 + detail * ((worn - 0.5) * 0.24 + grain * 0.10 * near - streak * 0.14);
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
            // Paler stone at the corners, a thin course between floors, and shade under each sill.
            float block = floor(y / 0.55), corner = min(along, wide - along);
            float quoin = (1.0 - smoothstep(0.55 + 0.25 * mod(block, 2.0) - aa.x, 0.55 + 0.25 * mod(block, 2.0) + aa.x, corner)) * mix(0.75, 1.0, box(fract(y / 0.55), 0.06, 0.94, aa.y * 2.0));
            c = mix(c, vec3(0.62, 0.55, 0.44) * (0.92 + 0.2 * hash(vec2(block, seed * 9.0))), quoin * detail * 0.85);
            c = mix(c, c * 1.18 + 0.03, box(f.y, 3.22, 3.36, aa.y) * detail);
            c *= 1.0 - detail * 0.30 * box(f.x, m - 0.66, m + 0.66, 0.12) * box(f.y, 2.68, 3.05, 0.14);
            vec3 fine = mix(c, paint * mix(1.0, 0.72 + 0.4 * step(0.35, fract(f.y * 7.0)), detail * (1.0 - blur)), shutter * on);
            float who = hash(id + seed * 40.0);
            // Glass set back in the wall: shadow along its top and one side, bars, a curtain here and there.
            float bars = max(box(f.x, m - 0.045, m + 0.045, aa.x), box(f.y, 1.28, 1.36, aa.y)) * (1.0 - blur);
            float curtain = step(0.55, who) * box(abs(f.x - m), 0.20 + 0.2 * who, 0.5, aa.x) * (0.85 + 0.15 * sin(f.x * 40.0));
            float set_back = 1.0 - 0.55 * smoothstep(1.10, 0.80, f.y) - 0.3 * smoothstep(m - 0.28, m - 0.46, f.x);
            vec3 inside = mix(dark + vec3(0.05, 0.08, 0.10) * step(0.6, who), vec3(0.42, 0.38, 0.32), curtain) * set_back;
            fine = mix(fine, mix(inside, vec3(0.72), bars), window * on);
            fine = mix(fine, vec3(0.80), sill * on);
            pane = window * on * (1.0 - bars) * set_back;
            c = mix(fine, mix(c, paint * 0.6 + dark * 0.4, 0.30), blur);
        } else if (tint.a < 0.4) {
            float tall = 3.6, up = (y - 1.6) / tall, f = fract(up) * tall;
            vec2 aa = clamp(vec2(fwidth(along), fwidth(y)) * 0.6, vec2(0.01), vec2(2.0));
            blur = clamp(aa.y * 0.9 - 0.15, 0.0, 1.0);
            float inner = box(along, 1.4, wide - 1.4, aa.x), on = step(1.6, y);
            float bars = box(fract(along / 1.5) * 1.5, 0.0, 0.12, aa.x);
            float band = box(f, 1.0, 2.6, aa.y) * inner * on;
            float ledge = box(f, 2.65, 3.05, aa.y) * on;
            float room = floor(along / 3.0), who = hash(vec2(room, floor(up)) + seed * 40.0), at_room = fract(along / 3.0);
            // Curtains drawn part way, lamps in a few rooms, and shade from the ledge above.
            float curtain = step(at_room, 0.12 + 0.55 * who * step(0.35, who)) * (0.86 + 0.14 * sin(along * 30.0));
            vec3 inside = mix(vec3(0.04, 0.10, 0.14), vec3(0.60, 0.56, 0.48), curtain * 0.8);
            inside = mix(inside, vec3(0.75, 0.52, 0.26), step(0.9, who) * 0.5) * (1.0 - 0.6 * smoothstep(1.7, 1.0, f));
            vec3 fine = mix(c, mix(inside, vec3(0.75), bars * (1.0 - blur)), band);
            fine *= 1.0 - detail * 0.32 * smoothstep(0.55, 0.0, f) * on * inner;
            fine = mix(fine, vec3(0.86), ledge);
            pane = band * (1.0 - bars) * (1.0 - curtain * 0.6) * (1.0 - 0.5 * smoothstep(1.7, 1.0, f));
            c = mix(fine, mix(c, vec3(0.30, 0.40, 0.44), 0.42), blur);
            float mid = wide * mix(0.30, 0.70, step(0.5, seed));
            vec3 accent = seed < 0.33 ? vec3(0.85, 0.20, 0.25) : (seed < 0.66 ? vec3(0.02, 0.42, 0.46) : vec3(0.90, 0.45, 0.10));
            float fin = box(along, mid - 2.2, mid + 2.2, aa.x);
            pane *= 1.0 - fin;
            c = mix(c, vec3(0.88) * (1.0 - detail * 0.12 * box(fract(y / 1.2), 0.0, 0.05, aa.y)), fin);
            c = mix(c, accent, box(abs(along - mid), 0.35, 0.95, aa.x) * step(2.0, y));
        } else {
            float n = max(floor(wide / 4.4), 1.0), bay = wide / n, tall = 5.6;
            vec2 f = vec2(fract(along / bay) * bay, fract((y - 1.8) / tall) * tall);
            vec2 aa = clamp(vec2(fwidth(along), fwidth(y)) * 0.6, vec2(0.01), vec2(2.0));
            blur = clamp(max(aa.x, aa.y) * 0.8 - 0.12, 0.0, 1.0);
            float m = bay * 0.5, on = step(1.8, y);
            // Coursed stone.
            float row = floor(y / 0.8), joint = max(box(fract(y / 0.8), 0.0, 0.06, aa.y), box(fract(along / 1.7 + 0.5 * mod(row, 2.0)), 0.0, 0.03, aa.x));
            c *= 1.0 - detail * 0.22 * joint * near + detail * 0.10 * (hash(vec2(row, floor(along / 1.7 + 0.5 * mod(row, 2.0)))) - 0.5);
            float arch = 1.0 - smoothstep(0.98 - aa.x, 0.98 + aa.x, length(vec2(f.x - m, min(f.y - 1.9, 0.0))));
            float window = max(arch * step(f.y, 1.95), box(f.x, m - 0.98, m + 0.98, aa.x) * box(f.y, 1.9, 4.4, aa.y));
            float rail = box(f.x, m - 1.5, m + 1.5, aa.x) * box(f.y, 3.6, 4.5, aa.y) * step(0.35, fract(along * 2.6));
            float course = box(f.y, 5.0, 5.4, aa.y);
            float bars = max(box(abs(f.x - m), -0.05, 0.05, aa.x), box(fract((f.y - 1.9) / 0.8), 0.0, 0.08, aa.y)) * (1.0 - blur);
            vec3 inside = mix(vec3(0.05, 0.12, 0.17), vec3(0.62, 0.50, 0.34), box(abs(f.x - m), 0.55, 1.0, aa.x) * 0.8);
            vec3 fine = mix(c, mix(inside, vec3(0.80), bars), window * on);
            pane = window * on * (1.0 - bars);
            fine = mix(fine, vec3(0.90, 0.86, 0.74), rail * on * 0.8);
            pane *= 1.0 - rail;
            fine = mix(fine, vec3(0.92, 0.90, 0.84), course * on);
            c = mix(fine, mix(c, vec3(0.20, 0.24, 0.26), 0.25), blur);
        }
        lamp = mix(pane, 0.15, blur) * step(0.5, mix(hash(vec2(floor(along / 3.0), floor((y - 1.2) / 3.5)) + seed * 40.0), 1.0, blur));
        shine = sky * pane * (1.0 - blur) * detail;
        c = mix(c, c * 0.45, pane * detail * (1.0 - blur) * 0.6);
        c *= mix(0.80, 1.0, smoothstep(size.y, size.y - 6.0, y)); // a little darker at the foot
    }
    ALBEDO = c * 0.76;
    EMISSION = shine + vec3(1.0, 0.60, 0.26) * lamp * windows * 0.9;
}" } };
            return material;
        }

        /// <summary>Clay tiles: rows of half-round tiles running down each slope, some faded, ridge and eaves darker.</summary>
        private static ShaderMaterial TileMaterial()
        {
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_disabled;
uniform float detail = 1.0;
varying vec3 tint;
varying vec3 at;
varying flat vec3 face;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
void vertex() {
    vec3 size = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
    at = VERTEX * size;
    face = NORMAL;
    tint = pow(COLOR.rgb * 0.94, vec3(2.2));
}
void fragment() {
    float across = abs(face.x) > abs(face.z) ? at.z : at.x, down = length(vec2(at.y, abs(face.x) > abs(face.z) ? at.x : at.z));
    float aa = fwidth(across) + fwidth(down);
    float near = 1.0 - smoothstep(0.10, 0.45, aa);
    float n = floor(across / 0.42), row = floor(down / 0.62 + 0.5 * mod(n, 2.0));
    float curve = sin(fract(across / 0.42) * 3.14159), lip = smoothstep(0.80, 1.0, fract(down / 0.62 + 0.5 * mod(n, 2.0)));
    float shade = mix(0.94, 0.62 + 0.52 * curve - 0.25 * lip, near);
    vec3 c = tint * mix(1.0, 0.80 + 0.45 * hash(vec2(n, row)), near * 0.8 + 0.2);
    ALBEDO = mix(tint, c * shade, detail * 0.9 + 0.1);
}" } };
        }

        /// <summary>Coral, kelp, animals and the wreck, lit by the water and fading into it. The number: above 0 it swims a circle that wide, below 0 it sways.</summary>
        private static ShaderMaterial DeepMaterial()
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
global uniform vec3 unlit;
uniform vec3 deep_water : source_color;
uniform sampler2D waves : repeat_enable, filter_linear_mipmap;
uniform float detail = 1.0;
varying flat vec3 paint;
varying vec3 world;
void vertex() {
    float kind = COLOR.a, move = INSTANCE_CUSTOM.a;
    bool tinted = kind > 0.85 && kind < 0.95;
    paint = pow(COLOR.rgb * (tinted ? INSTANCE_CUSTOM.rgb : vec3(1.0)), vec3(2.2));
    float phase = dot(MODEL_MATRIX[3].xyz, vec3(0.31, 0.7, 0.23));
    if (move > 0.5) {
        float turn = TIME * 2.6 / move + phase;
        VERTEX.y += abs(VERTEX.x) * abs(VERTEX.x) * sin(TIME * 1.9 + phase) * 0.13;
        VERTEX.x += sin(VERTEX.z * 0.9 - TIME * 3.0 + phase) * 0.10 * max(VERTEX.z, 0.0);
        VERTEX.x += move;
        VERTEX.xz = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn))) * VERTEX.xz;
        VERTEX.y += sin(TIME * 0.4 + phase) * 1.2;
    } else if (move < 0.0) {
        VERTEX.x += sin(TIME * 0.7 + phase + VERTEX.y * 0.35) * 0.11 * VERTEX.y;
        VERTEX.z += cos(TIME * 0.5 + phase + VERTEX.y * 0.30) * 0.07 * VERTEX.y;
    }
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    paint *= 0.62 + 0.45 * clamp((MODEL_NORMAL_MATRIX * NORMAL).y * 0.5 + 0.5, 0.0, 1.0);
}
void fragment() {
    float light = texture(waves, world.xz / 23.0 + TIME * 0.02).z + texture(waves, world.xz / 31.0 - TIME * 0.017).z;
    vec3 c = paint * (0.80 + 0.7 * smoothstep(0.98, 1.22, light));
    ALBEDO = mix(c, deep_water, 1.0 - exp(-length(VERTEX) * 0.0125)) * mix(unlit, vec3(1.0), 0.12);
}" } };
            material.SetShaderParameter("deep_water", DeepColor);
            material.SetShaderParameter("waves", Waves);
            return material;
        }
    }
}
