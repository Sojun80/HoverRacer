using Godot;

namespace HoverRacer
{
    /// <summary>The sky for a chosen time of day: a sun or a moon, a few clouds, stars at night, and the mountains round Snow tracks. It never moves, so it is drawn cheaply.</summary>
    public static class DaySky
    {
        public static Sky Make(Color top, Color low, Color haze, Color sunColor, Color cloud, Vector3 toSun, bool night, bool peaks)
        {
            var material = new ShaderMaterial { Shader = peaks ? _peaks ??= Compile(true) : _open ??= Compile(false) };
            material.SetShaderParameter("top", top);
            material.SetShaderParameter("low", low);
            material.SetShaderParameter("mist", haze);
            material.SetShaderParameter("sun_color", sunColor);
            material.SetShaderParameter("cloud_color", cloud);
            material.SetShaderParameter("to_sun", toSun);
            material.SetShaderParameter("night", night ? 1.0f : 0.0f);
            return new Sky { SkyMaterial = material, RadianceSize = Sky.RadianceSizeEnum.Size32, ProcessMode = Sky.ProcessModeEnum.Quality };
        }

        private static Shader _open, _peaks;

        private static Shader Compile(bool peaks)
        {
            return new Shader { Code = @"
shader_type sky;
uniform vec3 top : source_color;
uniform vec3 low : source_color;
uniform vec3 mist : source_color;
uniform vec3 sun_color : source_color;
uniform vec3 cloud_color : source_color;
uniform vec3 to_sun;
uniform float night;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}
float cloud(vec2 p) { return noise(p) * 0.52 + noise(p * 2.3 + 5.0) * 0.28 + noise(p * 5.1 + 9.0) * 0.14 + noise(p * 11.0) * 0.06; }
// A jagged skyline round the whole horizon, as in the Snow tracks' own sky.
float ridge(vec2 d, float seed, float size) {
    vec2 p = d * size + seed;
    float h = 1.0 - abs(noise(p) * 2.0 - 1.0);
    h += (1.0 - abs(noise(p * 2.7 + 3.0) * 2.0 - 1.0)) * 0.42;
    h += (1.0 - abs(noise(p * 6.9 + 7.0) * 2.0 - 1.0)) * 0.17;
    h += noise(p * 19.0) * 0.06;
    return h / 1.65;
}
vec3 peaks(vec3 base, vec2 d, float y, float seed, float size, float tall, float foot, float far) {
    float h = foot + tall * pow(ridge(d, seed, size), 1.7);
    vec2 side = vec2(-d.y, d.x) * 0.012;
    float slope = ridge(d + side, seed, size) - ridge(d - side, seed, size);
    float light = smoothstep(-0.10, 0.12, slope * sign(dot(vec2(-d.y, d.x), to_sun.xz)) + (noise(d * size * 9.0 + vec2(y * 60.0, seed)) - 0.5) * 0.16);
    vec3 shade = mix(top, mist, 0.35) * mix(0.9, 1.5, night);
    vec3 c = mix(shade, mix(vec3(0.85), sun_color, 0.55) * mix(0.85, 0.055, night), light);
    c = mix(mist, c, (1.0 - far * 0.6) * mix(1.0 - far, 1.0, smoothstep(foot * 0.2, h, y)));
    return mix(base, c, smoothstep(-0.0015, 0.0015, h - y));
}
void sky() {
    float h = max(EYEDIR.y, 0.0);
    vec2 d = normalize(EYEDIR.xz + vec2(1e-5, 0.0));
    float toward = max(dot(EYEDIR, to_sun), 0.0), around = max(dot(d, normalize(to_sun.xz + vec2(1e-5, 0.0))), 0.0);
    // The glow along the horizon is strongest under the sun.
    vec3 edge = mix(low, mix(low, top, 0.35), (1.0 - around) * 0.7);
    vec3 c = mix(mix(mist, edge, 0.75), edge, smoothstep(0.0, 0.06, h));
    c = mix(c, mix(edge, top, 0.6), smoothstep(0.02, 0.34, h));
    c = mix(c, top, smoothstep(0.18, 0.95, h));
    vec2 at = EYEDIR.xz / (h + 0.16) * 1.15 + vec2(3.0, 1.0);
    float thick = cloud(at), lit = cloud(at + to_sun.xz * 0.10);
    float cover = smoothstep(0.53, 0.70, thick) * smoothstep(0.015, 0.10, h) * (1.0 - smoothstep(0.55, 0.9, h));
    if (night > 0.5) {
        // Stars at even sizes over the whole sky, and a moon with a soft ring.
        vec2 grid = EYEDIR.xz / (h + 0.35) * 60.0, cell = floor(grid);
        float star = step(0.975, hash(cell)) * smoothstep(0.30, 0.0, length(fract(grid) - 0.5 - (vec2(hash(cell + 7.0), hash(cell + 13.0)) - 0.5) * 0.4));
        c += vec3(0.75, 0.82, 1.0) * star * smoothstep(0.04, 0.25, h) * (0.25 + 0.75 * hash(cell + 3.0)) * (1.0 - cover);
        c += vec3(0.80, 0.88, 1.0) * (smoothstep(0.99955, 0.99970, toward) * 1.1 + pow(toward, 600.0) * 0.10 + pow(toward, 30.0) * 0.03);
    } else {
        c += sun_color * (pow(toward, 900.0) * 3.0 + pow(toward, 24.0) * 0.20);
    }
    vec3 puff = cloud_color * mix(0.62, 1.0, clamp(0.75 + (thick - lit) * 3.5, 0.0, 1.0));
    c = mix(c, puff, cover * mix(0.85, 0.6, night));
" + (peaks ? @"
    c = peaks(c, d, EYEDIR.y, 11.0, 5.0, 0.20, 0.02, 0.55);
    c = peaks(c, d, EYEDIR.y, 37.0, 7.5, 0.125, 0.005, 0.28);
" : "") + @"
    COLOR = EYEDIR.y < 0.0 ? mist : c;
}" };
        }
    }
}
