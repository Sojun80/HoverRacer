using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// One >>> strip lying on the road or up the wall of an ice run. A car that crosses it
    /// gets a push along its nose ([pads] in craft.cfg). Add them to TrackPath.Pads.
    /// </summary>
    public struct BoostPad
    {
        public int From;      // sample where it starts
        public int Length;    // samples (2 m each)
        public float Centre;  // metres right of the centre line, measured along the surface, so up the wall on an ice run
        public float Width;

        public float Metres => Length * TrackPath.Step;
    }

    public partial class TrackPath
    {
        /// <summary>The >>> strips on this road.</summary>
        public readonly List<BoostPad> Pads = new List<BoostPad>();

        /// <summary>A point `up` metres off the road at sample i, s metres across it, whether it is flat or an ice run.</summary>
        public Vector3 SurfacePoint(int i, float s, float up)
        {
            i = Wrap(i);
            return HasTube(i) ? TubePoint(i, s, up) : Points[i] + Rights[i] * s + Ups[i] * up;
        }

        public Vector3 SurfaceUp(int i, float s) => HasTube(i) ? TubeUp(i, s) : Ups[Wrap(i)];
    }

    /// <summary>Draws a track's boost pads and tells cars when they cross one.</summary>
    public static class BoostPads
    {
        public const float ChevronLength = 5.3f; // about how many metres of road each > takes
        private const float Lift = 0.07f;        // above the road and anything painted on it
        private const float Glow = 0.8f;         // metres of soft light round the edge
        private const float Below = 0.6f, Above = 2.4f; // how far off the surface a car's middle still counts
        private const int Strips = 6;

        public static void Build(Node3D root, TrackPath path)
        {
            ShaderMaterial material = null;
            foreach (TrackPath road in path.Branch != null ? new[] { path, path.Branch } : new[] { path })
            {
                foreach (BoostPad pad in road.Pads)
                {
                    material ??= Look();
                    root.AddChild(Picture(road, pad, material));
                    root.AddChild(Trigger(road, pad));
                }
            }
        }

        private static MeshInstance3D Picture(TrackPath road, BoostPad pad, Material material)
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            float half = pad.Width * 0.5f + Glow;
            void Corner(int k, int c)
            {
                float across = Mathf.Lerp(-half, half, c / (float)Strips), s = pad.Centre + across;
                st.SetNormal(road.SurfaceUp(pad.From + k, s));
                st.SetUV(new Vector2(across, k * TrackPath.Step));
                st.SetUV2(new Vector2(pad.Width * 0.5f, pad.Metres));
                st.AddVertex(road.SurfacePoint(pad.From + k, s, Lift));
            }

            for (int k = 0; k < pad.Length; k++)
            {
                for (int c = 0; c < Strips; c++)
                {
                    Corner(k, c); Corner(k, c + 1); Corner(k + 1, c + 1);
                    Corner(k, c); Corner(k + 1, c + 1); Corner(k + 1, c);
                }
            }

            return new MeshInstance3D { Name = "BoostPad", Mesh = st.Commit(), MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        }

        /// <summary>
        /// An area just above the pad. It isn't something the hover rays can stand on, so the
        /// car keeps driving on whatever is under it: ice stays ice.
        /// </summary>
        private static Area3D Trigger(TrackPath road, BoostPad pad)
        {
            var area = new Area3D { Name = "BoostPadArea", CollisionLayer = 0, CollisionMask = TrackBuilder.CarLayer, Monitorable = false };
            const int pieces = 2; // across, so it follows a curved wall
            for (int k = 0; k < pad.Length; k++)
            {
                for (int c = 0; c < pieces; c++)
                {
                    var corners = new List<Vector3>();
                    foreach (int i in new[] { pad.From + k, pad.From + k + 1 })
                    {
                        foreach (int edge in new[] { c, c + 1 })
                        {
                            float s = pad.Centre + pad.Width * (edge / (float)pieces - 0.5f);
                            corners.Add(road.SurfacePoint(i, s, -Below));
                            corners.Add(road.SurfacePoint(i, s, Above));
                        }
                    }

                    area.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = corners.ToArray() } });
                }
            }

            Vector3 along = road.Tangents[road.Wrap(pad.From + pad.Length / 2)];
            area.BodyEntered += body =>
            {
                if (body is HoverCraft craft) craft.CrossPad(area, along);
            };
            return area;
        }

        /// <summary>Whole chevrons on a hot orange strip, with a light that keeps running through them the way they point.</summary>
        private static ShaderMaterial Look()
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled, blend_mix, depth_draw_never, shadows_disabled;
uniform float about; // roughly how much road each > takes
float edge(float d, float w) { return clamp(d / max(w, 1e-4) + 0.5, 0.0, 1.0); }
void fragment() {
    float half_width = UV2.x, len = UV2.y, x = abs(UV.x), y = UV.y;
    float spacing = len / max(round(len / about), 1.0);
    float wx = fwidth(UV.x), wy = fwidth(UV.y);
    float plate = edge(half_width - x, wx) * edge(min(y, len - y), wy);
    // Each > is a bar bent back from its tip in the middle of the strip.
    float slant = spacing * 0.50 / half_width;
    float phase = (y + x * slant) / spacing, f = fract(phase), wf = fwidth(y + x * slant) / spacing;
    float bar = edge(f - 0.54, wf) * edge(0.97 - f, wf) * step(phase, len / spacing);
    bar = mix(bar, 0.45, smoothstep(0.35, 0.9, wf)); // too far off to tell apart
    bar *= edge(half_width - 0.25 - x, wx);
    // The light runs through them the way they point.
    float pulse = pow(fract(y / len - TIME * 1.7), 2.0);
    vec3 base = mix(vec3(0.62, 0.05, 0.02), vec3(1.0, 0.30, 0.0), 0.25 + 0.75 * pulse);
    vec3 c = mix(base, mix(vec3(1.0, 0.80, 0.18), vec3(1.0, 1.0, 0.86), pulse), bar);
    float rim = edge(0.13 - (half_width - x), wx);
    c = mix(c, vec3(1.0, 0.74, 0.20), rim);
    float halo = (1.0 - smoothstep(0.0, 0.8, x - half_width)) * smoothstep(0.0, 1.5, min(y, len - y));
    ALBEDO = mix(vec3(1.0, 0.45, 0.06), c, plate);
    ALPHA = mix(halo * halo * 0.65, mix(0.86, 1.0, max(bar, rim)), plate);
}" } };
            material.SetShaderParameter("about", ChevronLength);
            return material;
        }
    }
}
