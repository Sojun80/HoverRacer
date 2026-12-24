using Godot;

namespace HoverRacer
{
    /// <summary>Shaders for the richer Midnight Skyway. The plain TowerMaterial stays as it is, for level 0.</summary>
    public static partial class CityScenery
    {
        private const string NightSky = @"
vec3 night_in(vec3 way) {
    vec3 c = mix(vec3(0.20, 0.045, 0.26), vec3(0.035, 0.012, 0.10), smoothstep(0.0, 0.5, way.y));
    c = mix(vec3(0.05, 0.03, 0.09), c, smoothstep(-0.15, 0.05, way.y));
    // Other buildings' lights, smeared.
    float streak = sin(atan(way.x, way.z) * 42.0) * sin(way.y * 37.0 + way.x * 9.0);
    c = mix(c, haze * (0.45 + 0.4 * way.y), daytime());
    return c + vec3(0.10, 0.07, 0.15) * smoothstep(0.72, 1.0, streak) * smoothstep(0.35, 0.0, abs(way.y));
}
";

        /// <summary>
        /// Every small piece in the city: shaded as if lit from the street and
        /// the haze. The colour's alpha says what a surface is made of (see
        /// Shape). A copy's number above 0 makes its lamps blink.
        /// </summary>
        private static ShaderMaterial CityPieceMaterial()
        {
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
uniform float detail = 1.0;
varying flat vec4 paint;
varying float glow;
" + Daylight + NightSky + @"
void vertex() {
    float kind = COLOR.a;
    bool tinted = (kind > 0.85 && kind < 0.95) || (kind > 0.65 && kind < 0.75) || kind < 0.15;
    paint = vec4(pow(COLOR.rgb * (tinted ? INSTANCE_CUSTOM.rgb : vec3(1.0)), vec3(2.2)), kind);
    float rate = INSTANCE_CUSTOM.a;
    glow = rate > 0.001 ? mix(0.12, 1.0, smoothstep(0.55, 0.9, sin(TIME * rate + dot(MODEL_MATRIX[3].xz, vec2(0.7, 1.3))))) : 1.0;
}
void fragment() {
    float kind = paint.a;
    vec3 normal = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
    if (kind < 0.3) {
        ALBEDO = paint.rgb * 1.45 * glow;
    } else {
        vec3 light = mix(vec3(0.42, 0.26, 0.52), vec3(0.30, 0.28, 0.58), normal.y * 0.5 + 0.5);
        light *= 0.75 + 0.40 * dot(normal, normalize(vec3(0.5, 0.35, 0.8)));
        vec3 c = paint.rgb * light * 0.80;
        vec3 way = normalize((INV_VIEW_MATRIX * vec4(reflect(-VIEW, NORMAL), 0.0)).xyz);
        float edge = pow(1.0 - clamp(dot(VIEW, NORMAL), 0.0, 1.0), 3.0);
        if (kind < 0.85) c += night_in(way) * (kind < 0.5 ? 0.55 + 0.6 * edge : 0.18 + 0.55 * edge);
        ALBEDO = c + by_day(paint.rgb * 0.85, normal);
    }
}" } };
        }

