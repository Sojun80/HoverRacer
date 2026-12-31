using Godot;

namespace HoverRacer
{
    /// <summary>
    /// What SmoothShape's pieces look like: one shader for all its kinds, so a whole house is a single draw.
    /// Windows look into a small room that is worked out per pixel, with curtains and a lamp, and shine at night.
    /// Each copy brings its own colour and a random number (instance custom data).
    /// </summary>
    public static class CraftedLook
    {
        /// <param name="snowy">Snow lies on everything that faces up.</param>
        /// <param name="people">The mesh is a person: arms and body move, each in their own time.</param>
        public static ShaderMaterial Make(bool snowy, bool people = false)
        {
            ShaderMaterial material = RoadSurface.Make(@"
shader_type spatial;
render_mode cull_back, diffuse_lambert_wrap, specular_schlick_ggx;
" + RoadSurface.Common + @"
uniform sampler2D setts : repeat_enable, filter_linear_mipmap_anisotropic;
uniform bool snowy = true;
global uniform vec3 haze;
global uniform float windows;
varying flat vec4 own;
varying vec3 world;
varying vec3 out_;
vec3 pick(float k) {
    k = fract(k);
    if (k < 0.22) return vec3(0.020, 0.024, 0.036);
    if (k < 0.40) return vec3(0.045, 0.075, 0.150);
    if (k < 0.55) return vec3(0.150, 0.130, 0.105);
    if (k < 0.70) return vec3(0.300, 0.035, 0.030);
    if (k < 0.85) return vec3(0.420, 0.440, 0.480);
    return vec3(0.420, 0.250, 0.045);
}
void vertex() {
    own = INSTANCE_CUSTOM;
" + (people ? @"
    float when = own.a * 40.0, beat = 2.6 + own.a * 1.7;
    int limb = int(UV2.x + 0.5);
    if (limb == 1 || limb == 2) {
        // Arms swing about the shoulder: UV2.y is how far, below zero for forward and back.
        float side = limb == 1 ? -1.0 : 1.0, turn = sin(TIME * beat + when + side * 0.5) * abs(UV2.y);
        vec3 joint = vec3(side * 0.20, 1.34, 0.0), v = VERTEX - joint;
        float c = cos(turn), s = sin(turn);
        if (UV2.y > 0.0) { v.xy = mat2(vec2(c, s), vec2(-s, c)) * v.xy; NORMAL.xy = mat2(vec2(c, s), vec2(-s, c)) * NORMAL.xy; }
        else { v.yz = mat2(vec2(c, s), vec2(-s, c)) * v.yz; NORMAL.yz = mat2(vec2(c, s), vec2(-s, c)) * NORMAL.yz; }
        VERTEX = joint + v;
    }
    // Weight from one foot to the other, and a hop now and then for those who cheer.
    float up = smoothstep(0.05, 1.0, VERTEX.y);
    VERTEX.x += sin(TIME * 1.1 + when) * 0.035 * up * VERTEX.y;
    VERTEX.z += sin(TIME * 0.8 + when * 1.7) * 0.02 * up * VERTEX.y;
    VERTEX.y += max(sin(TIME * beat * 2.0 + when), 0.0) * 0.07 * step(0.55, own.a) * max(sin(TIME * 0.35 + when * 3.0), 0.0);
" : @"
    if (COLOR.a > 0.97) {
        // A banner in the wind: UV2.x is how far out from the pole.
        vec3 foot = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
        float wave = sin(TIME * 3.4 - UV2.x * 2.6 + VERTEX.y * 0.9 + foot.x * 0.7 + foot.z) + 0.5 * sin(TIME * 5.9 - UV2.x * 4.1 + VERTEX.y * 1.7 + foot.z);
        VERTEX.z += wave * 0.13 * UV2.x;
        NORMAL.x -= cos(TIME * 3.4 - UV2.x * 2.6 + VERTEX.y * 0.9 + foot.x * 0.7 + foot.z) * 0.40;
    }
") + @"
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    out_ = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
}
// What is behind a pane: where the look meets the room's back wall, sides, floor or ceiling.
vec3 room(vec2 at, vec2 size, vec3 look, float id, float far) {
    float deep = 1.9 + 1.4 * fract(id * 7.3);
    vec3 low = vec3(-0.7, -0.8, 0.0), high = vec3(size.x + 0.7, size.y + 0.55, deep), from = vec3(at, 0.0);
    vec3 to = (mix(low, high, step(vec3(0.0), look)) - from) / (abs(look) + 1e-4) * sign(look + vec3(1e-6));
    to = abs(to);
    float t = min(to.x, min(to.y, to.z));
    vec3 hit = from + look * t;
    vec3 paint = mix(vec3(0.50, 0.27, 0.12), vec3(0.62, 0.45, 0.27), fract(id * 13.7));
    if (t == to.z) {
        // A picture, or a dresser, on the wall opposite.
        vec2 q = vec2(hit.x - size.x * (0.3 + 0.4 * fract(id * 5.1)), hit.y - size.y * 0.62);
        float frame = step(abs(q.x), 0.27) * step(abs(q.y), 0.20), inner = step(abs(q.x), 0.22) * step(abs(q.y), 0.15);
        paint = mix(paint, vec3(0.12, 0.06, 0.03), frame);
        paint = mix(paint, vec3(0.25, 0.32, 0.34) + 0.25 * vec3(q.y * 2.0), inner);
        paint = mix(paint, vec3(0.16, 0.08, 0.04), step(hit.y, size.y * 0.22) * step(0.4, fract(id * 3.3)));
    } else if (t == to.y) {
        paint = look.y < 0.0 ? vec3(0.20, 0.10, 0.05) : vec3(0.42, 0.24, 0.12) * (0.7 + 0.3 * step(0.12, fract(hit.z * 1.6)));
    }
    vec3 lamp = vec3(size.x * 0.5, size.y + 0.15, deep * 0.55);
    vec3 off = hit - lamp;
    vec3 c = paint * (0.35 + 1.5 / (0.55 + dot(off, off) * 0.9));
    // The lamp itself, hanging in the middle.
    vec3 d = normalize(look);
    float near = length(cross(lamp - vec3(0.0, 0.18, 0.0) - from, d));
    c += vec3(1.5, 1.05, 0.55) * smoothstep(0.16, 0.10, near);
    return mix(c, vec3(0.75, 0.46, 0.21), far);
}
void fragment() {
    int kind = int(COLOR.a * 15.0 + 0.5);
    vec3 c = linear(COLOR.rgb), n = normalize(out_), light = vec3(0.0);
    float rough = 0.85, shine = 0.25, away = length(VERTEX), fine = (detail > 0.1 ? 1.0 : 0.0) * (1.0 - smoothstep(40.0, 130.0, away)), metal = 0.0;
    vec3 right = normalize(cross(abs(n.y) > 0.95 ? vec3(0.0, 0.0, 1.0) : vec3(0.0, 1.0, 0.0), n)), above = cross(n, right);
    if (kind == 7) {
        vec2 size = UV2;
        float id = fract(COLOR.r + own.a * 0.731 + 0.011), far = smoothstep(35.0, 120.0, away);
        vec3 look = normalize(world - CAMERA_POSITION_WORLD);
        look = vec3(dot(look, right), look.y, max(-dot(look, n), 0.02));
        bool lit = fract(id * 29.7) < COLOR.g;
        vec3 inside = room(UV, size, look, id, far);
        // Curtains just behind the glass, drawn back to both sides.
        float drawn = size.x * (0.10 + 0.13 * fract(id * 17.9)) * (1.15 - 0.5 * smoothstep(0.35, 0.0, abs(UV.y / size.y - 0.35)));
        float edge = min(UV.x, size.x - UV.x), cloth = smoothstep(0.02, -0.02, edge - drawn);
        cloth = max(cloth, smoothstep(0.02, -0.02, size.y - UV.y - size.y * 0.13 - 0.02 * sin(UV.x * 26.0)));
        vec3 weave = mix(vec3(0.62, 0.16, 0.09), mix(vec3(0.72, 0.60, 0.42), vec3(0.20, 0.30, 0.22), step(0.7, fract(id * 41.0))), step(0.35, fract(id * 23.0)));
        inside = mix(inside, weave * (0.62 + 0.22 * sin(UV.x * 58.0)), cloth * (1.0 - 0.45 * far));
        float power = mix(0.62, 1.55, windows) * (0.80 + 0.35 * fract(id * 31.0));
        inside = lit ? inside * vec3(1.0, 0.80, 0.52) * power : inside * vec3(0.05, 0.06, 0.08) * (0.3 + 0.7 * unlit);
        float rim = pow(1.0 - look.z, 4.0);
        light = inside * (1.0 - 0.7 * rim) + haze * unlit * (0.05 + 0.55 * rim);
        c = vec3(0.02);
        rough = 0.12;
        shine = 0.5;
    } else if (kind == 8) {
        light = c * mix(1.1, 4.5, windows);
        c *= 0.4;
    } else if (kind == 1) {
        // Boards and beams: streaks along the grain, darker in the cracks, silver where the weather gets at it.
        vec4 streak = texture(wear, vec2(UV.y * 0.55 + world.y * 0.13 + 0.17, UV.x * 0.055 + world.x * 0.031 + world.z * 0.027));
        vec4 knot = texture(wear, vec2(UV.y * 0.23, UV.x * 0.11) + world.xz * 0.07);
        c *= mix(1.0, 0.55 + 0.75 * streak.a, 0.4 + 0.6 * fine) * mix(0.86, 1.10, knot.r);
        n = normalize(n + (above * (streak.a - 0.5) + right * (knot.b - 0.5) * 0.3) * 0.5 * fine);
        rough = 0.78;
    } else if (kind == 2) {
        vec4 stain = texture(wear, vec2(UV.x, UV.y) * 0.13 + world.xz * 0.05), rub = texture(grain, UV * 0.9);
        c *= mix(0.86, 1.04, stain.r) * (1.0 - 0.10 * stain.a);
        n = normalize(n + (right * (rub.r - 0.5) + above * (rub.g - 0.5)) * 0.35 * fine);
        rough = 0.95;
    } else if (kind == 3) {
        vec4 s = texture(setts, UV / vec2(2.9, 2.3) + 0.13);
        c = mix(c * 0.38, c * (0.55 + 0.95 * s.b), s.a) * mix(0.85, 1.1, texture(wear, UV * 0.17).r);
        n = normalize(n + (right * (s.r - 0.5) - above * (s.g - 0.5)) * 1.2 * fine);
        rough = 0.9;
    } else if (kind == 5 || kind == 9 || kind == 10 || kind == 11) {
        if (kind == 9) c *= linear(own.rgb);
        if (kind == 10) c *= pick(own.a * 7.31);
        if (kind == 11) c *= mix(pick(own.a * 11.7 + 0.3) * 1.6, linear(own.rgb), step(0.6, fract(own.a * 19.3)));
        if (kind == 9) {
            // A quilted coat: seams across it, puffed between.
            float seam = fract(UV.y / 0.115);
            n = normalize(n + above * (seam - 0.5) * 0.8 * fine);
            c *= mix(1.0, 0.55 + 0.45 * smoothstep(0.0, 0.16, min(seam, 1.0 - seam)), fine);
        } else if (kind == 11) {
            c *= mix(1.0, 0.80 + 0.35 * step(0.5, fract(UV.x * 28.0)), fine); // knitted
        }
        rough = kind == 9 ? 0.6 : 0.95;
    } else if (kind == 6) {
        metal = 0.35;
        rough = 0.42;
        shine = 0.5;
    } else if (kind == 12) {
        rough = 0.6;
        light = c * unlit * 0.06;
    } else if (kind == 13) {
        // Icicles: clear, bright along their edges.
        float rim = pow(1.0 - abs(dot(n, normalize(CAMERA_POSITION_WORLD - world))), 2.0);
        c = mix(vec3(0.28, 0.46, 0.58), vec3(0.85, 0.93, 1.0), rim);
        light = c * unlit * 0.22;
        rough = 0.12;
        shine = 0.7;
    } else if (kind == 14) {
        c *= linear(own.rgb);
        rough = 0.6;
    } else if (kind == 15) {
        c *= linear(own.rgb);
        if (!FRONT_FACING) n = -n;
        light = c * unlit * 0.10;
        rough = 0.9;
    }
    // Snow: a kind of its own, and on whatever faces up.
    vec4 lump = texture(wear, world.xz * 0.043 + world.y * 0.021);
    float lies = kind == 4 ? 1.0 : 0.0;
    if (snowy && kind != 7 && kind != 8 && kind != 13 && kind < 9 && !(kind == 1 && UV2.x > 0.5)) lies = smoothstep(0.62, 0.82, out_.y / max(length(out_), 1e-4) + (lump.r - 0.5) * 0.35);
    if (lies > 0.0) {
        vec4 drift = texture(grain, world.xz * 0.31 + world.y * 0.11);
        vec3 snow = vec3(0.80, 0.83, 0.87) * mix(0.93, 1.05, lump.r);
        n = normalize(mix(n, normalize(n + (vec3(lump.r, 0.5, lump.a) - 0.5) * 0.28 + (vec3(drift.r, 0.5, drift.g) - 0.5) * 0.25 * fine), lies));
        c = mix(c, snow, lies);
        light *= 1.0 - lies;
        rough = mix(rough, 0.9, lies);
        metal *= 1.0 - lies;
    }
    ALBEDO = c;
    EMISSION = light;
    METALLIC = metal;
    ROUGHNESS = rough;
    SPECULAR = shine;
    NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
}", RoadSurface.Setts);
            material.SetShaderParameter("snowy", snowy);
            return material;
        }

        /// <summary>The soft light round a lamp: a disc that always faces you and shines only when the windows do. UV is out from its middle.</summary>
        public static ShaderMaterial Halo()
        {
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
global uniform float windows;
void vertex() {
    vec3 middle = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
    VERTEX = (inverse(MODEL_MATRIX) * vec4(middle + (INV_VIEW_MATRIX * vec4(VERTEX.xy, 0.35, 0.0)).xyz, 1.0)).xyz;
}
void fragment() {
    float r = length(UV * 2.0 - 1.0), soft = clamp(1.0 - r, 0.0, 1.0);
    ALBEDO = vec3(1.0, 0.55, 0.20) * (pow(soft, 3.0) * 0.55 + pow(soft, 12.0) * 0.9) * windows * exp(-length(VERTEX) * 0.004);
}" } };
        }
    }
}
