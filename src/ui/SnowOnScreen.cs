using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Snow thrown over the screen when you run into a snowman. It sticks, slides down and melts within about three
    /// seconds. Most of it lands round the edges: the middle, where the road is, only gets a few thin flecks, and the
    /// gauges are drawn over it.
    /// </summary>
    public partial class SnowOnScreen : ColorRect
    {
        private const float Stick = 0.45f, Melt = 2.4f; // seconds it stays, and takes to go

        private readonly ShaderMaterial _look = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type canvas_item;
uniform float left = 0.0;
uniform float slid = 0.0;
uniform float seed = 0.0;
uniform float wide = 1.78;
float pick(vec2 p) { return fract(sin(dot(p + seed, vec2(127.1, 311.7))) * 43758.5453); }
float wave(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(pick(i), pick(i + vec2(1.0, 0.0)), f.x), mix(pick(i + vec2(0.0, 1.0)), pick(i + vec2(1.0, 1.0)), f.x), f.y);
}
// How thick the lumps of one size lie here. Each slides down at its own speed and shrinks as it melts.
float lumps(vec2 p, float size, float many, float keep, float inner) {
    float thick = 0.0;
    vec2 cell = floor(p / size);
    for (int y = -3; y <= 1; y++) for (int x = -1; x <= 1; x++) {
        vec2 c = cell + vec2(float(x), float(y));
        vec2 at = (c + 0.1 + 0.8 * vec2(pick(c + 3.1), pick(c + 7.7))) * size;
        vec2 from_middle = (at - vec2(wide * 0.5, 0.56)) / vec2(wide * 0.5, 0.5);
        float edge = smoothstep(inner, inner + 0.55, length(from_middle)); // 0 in the middle, where the road is
        if (pick(c + size * 57.0) > many * edge) continue;
        at.y += slid * (0.2 + 0.8 * pick(c + 13.0)) * size;
        vec2 to = p - at;
        to.y *= to.y < 0.0 ? 0.62 : 1.0; // a trail above it, where it slid
        float r = size * (0.34 + 0.40 * pick(c + 19.0)) * keep * mix(0.45, 1.0, edge);
        float ragged = 0.62 + 0.42 * wave(to / size * 3.2 + c * 3.0) + 0.24 * wave(to / size * 8.0 + c * 5.0);
        thick = max(thick, 1.0 - length(to) / max(r * ragged, 0.0001));
    }
    return thick;
}
void fragment() {
    vec2 p = vec2(UV.x * wide, UV.y);
    float keep = mix(0.35, 1.0, left);
    float t = max(lumps(p, 0.36, 1.0, keep, 0.62), max(lumps(p, 0.15, 0.75, keep, 0.42), lumps(p, 0.045, 0.34, keep, 0.10)));
    float body = smoothstep(0.0, 0.22, t);
    float shade = 0.80 + 0.20 * smoothstep(0.02, 0.5, t) + 0.05 * (wave(p * 60.0) - 0.5);
    vec2 m = (UV - vec2(0.5, 0.52)) * 2.0;
    float rim = smoothstep(0.75, 1.35, length(m)) * 0.55; // a frost round the very edge
    float a = max(body * 0.94, rim * wave(p * 9.0)) * smoothstep(0.0, 0.35, left);
    COLOR = vec4(vec3(0.93, 0.965, 1.0) * shade, a);
}" } };
        private float _age = 99.0f;

        public override void _Ready()
        {
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            MouseFilter = MouseFilterEnum.Ignore;
            Material = _look;
            Visible = false;
        }

        /// <summary>Another load of snow.</summary>
        public void Splash()
        {
            _age = 0.0f;
            _look.SetShaderParameter("seed", (float)GD.RandRange(0.0, 50.0));
        }

        /// <summary>Wipe it off, for a restart.</summary>
        public void Clear() { _age = 99.0f; }

        public override void _Process(double delta)
        {
            _age += (float)delta;
            float left = 1.0f - Mathf.Clamp((_age - Stick) / Melt, 0.0f, 1.0f);
            Visible = left > 0.0f;
            if (!Visible) return;
            float slid = Mathf.Max(_age - Stick * 0.5f, 0.0f);
            _look.SetShaderParameter("left", left);
            _look.SetShaderParameter("slid", slid * slid * 0.35f);
            _look.SetShaderParameter("wide", Size.X / Mathf.Max(Size.Y, 1.0f));
        }
    }
}