        /// <summary>
        /// The same towers as TowerMaterial, with the same windows lit. Close
        /// up a lit window shows a room behind it, drawn by following the line
        /// of sight into a box; dark ones mirror the sky; and each tower gets
        /// one of four kinds of front.
        /// </summary>
        private static ShaderMaterial FineTowerMaterial(ShaderMaterial plain)
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, shadows_disabled;
uniform vec4 portal_at[2];
uniform vec4 portal_way[2];
uniform float round_radius = 0.0;
uniform float detail = 1.0;
varying vec3 local;
varying vec3 face;
varying vec3 world;
varying vec2 seed;
varying flat vec3 size;
varying flat vec3 axis_x;
varying flat vec3 axis_z;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float box(float v, float a, float b, float soft) { return smoothstep(a - soft, a + soft, v) * (1.0 - smoothstep(b - soft, b + soft, v)); }
" + Daylight + NightSky + @"
void vertex() {
    size = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
    axis_x = MODEL_MATRIX[0].xyz / size.x;
    axis_z = MODEL_MATRIX[2].xyz / size.z;
    local = (VERTEX + 0.5) * size;
    face = NORMAL;
    seed = COLOR.rg;
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
void fragment() {
    for (int k = 0; k < 2; k++) {
        if (portal_at[k].w > 0.0) {
            vec3 d = world - portal_at[k].xyz;
            vec3 way = portal_way[k].xyz;
            float across = abs(d.x * way.z - d.z * way.x);
            if (across < portal_at[k].w && d.y > -2.0 && d.y < portal_way[k].w && abs(dot(d, way)) < 22.0) discard;
        }
    }
    vec3 base = mix(vec3(0.006, 0.008, 0.022), vec3(0.016, 0.008, 0.028), seed.y);
    if (abs(face.y) > 0.5) {
        // Roof: paving slabs and a parapet's shade.
        vec2 slab = abs(fract(local.xz / 3.0) - 0.5);
        float aa = clamp(fwidth(local.x) + fwidth(local.z), 0.0, 3.0);
        float line = smoothstep(0.46, 0.49, max(slab.x, slab.y)) * (1.0 - smoothstep(0.2, 0.8, aa));
        ALBEDO = mix(base * 0.7, vec3(0.030, 0.022, 0.050) * (0.85 + 0.3 * hash(floor(local.xz / 3.0))) * (1.0 - 0.5 * line), detail) + by_day(vec3(0.24) * (0.85 + 0.3 * hash(floor(local.xz / 3.0))) * (1.0 - 0.4 * line * detail), vec3(0.0, 1.0, 0.0));
    } else {
        bool round_one = round_radius > 0.0, sideways = abs(face.x) > 0.5;
        float along = round_one ? atan(local.x - round_radius, local.z - round_radius) * round_radius : (sideways ? local.z : local.x);
        float wide = round_one ? 1e5 : (sideways ? size.z : size.x);
        vec2 cell = vec2(along / 2.3, local.y / 3.3);
        vec2 id = floor(cell);
        vec2 f = fract(cell);
        float h = hash(id + floor(seed.x * 971.0) + (round_one ? 0.0 : abs(face.x) * 37.0));
        float row = hash(vec2(id.y, floor(seed.x * 613.0)));
        float share = 0.10 + 0.26 * seed.x;
        float lit = step(1.0 - share, h) + step(0.93, row) * 0.6;
        vec3 warm = vec3(1.0, 0.72, 0.42), cool = vec3(0.45, 0.75, 1.0), pink = vec3(1.0, 0.42, 0.80);
        vec3 tone = seed.y < 0.45 ? cool : (seed.y < 0.8 ? warm : pink);
        vec2 aa = clamp(vec2(fwidth(cell.x), fwidth(cell.y)), vec2(0.002), vec2(1.0));
        float blur = clamp(max(aa.x, aa.y) * 1.6 - 0.3, 0.0, 1.0);
        float near = (1.0 - smoothstep(0.05, 0.22, max(aa.x, aa.y))) * detail;

        // Four kinds of front: punched windows, tall glass, long bands, and ribs.
        float kind = floor(fract(seed.x * 17.3 + seed.y * 5.1) * 4.0);
        vec4 plain = vec4(0.18, 0.82, 0.25, 0.75);
        vec4 shape = kind < 0.5 ? vec4(0.16, 0.84, 0.22, 0.80) : (kind < 1.5 ? vec4(0.05, 0.95, 0.10, 0.92) : (kind < 2.5 ? vec4(0.02, 0.98, 0.28, 0.82) : vec4(0.22, 0.78, 0.08, 0.94)));
        shape = mix(plain, shape, detail);
        float window = box(f.x, shape.x, shape.y, aa.x * 0.6) * box(f.y, shape.z, shape.w, aa.y * 0.6);

        // The line of sight, in the wall's own directions: along, up, in.
        vec3 look = normalize(world - CAMERA_POSITION_WORLD);
        vec3 out_way = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
        vec3 side = round_one ? normalize(vec3(out_way.z, 0.0, -out_way.x)) : (sideways ? axis_z : axis_x);
        vec3 ray = vec3(dot(look, side), look.y, max(-dot(look, out_way), 0.02));

        vec3 inside = tone;
        if (near > 0.01) {
            vec3 room = vec3(2.3, 3.3, 3.6);
            vec3 at = vec3(f.x * room.x, f.y * room.y, 0.0);
            vec3 far = vec3(ray.x > 0.0 ? room.x - at.x : at.x, ray.y > 0.0 ? room.y - at.y : at.y, room.z) / max(abs(ray), vec3(1e-4));
            float hit = min(min(far.x, far.y), far.z);
            vec3 p = at + ray * hit;
            float who = hash(id * 1.7 + seed.x * 53.0);
            vec3 wall = mix(vec3(0.62), vec3(0.45, 0.55, 0.72), who) * (0.55 + 0.45 * (1.0 - p.z / room.z));
            if (far.z <= hit + 1e-3) {
                // The back wall: a shelf, a picture or a doorway, and someone's outline now and then.
                float item = box(p.x, 0.35, 1.25, 0.03) * box(p.y, 0.5, 1.5 + who, 0.03);
                wall *= 1.0 - 0.6 * item * step(0.4, who);
                float person = box(p.x, 1.45, 1.85, 0.05) * step(p.y, 1.9) * step(0.78, who);
                wall *= 1.0 - 0.75 * person;
                wall = mix(wall, vec3(0.9, 0.5, 0.8), box(p.x, 1.35, 2.0, 0.03) * box(p.y, 1.7, 2.3, 0.03) * step(who, 0.3) * 0.7);
            } else if (far.y <= hit + 1e-3) {
                wall = ray.y > 0.0 ? vec3(0.55) + vec3(1.6) * box(p.x, 0.6, 1.7, 0.05) * box(p.z, 0.9, 1.5, 0.05) : vec3(0.22, 0.18, 0.20);
            }
            // Blinds part way down in some.
            float drop = step(0.62, fract(who * 7.0)) * step(1.0 - 0.6 * fract(who * 13.0), (f.y - shape.z) / (shape.w - shape.z));
            wall = mix(wall, vec3(0.62) * (0.7 + 0.3 * step(0.4, fract(at.y * 7.0))), drop * 0.8);
            inside = mix(tone, tone * wall * 1.75, near);
        }
        float bright = 0.45 + 0.55 * fract(h * 57.0);
        float amount = mix(lit * window * bright, share * 0.22, blur);

        // The wall itself: panels, floor lines, piers, and shade under each ledge.
        vec3 wall_color = base;
        float solid = 1.0 - window;
        float seam = max(box(f.y, 0.0, 0.035, aa.y), box(fract(along / 4.6), 0.0, 0.012, aa.x * 0.5));
        float pier = kind > 2.5 ? box(f.x, 0.0, 0.14, aa.x) + box(f.x, 0.86, 1.0, aa.x) : box(fract(along / 9.2), 0.0, 0.07, aa.x * 0.25);
        vec3 stone = mix(vec3(0.026, 0.024, 0.052), vec3(0.044, 0.026, 0.060), seed.y) * (0.80 + 0.35 * hash(vec2(floor(along / 4.6), id.y) + seed));
        stone *= 1.0 - 0.45 * seam + 0.55 * pier;
        wall_color = mix(base, stone, solid * detail * (1.0 - blur * 0.75));
        // Dark glass mirrors the sky; frames catch a little light.
        vec3 mirror = night_in(reflect(look, out_way)) * (0.22 + 0.55 * pow(1.0 - clamp(ray.z, 0.0, 1.0), 4.0));
        wall_color += mirror * window * (1.0 - min(lit, 1.0) * 0.75) * detail * (1.0 - blur);
        float frame = window * (1.0 - box(f.x, shape.x + 0.03, shape.y - 0.03, aa.x * 0.5) * box(f.y, shape.z + 0.022, shape.w - 0.022, aa.y * 0.5));
        frame = max(frame, window * box(f.x, 0.49, 0.51, aa.x * 0.5) * step(kind, 1.5));
        vec3 spill = vec3(0.055, 0.016, 0.060) * exp(-local.y / 34.0);
        vec3 c = wall_color + (inside * amount + spill) * (1.0 - 0.8 * daytime());
        vec3 front = mix(vec3(0.30, 0.32, 0.36), vec3(0.42, 0.36, 0.33), seed.y) * (0.85 + 0.25 * hash(vec2(floor(along / 4.6), id.y) + seed)) * (1.0 - 0.3 * seam * detail + 0.12 * min(pier, 1.0) * detail);
        c += by_day(mix(front, vec3(0.05, 0.07, 0.10), mix(window, 0.4, blur)), out_way);
        c = mix(c, vec3(0.055, 0.050, 0.085), frame * near * 0.8);
        ALBEDO = c;
    }
}" } };
            foreach (string name in new[] { "portal_at", "portal_way", "round_radius" })
            {
                Variant value = plain.GetShaderParameter(name);
                if (value.VariantType != Variant.Type.Nil) material.SetShaderParameter(name, value);
            }

            return material;
        }

