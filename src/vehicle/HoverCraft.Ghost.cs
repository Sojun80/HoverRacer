using Godot;

namespace HoverRacer
{
    /// <summary>
    /// How a car looks while it is a ghost, just after being put back on the road in a race:
    /// see-through, pale and blinking, with bands of light running back along it. The gold car
    /// in time trial, your best lap, is something else (GhostCar).
    /// </summary>
    public partial class HoverCraft
    {
        private const string GhostLook = @"
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_always, cull_back, shadows_disabled;

uniform vec3 tint : source_color;
varying float along;

void vertex() {
	along = VERTEX.z;
}

void fragment() {
	float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 1.6);
	float band = smoothstep(0.6, 1.0, fract(TIME * 1.6 - along * 0.55));
	float blink = 0.75 + 0.25 * sin(TIME * 12.0);
	ALBEDO = mix(tint, vec3(0.88, 0.97, 1.0), clamp(rim * 0.45 + band * 0.6, 0.0, 1.0));
	ALPHA = clamp(0.14 + rim * 0.3 + band * 0.3, 0.0, 0.7) * blink;
}
";
        private static Shader _ghostShader;
        private bool _seeThrough;
        public bool IsSeeThrough => _seeThrough;

        /// <summary>Show the car as a ghost, tinted with its own colour, or solid again.</summary>
        public void SeeThrough(bool on, Color color)
        {
            if (on == _seeThrough)
            {
                return;
            }

            _seeThrough = on;
            if (_model.FindChild("Hull", true, false) is not MeshInstance3D hull)
            {
                return;
            }

            ShaderMaterial look = null;
            if (on)
            {
                look = new ShaderMaterial { Shader = _ghostShader ??= new Shader { Code = GhostLook } };
                look.SetShaderParameter("tint", color.Lerp(new Color(0.55f, 0.8f, 1.0f), 0.45f));
            }

            hull.MaterialOverride = look;
            hull.CastShadow = on ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On;
        }
    }
}
