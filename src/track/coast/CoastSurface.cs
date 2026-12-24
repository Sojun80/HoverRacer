using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The coast's road, kerbs, linings and masonry above PLAIN: sun-bleached
    /// tarmac, setts along the old town, a concrete bridge deck, sand blown on
    /// to the beach road, polished slabs indoors.
    /// </summary>
    public static partial class CoastScenery
    {
        /// <summary>What the road is laid with at sample i.</summary>
        public static int LaidWith(TrackPath path, int i)
        {
            int laid = RoadSurface.Tarmac;
            foreach (CoastPlace p in path.Places)
            {
                bool here = (i >= p.From && i < p.To) || (!path.Open && i - path.Count >= p.From && i - path.Count < p.To);
                if (!here) continue;
                switch (p.Kind)
                {
                    case CoastKind.Tunnel: return RoadSurface.Tunnel;
                    case CoastKind.GlassTunnel: return RoadSurface.Seabed;
                    case CoastKind.GrandHotel:
                    case CoastKind.Aquarium: return RoadSurface.Hall;
                    case CoastKind.Bridge: laid = RoadSurface.Bridge; break;
                    case CoastKind.Village: laid = RoadSurface.Town; break;
                    case CoastKind.Beach: laid = RoadSurface.Beach; break;
                }
            }

            return laid;
        }

        public static ShaderMaterial FineRoadMaterial()
        {
            ShaderMaterial material = RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_schlick_ggx;
" + RoadSurface.Common + @"
uniform sampler2D setts : repeat_enable, filter_linear_mipmap_anisotropic;
uniform vec3 shade : source_color;
uniform float ceiling;
varying vec4 at;
varying flat float laid;
varying vec3 up_view;
varying vec3 right_view;
void vertex() {
    at = CUSTOM0;
    laid = floor(CUSTOM3.r * 255.0 + 0.5);
    up_view = (MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
    right_view = (MODELVIEW_MATRIX * vec4(TANGENT, 0.0)).xyz;
}
void fragment() {
    float side = at.x, along = at.y, wx = fwidth(at.x), wy = fwidth(at.y);
    float edge = at.z - abs(side); // metres in from the nearer edge
    vec4 g = texture(grain, at.xy / 3.0);
    vec4 w = texture(wear, at.xy / vec2(31.0, 47.0));
    vec4 w2 = texture(wear, at.xy / 12.3 + 0.37);
    vec2 slope = g.rg - 0.5;
    float grit = 0.8, gloss = 0.12, stripe = bars(along, wy, 8.0, 4.0);
    // Sun-bleached tarmac: broad bands to read speed by, stains, streaks along the way everyone drives.
    vec3 base = vec3(0.138, 0.139, 0.144) * mix(0.89, 1.11, stripe) * mix(0.80, 1.17, w.r) * mix(0.90, 1.08, w2.r);
    float used = exp(-pow((abs(side) - at.z * 0.36) / (at.z * 0.16), 2.0));
    base *= 1.0 - 0.20 * used * (0.35 + 0.9 * w.a);
    float seal = 0.0;
    bool inside = laid > 3.5;
    if (laid < 0.5 || (laid > 1.5 && laid < 3.5)) {
        // Tarred cracks and a paving joint now and then.
        seal = max(w2.g * 0.85, max(lines(along, wy, 48.0, 0.09), band(abs(side + at.z * 0.5), wx, 0.0, 0.035) * 0.7));
    } else if (laid < 1.5) {
        // Bridge: pale concrete slabs, fine grooves along them and steel joints.
        base = vec3(0.270, 0.262, 0.242) * mix(0.93, 1.07, stripe) * mix(0.82, 1.12, w.r) * mix(0.92, 1.06, w2.r) * (1.0 - 0.13 * used * (0.3 + w.a));
        base *= 1.0 - 0.16 * lines(side, wx, 0.16, 0.05);
        float gap = lines(along, wy, 24.0, 0.16);
        base = mix(base, vec3(0.30, 0.31, 0.32), max(lines(along, wy, 24.0, 0.60) - gap, 0.0) * 0.55);
        seal = max(gap, max(w2.g * 0.35, lines(side, wx, at.z, 0.05) * 0.6));
        grit = 0.45;
    }
    if (laid > 1.5 && laid < 2.5) {
        // Old town: a gutter of warm setts down both sides.
        vec4 s = texture(setts, at.xy / 1.6);
        float on = 1.0 - smoothstep(-wx, wx, edge - 2.3);
        float kerbstone = band(edge, wx, 2.3, 2.52);
        vec3 stone = mix(vec3(0.105, 0.092, 0.075), vec3(0.255, 0.215, 0.170) * (0.30 + 1.4 * s.b), s.a) * mix(0.8, 1.15, w.r);
        base = mix(base, stone, on);
        base = mix(base, vec3(0.30, 0.275, 0.235) * (0.7 + 0.5 * g.b), kerbstone);
        slope = mix(slope, (s.rg - 0.5) * 1.3, on);
        seal *= 1.0 - on;
    } else if (laid > 2.5 && laid < 3.5) {
        // Beach road: sand blown in from the edges. Thin, so it can't be taken for a drift.
        float dust = smoothstep(0.30, 0.95, w.r * 0.55 + w2.r * 0.55 + 0.42 - edge * 0.30) * 0.62;
        base = mix(base, vec3(0.50, 0.40, 0.26) * (0.75 + 0.5 * g.b), dust);
        seal *= 1.0 - dust;
    } else if (inside && laid < 4.5) {
        base *= vec3(0.80, 0.82, 0.86);
        seal = max(w2.g * 0.5, lines(along, wy, 24.0, 0.10));
        gloss = 0.55;
        grit = 0.35;
    } else if (laid > 4.5 && laid < 5.5) {
        // Indoors: big polished slabs in two stones, with a dark border.
        float lane = floor(side / 2.5);
        float other = mix(bars(along + mod(lane, 2.0) * 2.5, wy, 5.0, 2.5), 0.5, smoothstep(0.3, 1.2, wx));
        base = mix(vec3(0.235, 0.140, 0.092), vec3(0.560, 0.505, 0.410), other) * mix(0.90, 1.08, w2.r) * (1.0 - 0.10 * smoothstep(0.55, 0.75, w2.b));
        base = mix(base, vec3(0.030, 0.045, 0.055), band(edge, wx, 1.2, 2.0));
        seal = max(lines(side, wx, 2.5, 0.03), lines(along, wy, 2.5, 0.03)) * 0.5;
        gloss = 0.75;
        grit = 0.05;
    } else if (laid > 5.5) {
        base *= vec3(0.72, 0.92, 0.98);
        seal = lines(along, wy, 10.0, 0.10) * 0.8;
        gloss = 0.5;
        grit = 0.3;
    }
    base *= mix(1.0, 0.42 + 1.22 * g.b, 0.35 + 0.65 * grit);
    base = mix(base, base * 0.30, min(seal, 1.0));
    float cut = at.w < at.z - 0.02 ? band(side + at.w, wx, 0.0, 0.14) : 0.0;
    base = mix(base, vec3(0.02), cut);

    // The broken white line, worn thin in places.
    float mark = band(abs(side), wx, 0.0, 0.28) * stripe;
    mark *= 1.0 - 0.70 * smoothstep(0.80, 0.98, w2.b * 0.75 + g.a * 0.35);
    base = mix(base, vec3(0.80, 0.79, 0.75) * (0.86 + 0.2 * g.b), mark);

    vec3 up = normalize(up_view), right = normalize(right_view), ahead = normalize(cross(up, right));
    if (dot(up, VIEW) < 0.0) up = -up;
    vec3 n = normalize(up - (right * slope.x + ahead * slope.y) * grit * 1.1 * smoothstep(0.1, 0.5, detail));
    NORMAL = n;
    ROUGHNESS = mix(0.95, 0.40, gloss);
    SPECULAR = inside ? 0.0 : 0.35;
    if (inside) {
        // No sun in here. Even light, and the lamps along the roof mirrored in the floor.
        vec3 light = shade * (0.88 + 0.35 * dot(n, up) - 0.35);
        vec3 back = reflect(-VIEW, up); // not n: the grain would break the lamps' streaks into specks
        float rise = max(dot(back, up), 0.02), t = ceiling / rise;
        float fresnel = 0.05 + 0.95 * pow(1.0 - clamp(dot(VIEW, up), 0.0, 1.0), 4.0);
        vec3 shine = vec3(0.0);
        if (laid < 4.5) {
            float x = side + dot(back, right) * t, z = along + abs(dot(back, ahead)) * t * sign(dot(back, ahead));
            shine = vec3(1.0, 0.95, 0.82) * band(x, 2.0 + t * 0.08, -at.z * 0.31, at.z * 0.31) * mix(0.5, bars(z, 3.0 + t * 0.10, 8.0, 4.0), 0.8) * (0.80 + 0.45 * g.b);
        } else if (laid > 5.5) {
            // Light dancing down through the water.
            vec2 p = at.xy / 23.0;
            float a = texture(wear, p + TIME * vec2(0.010, 0.006)).r, b = texture(wear, p * 1.3 - TIME * vec2(0.007, 0.011)).r;
            light *= 0.86 + 0.75 * pow(1.0 - abs(a - b), 9.0);
            shine = vec3(0.10, 0.42, 0.48);
        } else {
            shine = vec3(0.42, 0.40, 0.36);
        }
        ALBEDO = vec3(0.0);
        EMISSION = base * light + shine * fresnel * gloss * 0.8 * (1.0 - 0.7 * seal);
    } else {
        ALBEDO = base;
        EMISSION = base * 0.10 * unlit;
    }
}", RoadSurface.Setts);
            material.SetShaderParameter("shade", new Color(0.86f, 0.88f, 0.90f));
            material.SetShaderParameter("ceiling", CoastTerrain.Ceiling);
            return material;
        }

        /// <summary>Kerbs, edge strips and lines: thick paint on concrete, chipped along the blocks' edges, lit by the sun.</summary>
        private static ShaderMaterial FineKerbMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_schlick_ggx;
" + RoadSurface.Common + @"
void fragment() {
    float wx = fwidth(UV.x), wy = fwidth(UV.y), tall = UV2.x;
    vec4 g = texture(grain, UV / 2.4);
    vec4 w = texture(wear, UV / vec2(7.0, 5.0));
    vec4 w2 = texture(wear, UV.yx / vec2(23.0, 31.0));
    vec3 paint = linear(COLOR.rgb) * mix(0.84, 1.06, w2.r) * (0.88 + 0.24 * g.b);
    // Chips: most along the joints between blocks and along both rims.
    float block = abs(fract(UV.x / 4.0 + 0.5) - 0.5) * 4.0;
    float rim = min(UV.y, tall - UV.y);
    float weak = 0.24 * exp(-block * 6.0) + 0.22 * exp(-rim * 11.0) + 0.10 * w2.r;
    float chip = smoothstep(0.80, 0.90, w.b * 0.66 + g.a * 0.25 + weak) * step(0.5, tall);
    vec3 c = mix(paint, vec3(0.36, 0.35, 0.32) * (0.6 + 0.7 * g.b), chip * 0.70);
    // Dark scuffs along the way you drive.
    c *= 1.0 - 0.17 * smoothstep(0.60, 0.95, texture(wear, UV.yx * vec2(0.13, 0.021)).a) * step(0.5, tall);
    c *= 1.0 - 0.60 * lines(UV.x, wx, 4.0, 0.05) * step(0.5, tall);
    vec3 n = normalize(NORMAL);
    if (dot(n, VIEW) < 0.0) n = -n;
    NORMAL = n;
    ALBEDO = c * 0.78;
    ROUGHNESS = 0.55 + 0.4 * chip;
    SPECULAR = 0.35;
    EMISSION = c * 0.32 * unlit; // so the colours still read in shade
}");
        }

        /// <summary>Tunnel tiles: small, glazed, with grout and the odd stain. Lamps stay plain and bright.</summary>
        private static ShaderMaterial FineLiningMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
" + RoadSurface.Common + @"
void fragment() {
    float wx = fwidth(UV.x), wy = fwidth(UV.y);
    vec3 c = linear(COLOR.rgb);
    if (COLOR.r < 0.99) {
        vec4 w = texture(wear, UV / vec2(13.0, 9.0)), w2 = texture(wear, UV.yx / vec2(5.0, 37.0));
        float row = floor(UV.y / 0.30);
        float grout = max(lines(UV.y, wy, 0.30, 0.018), 0.5 * lines(UV.x + mod(row, 2.0) * 0.30, wx, 0.60, 0.018)); // upright joints fainter: they flicker past
        float near = 1.0 - smoothstep(0.02, 0.08, max(wx, wy));
        float own = mix(0.5, hash(vec2(row, floor(UV.x / 0.60 + mod(row, 2.0) * 0.5))), near);
        c *= mix(0.90, 1.10, own) * mix(0.80, 1.12, w.r) * (1.0 - 0.45 * grout) * (1.0 - 0.18 * w2.a);
        c *= 1.0 - 0.5 * lines(UV.x, wx, 12.0, 0.12);
    }
    ALBEDO = c;
}");
        }

        /// <summary>Everything built of concrete or stone beside the road, in its own colour. The pattern is laid by position, so it needs no UVs.</summary>
        private static ShaderMaterial MasonryMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