        /// <summary>
        /// The same lit shops and garage walls as LiningMaterial, bay for bay.
        /// Behind the shop glass there is now a room: shelves of goods on the
        /// back wall, a counter, lamps in the ceiling. UVs are metres.
        /// </summary>
        private static ShaderMaterial FineLiningMaterial(bool garage)
        {
            string body = garage ? @"
    float x = fract(UV.x / 8.0) * 8.0, y = UV.y, n = floor(UV.x / 8.0);
    vec3 mint = vec3(0.10, 1.0, 0.45);
    float worn = 0.75 + 0.5 * noise(UV * vec2(0.5, 0.22) + n);
    if (kind > 0.9) {
        c = vec3(0.035, 0.04, 0.045) * worn;
        c = mix(c, vec3(0.16, 0.18, 0.18), box(fract(UV.x / 2.7) * 2.7, 0.0, 0.10, aa.x) * near);
    } else if (kind > 0.6) {
        c = vec3(0.022, 0.026, 0.032) * worn;
        // Ribs across, and pipes and a cable tray running along.
        c += vec3(0.020, 0.024, 0.026) * box(fract(UV.x / 2.0) * 2.0, 0.0, 0.28, aa.x) * near;
        for (float k = -1.0; k < 2.0; k += 2.0) {
            float d = (UV.y - k * 6.2) / 0.32;
            c = mix(c, mix(vec3(0.05, 0.10, 0.12), vec3(0.20, 0.30, 0.32), clamp(1.0 - abs(d + 0.35), 0.0, 1.0)), step(abs(d), 1.0) * near);
            c = mix(c, vec3(0.10, 0.11, 0.12) * step(0.3, fract(UV.x * 3.0)), box(UV.y, k * 7.4 - 0.3, k * 7.4 + 0.3, aa.y) * near);
        }
        c += vec3(0.75, 1.0, 0.92) * box(x, 3.6, 4.4, aa.x) * step(abs(UV.y), 5.0) * 1.25;
        c += vec3(0.03, 0.045, 0.045) * smoothstep(3.0, 0.0, abs(x - 4.0));
    } else {
        float glow = smoothstep(4.0, 0.0, abs(x - 4.0)) * smoothstep(-2.0, 9.0, y);
        c = (vec3(0.055, 0.066, 0.078) + vec3(0.14, 0.19, 0.18) * glow) * worn;
        // Cast in panels with bolt holes, stains running down, a bay number and a fire hose here and there.
        vec2 q = vec2(fract(UV.x / 2.0) * 2.0, fract(y / 2.4) * 2.4);
        c *= 1.0 - near * 0.45 * max(box(q.x, 0.0, 0.03, aa.x), box(q.y, 0.0, 0.03, aa.y));
        c *= 1.0 - near * 0.6 * smoothstep(0.09, 0.06, length(abs(q - vec2(1.0, 1.2)) - vec2(0.6, 0.7)));
        c *= 1.0 - 0.35 * smoothstep(0.55, 0.9, noise(vec2(UV.x * 1.6, y * 0.13)));
        float mark = box(x, 2.2, 5.6, aa.x) * box(y, 2.6, 5.4, aa.y) * step(0.45, hash(vec2(n, 7.0)));
        vec2 g = vec2((x - 2.2) / 3.4, (y - 2.6) / 2.8);
        float bars = max(step(abs(fract(g.x * 2.0) - 0.22), 0.13), step(abs(fract(g.y * 2.0 + hash(vec2(n, floor(g.x * 2.0)))) - 0.5), 0.12) * step(fract(g.x * 2.0), 0.85));
        c = mix(c, vec3(0.42, 0.50, 0.50) * worn, mark * bars * near * 0.8);
        c = mix(c, vec3(0.15, 0.165, 0.18) * worn, box(x, 0.0, 0.9, aa.x));
        c += mint * box(y, 1.5, 1.95, aa.y) * 0.9;
        float stripe = step(0.5, fract((UV.x + y * 1.2) / 1.6));
        c = mix(c, mix(vec3(0.02), mint * 0.32, stripe), box(x, 0.0, 0.9, aa.x) * box(y, 2.2, 4.6, aa.y));
    }" : @"
    float bay = 9.0, n = floor(UV.x / bay), x = fract(UV.x / bay) * bay, y = UV.y;
    vec3 tone = palette(hash(vec2(n, kind < 0.2 ? 3.0 : 11.0)));
    if (kind > 0.9) {
        // Pavement slabs, shining with the shops' light.
        vec2 q = fract(vec2(UV.x / 1.5, UV.y / 1.1));
        c = mix(vec3(0.030, 0.026, 0.045), vec3(0.055, 0.045, 0.08), step(0.5, fract(UV.x / 3.0))) * (0.8 + 0.4 * hash(floor(vec2(UV.x / 1.5, UV.y / 1.1))));
        c *= 1.0 - 0.5 * near * max(box(q.x, 0.0, 0.03, aa.x), box(q.y, 0.0, 0.04, aa.y));
        c += tone * 0.16 * smoothstep(0.0, 4.0, UV.y) * (0.6 + 0.6 * noise(UV * 1.6));
    } else if (kind > 0.6) {
        // Ceiling: slats either side of the lamps.
        c = vec3(0.014, 0.012, 0.026) * (1.0 + 1.4 * step(0.45, fract(UV.x / 0.5)) * near);
        float bar = box(x, 4.0, 5.0, aa.x);
        c += vec3(0.30, 0.38, 0.60) * 0.16 * smoothstep(2.6, 0.0, abs(x - 4.5));
        c += vec3(0.62, 0.78, 1.0) * bar * 1.15 * step(abs(UV.y), 9.0);
        c += vec3(1.0, 0.12, 0.5) * box(abs(UV.y), 10.0, 10.5, aa.y) * 1.2;
    } else {
        float shade = 0.55 + 0.45 * hash(vec2(n, 5.0));
        // Tiles between the shops, ribbed panels above them.
        vec2 q = fract(vec2(UV.x / 0.6 + 0.5 * mod(floor(y / 0.3), 2.0), y / 0.3));
        c = vec3(0.034, 0.028, 0.056) * (0.75 + 0.5 * hash(floor(vec2(UV.x / 0.6 + 0.5 * mod(floor(y / 0.3), 2.0), y / 0.3))));
        c *= 1.0 - 0.5 * near * max(box(q.x, 0.0, 0.06, aa.x), box(q.y, 0.0, 0.10, aa.y));
        c += tone * 0.05 * smoothstep(3.5, 0.0, abs(y - 2.5));
        float glass = box(x, 0.9, 8.1, aa.x) * box(y, 0.8, 4.3, aa.y);
        // Follow the line of sight into the shop.
        vec3 look = normalize(world - CAMERA_POSITION_WORLD);
        vec3 px = dFdx(world), py = dFdy(world);
        vec2 ux = dFdx(UV), uy = dFdy(UV);
        float det = ux.x * uy.y - ux.y * uy.x;
        vec3 along = normalize((px * uy.y - py * ux.y) * sign(det) + vec3(1e-6)), up = vec3(0.0, 1.0, 0.0);
        vec3 inward = normalize(cross(along, up));
        inward *= sign(dot(inward, look) + 1e-5);
        vec3 ray = vec3(dot(look, along), look.y, max(dot(look, inward), 0.02));
        vec3 size = vec3(7.2, 3.5, 4.5), at = vec3(clamp(x - 0.9, 0.0, 7.2), clamp(y - 0.8, 0.0, 3.5), 0.0);
        vec3 far = vec3(ray.x > 0.0 ? size.x - at.x : at.x, ray.y > 0.0 ? size.y - at.y : at.y, size.z) / max(abs(ray), vec3(1e-4));
        float hit = min(min(far.x, far.y), far.z);
        vec3 p = at + ray * hit;
        vec3 room = mix(vec3(0.75), tone, 0.55);
        if (far.y <= hit + 1e-3) {
            room *= ray.y > 0.0 ? 0.5 + 2.2 * box(fract(p.x / 1.8) * 1.8, 0.5, 1.3, 0.05) * box(fract(p.z / 1.5) * 1.5, 0.4, 0.9, 0.05) : 0.28 + 0.10 * step(0.5, fract(floor(p.x) * 0.5 + floor(p.z) * 0.5));
        } else {
            // Shelves of boxes and bottles, side walls and back.
            float across = far.z <= hit + 1e-3 ? p.x : p.z + 20.0;
            float shelf = floor(p.y / 0.7), item = floor(across / 0.32), pick = hash(vec2(item, shelf + n * 7.0));
            float tall = 0.25 + 0.36 * pick, goods = step(fract(p.y / 0.7) * 0.7, tall) * step(0.15, fract(across / 0.32)) * step(0.15, hash(vec2(item, shelf + 31.0)));
            vec3 paint = 0.45 + 0.45 * cos(6.283 * (pick * 3.0 + vec3(0.0, 0.33, 0.67)));
            room = mix(room * 0.55, mix(paint, tone, 0.6) * (0.45 + 0.6 * hash(vec2(item + 3.0, shelf))), goods * step(p.y, 2.8));
            room *= 0.6 + 0.4 * smoothstep(0.0, 0.08, fract(p.y / 0.7));
        }
        // A counter part way in, with someone behind it.
        float to_counter = 1.8 / ray.z;
        vec3 s = at + ray * to_counter;
        float middle = 1.8 + 3.6 * hash(vec2(n, 77.0));
        if (to_counter < hit) {
            float keeper = max(smoothstep(0.19, 0.16, length(s.xy - vec2(middle, 1.52))), box(abs(s.x - middle), -0.1, 0.27, 0.02) * step(s.y, 1.36));
            room = mix(room, vec3(0.05, 0.04, 0.09), keeper);
            room = mix(room, mix(tone * 0.35, tone * 1.1, step(0.86, s.y)), box(s.x, middle - 1.3, middle + 1.3, 0.02) * step(s.y, 0.95));
        }
        vec3 flat_room = tone * 0.55;
        room = mix(flat_room, room * mix(vec3(1.0), tone, 0.35) * 0.95, near);
        room *= 1.0 - 0.85 * box(fract(x / 2.4) * 2.4, 0.0, 0.14, aa.x);
        c = mix(c, room * (0.6 + 0.4 * shade), glass);
        c += vec3(0.10, 0.06, 0.16) * glass * near * smoothstep(0.75, 1.0, sin((x + y) * 1.3));
        // The sign over the window: made-up letters on a lit board.
        float board = box(x, 1.4, 7.6, aa.x) * box(y, 4.9, 5.9, aa.y) * step(0.25, hash(vec2(n, 23.0)));
        vec2 l = vec2((x - 1.9) / 0.62, (y - 5.08) / 0.64);
        float id = floor(l.x), r = hash(vec2(id, n * 3.0 + 9.0));
        vec2 w = vec2(fract(l.x) / 0.78, l.y);
        float stroke = max(max(step(w.x, 0.26) * step(0.15, r), step(0.74, w.x) * step(w.x, 1.0) * step(0.35, fract(r * 7.0))), max(max(step(0.78, w.y) * step(0.3, fract(r * 13.0)), step(w.y, 0.2) * step(0.4, fract(r * 19.0))), step(abs(w.y - 0.5), 0.11) * step(0.4, fract(r * 29.0))));
        stroke *= step(w.x, 1.0) * step(0.0, l.y) * step(l.y, 1.0) * step(0.0, id) * step(id, 4.0 + 4.0 * hash(vec2(n, 41.0))) * step(0.12, r);
        c += mix(tone * 1.35, mix(tone * 0.28, vec3(1.25) * mix(vec3(1.0), tone, 0.35), stroke), near) * board;
        c += vec3(0.25, 0.4, 1.0) * box(y, 6.9, 7.15, aa.y) * 1.2;
        // Rooms upstairs, some with blinds or a plant on the sill.
        vec2 cell = vec2(floor(UV.x / 3.0), floor((y - 7.8) / 3.0)), f = vec2(fract(UV.x / 3.0) * 3.0, fract((y - 7.8) / 3.0) * 3.0);
        float who = hash(cell + vec2(3.0, 60.0)), lit = step(0.35, hash(vec2(cell.x, cell.y + 40.0)));
        float window = box(f.x, 0.4, 2.6, aa.x) * box(f.y, 0.7, 2.4, aa.y) * step(7.8, y);
        vec3 upstairs = vec3(1.0, 0.70, 0.42) * (0.55 + 0.6 * smoothstep(0.7, 2.4, f.y));
        upstairs *= 1.0 - 0.5 * step(0.55, who) * step(0.45, fract(f.y * 6.0)) - 0.6 * step(who, 0.3) * smoothstep(0.42, 0.36, length(f - vec2(1.0 + who * 2.0, 0.95)));
        upstairs *= 1.0 - 0.7 * box(f.x, 1.46, 1.54, aa.x);
        c = mix(c, mix(vec3(0.03, 0.025, 0.06), mix(vec3(1.0, 0.70, 0.42), upstairs, near) * 0.34, lit), window);
        c += vec3(0.05, 0.045, 0.08) * near * step(7.8, y) * box(f.x, 0.25, 2.75, aa.x) * box(f.y, 0.52, 0.66, aa.y);
    }";
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
uniform float detail = 1.0;
varying float kind;
varying vec3 world;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}
float box(float v, float a, float b, float soft) { return smoothstep(a - soft, a + soft, v) * (1.0 - smoothstep(b - soft, b + soft, v)); }
vec3 palette(float h) {
    if (h < 0.22) return vec3(1.0, 0.16, 0.50);
    if (h < 0.45) return vec3(0.18, 0.65, 1.0);
    if (h < 0.65) return vec3(0.52, 0.24, 1.0);
    if (h < 0.85) return vec3(1.0, 0.78, 0.55);
    return vec3(0.75, 0.88, 1.0);
}
void vertex() { kind = COLOR.r; world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    vec2 aa = clamp(fwidth(UV) * 0.7, vec2(0.01), vec2(3.0));
    float near = (1.0 - smoothstep(0.10, 0.55, max(aa.x, aa.y))) * detail;
    vec3 c = vec3(0.0);
" + body + @"
    ALBEDO = c;
}" } };
        }

