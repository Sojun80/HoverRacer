using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Snow blown across the road wherever tarmac turns into ice or back, so that one fades into the other instead of
    /// stopping at a hard line. Only a look: there is nothing to hit or feel.
    /// </summary>
    public static class SnowDrifts
    {
        private const int Reach = 6;        // samples each way
        private const float Lift = 0.085f;  // above the ice and anything painted on the road

        public static void Add(Node3D parent, TrackPath[] roads)
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            bool any = false;
            foreach (TrackPath road in roads)
            {
                foreach (int at in Seams(road)) { Drift(st, road, at); any = true; }
            }

            if (any) parent.AddChild(new MeshInstance3D { Name = "Drifts", Mesh = st.Commit(), MaterialOverride = Look(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }

        private static List<int> Seams(TrackPath road)
        {
            var seams = new List<int>();
            for (int i = 1; i < road.Count; i++) if (road.HasTube(i) != road.HasTube(i - 1)) seams.Add(road.HasTube(i) ? i - 1 : i);
            foreach (RoadPatch p in road.Patches) if (p.Ice && p.Width <= 0.0f) { seams.Add(p.From); seams.Add(p.To); }
            return seams;
        }

        private static void Drift(SurfaceTool st, TrackPath road, int at)
        {
            void Corner(int k, float side)
            {
                int i = road.Wrap(at + k);
                st.SetNormal(road.Ups[i]);
                st.SetUV(new Vector2(k / (float)Reach, side));
                st.AddVertex(road.Points[i] + road.Rights[i] * side * road.HalfWidth(i) + road.Ups[i] * Lift);
            }

            for (int k = -Reach; k < Reach; k++)
            {
                if (!Flat(road, at + k) || !Flat(road, at + k + 1)) continue;
                Corner(k, -1); Corner(k + 1, 1); Corner(k, 1);
                Corner(k, -1); Corner(k + 1, -1); Corner(k + 1, 1);
            }
        }

        /// <summary>Not where the ice has started to curl up: the snow would hang over it.</summary>
        private static bool Flat(TrackPath road, int i)
        {
            i = road.Wrap(i);
            return !road.HasTube(i) || road.Tubes[i].Floor + road.Tubes[i].Round * 0.12f > road.HalfWidth(i);
        }

        private static ShaderMaterial Look()
        {
            return RoadSurface.Make(@"
shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap;
" + RoadSurface.Common + @"
varying vec3 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
    float w = texture(wear, world.xz / vec2(9.0, 13.0)).r * 0.6 + texture(wear, world.zx / 4.1 + 0.3).r * 0.4;
    float thick = 1.12 - abs(UV.x) * 1.05;
    if (w + thick < 0.98) discard;
    ALBEDO = vec3(0.72, 0.77, 0.84) * (0.9 + 0.2 * w);
    ROUGHNESS = 0.92;
    SPECULAR = 0.1;
}");
        }
    }
}