" + RoadSurface.Common + @"
varying vec3 world;
varying vec3 facing;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; facing = NORMAL; }
void fragment() {
    vec3 f = abs(facing);
    vec2 p = f.y > 0.6 ? world.xz : (f.x > f.z ? world.zy : world.xy);
    vec4 g = texture(grain, p / 3.4), w = texture(wear, p / 19.0), w2 = texture(wear, p / 6.1 + 0.2);
    vec3 c = linear(COLOR.rgb) * 0.875;
    c *= mix(0.80, 1.09, w.r) * mix(0.90, 1.06, w2.r) * (0.80 + 0.40 * g.b) * (1.0 - 0.35 * w2.g);
    float bare = 1.0 - smoothstep(0.10, 0.45, max(COLOR.r, max(COLOR.g, COLOR.b)) - min(COLOR.r, min(COLOR.g, COLOR.b)));
    if (f.y < 0.6) c *= 1.0 - 0.14 * bare * smoothstep(0.55, 0.95, texture(wear, vec2(p.x / 21.0, p.y / 60.0)).a); // rain streaks, not on painted boards
    ALBEDO = c;
    ROUGHNESS = 0.88;
}");
        }

        /// <summary>A puddle: the same light blue that says slippery, with slow ripples, the sky in it and a glint of sun.</summary>
        public static ShaderMaterial PuddleMaterial()
        {
            ShaderMaterial material = RoadSurface.Make(@"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
" + RoadSurface.Common + @"
global uniform vec3 sun;
global uniform vec3 glint;
varying vec3 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    vec3 look = normalize(world - CAMERA_POSITION_WORLD);
    vec2 a = texture(wear, world.xz / 21.0 + TIME * vec2(0.011, 0.007)).rb, b = texture(wear, world.xz / 13.0 - TIME * vec2(0.009, 0.013)).br;
    vec3 n = normalize(vec3((a.x - b.y) * 0.13, 1.0, (a.y - b.x) * 0.06));
    vec3 back = reflect(look, n);
    float edge = pow(1.0 - clamp(-look.y, 0.0, 1.0), 4.0);
    vec3 sky = mix(vec3(0.42, 0.68, 0.88), vec3(0.07, 0.28, 0.68), smoothstep(0.02, 0.55, back.y));
    vec3 c = mix(vec3(0.16, 0.45, 0.82), sky, 0.35 + 0.55 * edge) * (0.90 + 0.30 * (a.x - b.y));
    c = c * unlit + vec3(1.0, 0.95, 0.82) * glint * pow(max(dot(back, sun), 0.0), 500.0) * 1.2;
    ALBEDO = c;
    ALPHA = mix(0.70, 0.94, edge);
}");
            return material;
        }

        /// <summary>Drifted sand: ripples and grain in place of one flat colour, in the same colour.</summary>
        public static ShaderMaterial SandPatchMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_disabled;
" + RoadSurface.Common + @"
varying vec3 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    vec4 g = texture(grain, world.xz / 1.7), w = texture(wear, world.xz / 14.0);
    float wide = fwidth(world.x) + fwidth(world.z);
    float ripple = sin((world.x + world.z * 0.6) * 9.0 + w.r * 14.0) * (1.0 - smoothstep(0.08, 0.35, wide));
    vec3 c = vec3(0.612, 0.420, 0.181) * mix(0.90, 1.10, w.r) * (0.86 + 0.28 * g.b) * (1.0 + 0.10 * ripple);
    ALBEDO = c;
    EMISSION = c * 0.10 * unlit;
}");
        }
    }
}
