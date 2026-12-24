using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The night city's road and kerbs above PLAIN: dark deck plates that catch
    /// the light of the road's edges and mirror it, and panelled kerbs.
    /// </summary>
    public static partial class CityScenery
    {
        /// <summary>The colour an edge glows in at sample i. Alpha: 1 beside a barrier, 0.5 at an open edge, 0 where the other route joins.</summary>
        public static Color EdgeLight(TrackPath main, TrackPath path, int i, int side)
        {
            int j = path.Wrap(i + 1);
            float hi = side < 0 ? path.LeftWalls[i] : path.RightWalls[i], hj = side < 0 ? path.LeftWalls[j] : path.RightWalls[j];
            if (Mathf.Min(hi, hj) < 0.0f || Trimmed(path, i))
            {
                return new Color(0, 0, 0, 0);
            }

            if (hi + hj <= 0.0f)
            {
                return new Color(BrakeColor, 0.5f);
            }

            Color line = path == main ? EdgeColor : AlternateColor;
            foreach (TrackCorner c in path.Corners)
            {
                // The outside edge changes colour through each corner.
                if (i >= c.From - 15 && i <= c.To && side == -c.Direction)
                {
                    line = c.Braking ? BrakeColor : CornerColor;
                }
            }

            return line;
        }

        /// <summary>
        /// The light an edge throws on the piece of road from sample i, at its near (0)
        /// or far (1) end. Where the edge changes colour the light changes over 12 m.
        /// </summary>
        public static Color EdgeLightNear(TrackPath main, TrackPath path, int i, int end, int side)
        {
            Color own = EdgeLight(main, path, i, side), sum = new Color(0, 0, 0, 0);
            if (own.A == 0.0f) return own;
            int count = 0;
            for (int k = i + end - 3; k < i + end + 3; k++)
            {
                if (path.Open && (k < 0 || k >= path.Segments)) continue;
                Color c = EdgeLight(main, path, path.Wrap(k), side);
                if (c.A == 0.0f) continue;
                sum += c;
                count++;
            }

            return new Color(sum.R / count, sum.G / count, sum.B / count, own.A);
        }

        /// <summary>What the road is laid with at sample i.</summary>
        public static int LaidWith(TrackPath path, int i)
        {
            foreach (CityFeature f in path.Features)
            {
                if (f.Kind == CityFeatureKind.Passage && i >= f.From && i < f.To)
                {
                    return f.Style == 1 ? RoadSurface.Garage : RoadSurface.Arcade;
                }
            }

            return RoadSurface.Deck;
        }

        public static ShaderMaterial FineRoadMaterial()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_schlick_ggx;
global uniform vec3 city_air;
" + RoadSurface.Common + @"
varying vec4 at;
varying vec4 left_light;
varying vec4 right_light;
varying flat float laid;
varying vec3 up_view;
varying vec3 right_view;
void vertex() {
    at = CUSTOM0;
    left_light = vec4(linear(CUSTOM1.rgb), CUSTOM1.a);
    right_light = vec4(linear(CUSTOM2.rgb), CUSTOM2.a);
    laid = floor(CUSTOM3.r * 255.0 + 0.5);
    up_view = (MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
    right_view = (MODELVIEW_MATRIX * vec4(TANGENT, 0.0)).xyz;
}
// Light an edge throws on the road, d metres in from it.
float spill(float d, float open, float reach) {
    float e = max(d - mix(0.5, 1.3, open), 0.0);
    return 0.66 * exp(-e * 0.42) * (1.0 - smoothstep(0.0, reach, e));
}
// The bright cap of a barrier, mirrored in the road: where the mirrored line of sight meets the
// barrier. The road's grain is part of `rough`, which widens the streak. It must not bend the
// line of sight: pixel by pixel that breaks the streak into hard specks that sparkle in motion.
float mirrored(float d, float toward, float rise, float rough) {
    float t = d / max(toward, 0.02);
    float soft = sqrt(0.045 + t * t * rough * rough), off = (rise * t - 1.06) / soft;
    return 0.21 / soft * exp(-off * off) * exp(-t * 0.012) * smoothstep(0.0, 0.06, toward);
}
void fragment() {
    float side = at.x, along = at.y, wx = fwidth(at.x), wy = fwidth(at.y), away = length(VERTEX);
    vec4 g = texture(grain, at.xy / 3.0);
    vec4 w = texture(wear, at.xy / vec2(29.0, 43.0));
    vec4 w2 = texture(wear, at.xy / 9.7 + 0.37);
    float close = 1.0 - smoothstep(30.0, 140.0, away);
    vec3 base;
    float joint, lip = 0.0, gloss, grit;
    if (laid > 1.5) {
        // Parking garage: old poured concrete with stains and wide joints.
        base = vec3(0.034, 0.036, 0.044) * mix(0.90, 1.10, bars(along, wy, 8.0, 4.0)) * mix(0.62, 1.30, w.r) * mix(0.8, 1.15, w2.r);
        joint = max(lines(along, wy, 12.0, 0.10), lines(side, wx, 5.0, 0.06)) * 0.8 + w2.g * 0.7;
        gloss = 0.45 - 0.25 * w.r;
        grit = 0.5;
    } else {
        // Deck plates in two tones, laid like a chequerboard, or polished slabs in the arcade.
        bool hall = laid > 0.5;
        float size = hall ? 3.0 : 4.0;
        float across = side + size * 0.5, lane = floor(across / size); // no joint down the middle, where the lane marks are
        float shift = along + mod(lane, 2.0) * 4.0;
        float tone = mix(bars(shift, wy, 8.0, 4.0), 0.5, smoothstep(size * 0.10, size * 0.5, wx));
        float own = mix(0.5, hash(vec2(lane + 40.0, floor(shift / 4.0))), close);
        base = hall ? mix(vec3(0.020, 0.017, 0.040), vec3(0.036, 0.030, 0.060), tone) : mix(vec3(0.0125, 0.0140, 0.0265), vec3(0.0215, 0.0235, 0.0395), tone);
        base *= mix(0.86, 1.14, own) * mix(0.78, 1.16, w.r);
        joint = max(lines(across, wx, size, 0.07), lines(shift, wy, 4.0, 0.07));
        lip = max(band(abs(fract(across / size + 0.5) - 0.5) * size, wx, 0.035, 0.085), band(abs(fract(shift / 4.0 + 0.5) - 0.5) * 4.0, wy, 0.035, 0.085));
        gloss = hall ? 0.85 : 0.66 - 0.30 * w2.r;
        grit = hall ? 0.12 : 0.30;
    }
    joint = min(joint, 1.0);
    base *= mix(1.0, 0.55 + 0.9 * g.b, 0.5 + 0.5 * grit) * (0.86 + 0.28 * w.a);
    base = mix(base, base * 0.28, joint);
    base += base * lip * 0.9 * close;

    // Where the other route was cut off against this one: one dark seam.
    float cut = at.w < at.z - 0.02 ? band(side + at.w, wx, 0.0, 0.16) : 0.0;
    base = mix(base, vec3(0.004), cut);

    // Lane marks, let into the deck in a dark frame.
    float mark = band(abs(side), wx, 0.0, 0.26), on = bars(along, wy, 8.0, 4.0);
    float frame = band(abs(side), wx, 0.0, 0.36) * bars(along + 0.1, wy, 8.0, 4.2);
    float lit = mark * on;
    base = mix(base, vec3(0.006, 0.006, 0.012), frame * 0.8);
    vec3 glow = vec3(0.36, 0.40, 0.60) * lit * (0.82 + 0.3 * w2.b);

    vec2 slope = (g.rg - 0.5) * grit * 0.9 + (w2.rr - 0.5) * 0.006;
    vec3 up = normalize(up_view), right = normalize(right_view), ahead = normalize(cross(up, right));
    if (dot(up, VIEW) < 0.0) up = -up;
    vec3 n = normalize(up - (right * slope.x + ahead * slope.y) * smoothstep(0.1, 0.5, detail));
    NORMAL = n;

    // The edges' light: spread over the plates, and mirrored where the road is smooth.
    float reach = min(6.0, at.z * 0.62) + 1.5, dl = side + at.z, dr = at.z - side;
    float open_l = step(left_light.a, 0.75), open_r = step(right_light.a, 0.75);
    float catches = mix(1.0, 0.45 + 1.15 * g.b, 0.35 + grit) * (1.0 - 0.55 * joint) * (1.0 + 0.5 * lip * close);
    vec3 thrown = left_light.rgb * step(0.1, left_light.a) * spill(dl, open_l, reach) * (1.0 + slope.x * 1.6)
        + right_light.rgb * step(0.1, right_light.a) * spill(dr, open_r, reach) * (1.0 - slope.x * 1.6);
    glow += thrown * catches * 0.92;

    vec3 back = reflect(-VIEW, up);
    float rise = max(dot(back, up), 0.0), toward = dot(back, right);
    float fresnel = 0.05 + 0.95 * pow(1.0 - clamp(dot(VIEW, up), 0.0, 1.0), 4.0);
    float rough = mix(0.16, 0.05, gloss) + 0.10 * grit;
    vec3 streak = left_light.rgb * step(0.75, left_light.a) * mirrored(dl, -toward, rise, rough)
        + right_light.rgb * step(0.75, right_light.a) * mirrored(dr, toward, rise, rough);
    glow += streak * fresnel * gloss * 2.6 * (0.80 + 0.45 * g.b) * (1.0 - 0.7 * joint) * smoothstep(0.1, 0.5, detail);

    ALBEDO = base * (1.0 - lit) * (1.0 + 4.0 * min(city_air.g, 1.0)); // paler by day
    ROUGHNESS = mix(0.75, 0.30, gloss);
    SPECULAR = 0.5 * (1.0 - joint);
    EMISSION = base * 0.60 + glow;
}");
        }

        private static ShaderMaterial FineKerbMaterial()
        {
            // Pressed panels with a row of vents, lit from the cap above and the strip below.
            return RoadSurface.Make(@"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
" + Daylight + @"
" + RoadSurface.Common + @"
varying vec3 light;
void vertex() { light = linear(CUSTOM0.rgb); }
void fragment() {
    float wx = fwidth(UV.x), wy = fwidth(UV.y), y = UV.y, tall = UV2.x;
    vec4 g = texture(grain, UV / 2.0);
    vec4 w = texture(wear, UV / vec2(17.0, 9.0));
    vec3 c = linear(COLOR.rgb) * (0.72 + 0.5 * g.b) * mix(0.75, 1.2, w.r);
    float seam = lines(UV.x, wx, 4.0, 0.06), edge = band(abs(fract(UV.x / 4.0 + 0.5) - 0.5) * 4.0, wx, 0.03, 0.09);
    float slots = band(y, wy, 0.30, 0.62) * lines(y - 0.34, wy, 0.12, 0.05) * (1.0 - bars(UV.x + 0.5, wx, 4.0, 1.0));
    float fold = band(y, wy, 0.66, 0.70);
    c *= (1.0 - 0.75 * seam) * (1.0 - 0.7 * slots) * (1.0 + 0.8 * edge + 0.7 * fold);
    // Seen edge-on, y can come out far off the panel, and an endless exp() glows as a white ball.
    float on_panel = clamp(y, 0.0, tall), from_cap = exp((on_panel - tall) * 4.5), from_strip = exp(-on_panel * 5.0);
    c += light * (0.34 * from_cap + 0.30 * from_strip) * (0.55 + 0.8 * g.b) * (1.0 - 0.6 * seam) * (1.0 - 0.5 * slots) * (1.0 + 0.5 * fold);
    ALBEDO = c + by_day(vec3(0.16) + c * 2.0, normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz));
}");
        }
    }
}
