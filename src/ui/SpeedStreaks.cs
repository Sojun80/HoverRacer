using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Faint streaks that rush outward at the edges of the screen while a boost has the camera pushed back.
    /// The middle, where the road is, stays clear, and the gauges are drawn over them. How strong is
    /// boost_streaks in craft.cfg.
    /// </summary>
    public partial class SpeedStreaks : ColorRect
    {
        public HoverCraft Craft { get; set; }

        private readonly ShaderMaterial _look = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type canvas_item;
uniform float strength = 0.0;
uniform float run = 0.0;
uniform float wide = 1.78;
float pick(float n) { return fract(sin(n * 127.1) * 43758.5453); }
void fragment() {
    vec2 p = (UV - vec2(0.5, 0.46)) * vec2(wide, 1.0) * 2.0;
    float out_far = length(p / vec2(wide, 1.0));
    float turn = atan(p.y, p.x) / TAU + 0.5;
    float lane = turn * 150.0;
    float n = floor(lane);
    float across = 1.0 - abs(fract(lane) - 0.5) * 2.0;
    float at = fract(run * (0.8 + 0.7 * pick(n)) + pick(n + 7.0) - log(max(length(p), 0.05)) * 0.55);
    float streak = smoothstep(0.55, 0.95, at) * (1.0 - smoothstep(0.95, 1.0, at)) * step(0.62, pick(n + 31.0));
    float edge = smoothstep(0.72, 1.25, out_far);
    COLOR = vec4(0.86, 0.94, 1.0, streak * smoothstep(0.0, 0.7, across) * edge * strength * 0.55);
}" } };
        private float _run;

        public override void _Ready()
        {
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            MouseFilter = MouseFilterEnum.Ignore;
            Material = _look;
            Visible = false;
        }

        public override void _Process(double delta)
        {
            float on = Craft != null && GetViewport().GetCamera3D() is ChaseCamera camera ? camera.BoostView * Craft.Tuning.CameraBoostStreaks : 0.0f;
            Visible = on > 0.01f;
            if (!Visible) return;
            _run = (_run + 2.2f * (float)delta) % 1000.0f;
            _look.SetShaderParameter("strength", on);
            _look.SetShaderParameter("run", _run);
            _look.SetShaderParameter("wide", Size.X / Mathf.Max(Size.Y, 1.0f));
        }
    }
}