        /// <summary>Big screens: five made-up moving pictures. A copy's colour is its main tone; its number picks the picture.</summary>
        private static ShaderMaterial ScreenMaterial()
        {
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
uniform float detail = 1.0;
varying flat vec4 own;
varying flat float ratio;
float hash(float v) { return fract(sin(v * 91.7) * 4371.3); }
void vertex() {
    own = vec4(pow(INSTANCE_CUSTOM.rgb, vec3(2.2)), INSTANCE_CUSTOM.a);
    ratio = length(MODEL_MATRIX[0].xyz) / length(MODEL_MATRIX[1].xyz);
}
void fragment() {
    vec2 p = vec2((UV.x - 0.5) * ratio, UV.y - 0.5);
    float t = TIME + own.a * 7.0, kind = floor(own.a);
    vec3 other = own.r > own.b ? vec3(0.10, 0.32, 1.0) : vec3(1.0, 0.07, 0.35), c = own.rgb * 0.10;
    float aa = clamp(fwidth(p.y) * 1.5, 0.003, 0.3);
    if (kind < 1.0) {
        // A sun setting into waves.
        float sun = smoothstep(0.30 + aa, 0.30, length(p - vec2(0.0, -0.06)));
        sun *= step(0.35, fract(p.y * 13.0 + 0.2)) + step(p.y, -0.05);
        c = mix(c, mix(own.rgb, other, UV.y) * 1.3, clamp(sun, 0.0, 1.0));
        float wave = smoothstep(aa, 0.0, abs(p.y - 0.28 - 0.04 * sin(p.x * 9.0 + t * 1.3))) + smoothstep(aa, 0.0, abs(p.y - 0.36 - 0.04 * sin(p.x * 7.0 - t)));
        c += other * wave * 1.4;
    } else if (kind < 2.0) {
        // Bars of sound.
        float n = floor(UV.x * 14.0), tall = 0.15 + 0.70 * abs(sin(t * (1.0 + hash(n)) + hash(n + 5.0) * 6.0)) * (0.5 + 0.5 * hash(n + 2.0));
        float bar = step(1.0 - tall, UV.y) * step(0.18, fract(UV.x * 14.0)) * step(0.25, fract(UV.y * 22.0));
        c += mix(own.rgb, other, 1.0 - UV.y) * bar * 1.3;
    } else if (kind < 3.0) {
        // Rings opening out from a cup-shaped mark.
        float r = length(p);
        c += own.rgb * smoothstep(0.5, 1.0, sin(r * 34.0 - t * 3.0)) * smoothstep(0.75, 0.15, r);
        float cup = step(abs(p.x), 0.17 - 0.10 * max(p.y, 0.0)) * step(-0.10, p.y) * step(p.y, 0.20) + smoothstep(0.03, 0.02, abs(length(p - vec2(0.20, 0.03)) - 0.07));
        c = mix(c, vec3(1.25, 1.2, 1.3), clamp(cup, 0.0, 1.0));
    } else if (kind < 4.0) {
        // Stripes racing sideways, with an arrowhead.
        float k = fract(p.x * 1.6 + abs(p.y) * 1.2 - t * 0.55);
        c += mix(own.rgb, other, UV.x) * smoothstep(0.55, 0.58, k) * smoothstep(0.98, 0.95, k) * 1.2;
    } else {
        // A fish swimming past.
        vec2 q = p - vec2(mod(t * 0.22, ratio + 1.0) - (ratio + 1.0) * 0.5, 0.05 * sin(t * 1.4));
        float body = smoothstep(0.02, 0.0, length(q * vec2(0.55, 1.25)) - 0.15), tail = step(abs(q.y), (-q.x - 0.22) * 0.9) * step(-0.42, q.x) * step(q.x, -0.2);
        c += own.rgb * 0.5 * smoothstep(0.75, 1.0, sin(p.y * 40.0 + sin(p.x * 6.0 + t) * 2.0));
        c = mix(c, other * 1.5 + 0.2, clamp(body + tail, 0.0, 1.0));
        c *= 1.0 - smoothstep(0.025, 0.02, length(q - vec2(0.15, -0.02)));
    }
    // Rows of lamps, and a sweep of brightness.
    float grid = 0.72 + 0.28 * step(0.25, fract(UV.y * 70.0));
    c *= mix(grid, 0.93, clamp(fwidth(UV.y) * 90.0, 0.0, 1.0)) * (0.92 + 0.08 * sin(t * 2.0 + UV.y * 5.0));
    vec2 e = min(UV, 1.0 - UV) * vec2(ratio, 1.0);
    c += own.rgb * 0.9 * smoothstep(0.022, 0.012, min(e.x, e.y));
    ALBEDO = c;
}" } };
        }

