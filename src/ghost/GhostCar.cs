using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The see-through car that replays a lap. Only something to look at: it has
    /// no collision and casts no shadow. It fades out when it is on top of your
    /// car or right in front of the camera, so it never hides the road.
    /// </summary>
    public partial class GhostCar : Node3D
    {
        // Distance from your car, in metres, over which it fades in.
        private const float HiddenWithin = 1.5f;
        private const float FullFrom = 5.5f;

        private const string Look = @"
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_always, cull_back, shadows_disabled, fog_disabled;

uniform vec3 body : source_color;
uniform vec3 edge : source_color;
uniform float fade = 1.0;

void fragment() {
	// Measured from whichever camera is drawing, so the mirror gets its own answer.
	float away = length(VERTEX);
	float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 1.5);
	float line = COLOR.a;
	float shade = 0.7 + 0.5 * dot(COLOR.rgb, vec3(0.3, 0.6, 0.1));
	ALBEDO = mix(body * shade, edge, clamp(line + rim * 0.35, 0.0, 1.0));
	// Glassy up close, more solid far off where it is only a few pixels.
	float solid = mix(0.26, 0.8, smoothstep(12.0, 90.0, away));
	ALPHA = clamp(max(solid + rim * 0.15, line * 0.95), 0.0, 1.0) * fade * smoothstep(4.0, 8.5, away);
}
";

        /// <summary>The player's car.</summary>
        public HoverCraft Player { get; set; }
        /// <summary>1 while the lap is running, falling to 0 once the ghost has finished.</summary>
        public float Strength { get; set; } = 1.0f;

        private static readonly StringName FadeName = "fade"; // kept, so no new name is made every frame
        private ShaderMaterial _material;
        private MeshInstance3D _hull;
        private CarShape _shape;

        public override void _EnterTree()
        {
            SceneryDetail.Changed += RefreshHull;
            if (_hull != null) RefreshHull(SceneryDetail.Level);
        }

        public override void _ExitTree()
        {
            SceneryDetail.Changed -= RefreshHull;
        }

        private void RefreshHull(float level)
        {
            if (_shape != null) _hull.Mesh = HullMesh(_shape);
        }

        public override void _Ready()
        {
            _shape = Player.Profile.Shape;
            _material = new ShaderMaterial { Shader = new Shader { Code = Look } };
            _material.SetShaderParameter("body", new Color(1.0f, 0.72f, 0.22f));
            _material.SetShaderParameter("edge", new Color(1.0f, 0.95f, 0.7f));
            AddChild(_hull = new MeshInstance3D
            {
                Name = "GhostHull",
                Mesh = HullMesh(_shape),
                MaterialOverride = _material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
            Visible = false;
        }

        public void SetShape(CarShape shape)
        {
            _shape = shape;
            _hull.Mesh = HullMesh(shape);
        }

        /// <summary>Show the car here. Call every physics tick; the engine smooths it between
        /// ticks exactly as it does the player's car.</summary>
        public void Place(Transform3D at)
        {
            bool jump = !Visible || GlobalPosition.DistanceTo(at.Origin) > GhostLap.JumpDistance;
            GlobalTransform = at;
            Visible = true;
            if (jump)
            {
                ResetPhysicsInterpolation();
            }
        }

        public override void _Process(double delta)
        {
            if (Visible && Player != null)
            {
                float gap = GetGlobalTransformInterpolated().Origin.DistanceTo(Player.GetGlobalTransformInterpolated().Origin);
                _material.SetShaderParameter(FadeName, Mathf.SmoothStep(HiddenWithin, FullFrom, gap) * Strength);
            }
        }

        /// <summary>The player's own hull as one mesh. The glowing lines and panels come first and are marked in the colour's alpha.</summary>
        private static ArrayMesh HullMesh(CarShape shape)
        {
            var model = new CraftModel(shape);
            var hull = (ArrayMesh)model.GetNode<MeshInstance3D>("Hull").Mesh;
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            foreach (bool glowing in new[] { true, false })
            {
                for (int s = 0; s < hull.GetSurfaceCount(); s++)
                {
                    if (hull.SurfaceGetMaterial(s) is StandardMaterial3D m && m.EmissionEnabled == glowing)
                    {
                        using Godot.Collections.Array a = hull.SurfaceGetArrays(s);
                        points.AddRange(a[(int)Mesh.ArrayType.Vertex].AsVector3Array());
                        normals.AddRange(a[(int)Mesh.ArrayType.Normal].AsVector3Array());
                        foreach (Color c in a[(int)Mesh.ArrayType.Color].AsColorArray())
                        {
                            colors.Add(new Color(c.R, c.G, c.B, glowing ? 1.0f : 0.0f));
                        }
                    }
                }
            }

            model.Free();
            using var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }
    }
}