        /// <summary>
        /// Traffic. Each copy stands at the start of its lane, facing along it;
        /// its data is (place in the queue, speed, tint, lane length), and the
        /// shader drives it, so a thousand cars cost no more than still ones.
        /// </summary>
        private static ShaderMaterial TrafficMaterial()
        {
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
uniform float detail = 1.0;
varying flat vec4 paint;
" + Daylight + NightSky + @"
void vertex() {
    float lane = INSTANCE_CUSTOM.a, hue = INSTANCE_CUSTOM.b;
    float at = fract(INSTANCE_CUSTOM.r + TIME * INSTANCE_CUSTOM.g * 40.0 / lane);
    // Shrinks to nothing at both ends of the lane, so nothing pops in.
    float grown = smoothstep(0.0, 24.0, at * lane) * smoothstep(0.0, 24.0, (1.0 - at) * lane);
    VERTEX *= grown * 1.7;
    VERTEX.y += sin(TIME * 1.1 + hue * 40.0) * 0.25;
    VERTEX.z += at * lane;
    float kind = COLOR.a;
    vec3 own = max(0.45 + 0.40 * cos(6.283 * (hue + vec3(0.0, 0.33, 0.62))), vec3(0.03));
    paint = vec4(pow(COLOR.rgb * (kind > 0.65 && kind < 0.75 ? own : vec3(1.0)), vec3(2.2)), kind);
}
void fragment() {
    if (paint.a < 0.3) {
        ALBEDO = paint.rgb * 1.7;
    } else {
        vec3 way = normalize((INV_VIEW_MATRIX * vec4(reflect(-VIEW, NORMAL), 0.0)).xyz);
        ALBEDO = paint.rgb * vec3(0.24, 0.20, 0.36) + night_in(way) * 0.45 + by_day(paint.rgb * 0.8, normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz));
    }
}" } };
        }

        /// <summary>Slow searchlights. A copy's colour is the light's; its number shifts its swing.</summary>
        private static ShaderMaterial BeamMaterial()
        {
            return new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, blend_add, depth_draw_never, fog_disabled;
uniform float detail = 1.0;
varying flat vec3 own;
void vertex() {
    own = pow(INSTANCE_CUSTOM.rgb, vec3(2.2));
    float a = sin(TIME * 0.17 + INSTANCE_CUSTOM.a) * 0.55, b = cos(TIME * 0.13 + INSTANCE_CUSTOM.a * 2.0) * 0.45;
    VERTEX.x += VERTEX.y * a;
    VERTEX.z += VERTEX.y * b;
}
void fragment() {
    float across = 1.0 - abs(UV.x - 0.5) * 2.0;
    ALBEDO = own * across * across * (1.0 - UV.y) * 0.30 * smoothstep(0.2, 0.8, detail);
}" } };
        }
    }
}
