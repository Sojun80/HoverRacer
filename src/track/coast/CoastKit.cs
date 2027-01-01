using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace HoverRacer
{
    /// <summary>
    /// Small helpers the coast scenery is built with: coloured quads, and a
    /// collector that turns thousands of repeated props into a few MultiMeshes,
    /// split into 240 m squares so the ones out of view aren't drawn.
    /// </summary>
    public class CoastKit
    {
        public const GeometryInstance3D.ShadowCastingSetting Off = GeometryInstance3D.ShadowCastingSetting.Off;
        private const float Square = 240.0f;

        private class Group
        {
            public string Name;
            public Mesh Mesh;
            public Material Material;
            public bool Shadow;
            public float Range;
            public readonly Dictionary<(int, int), List<(Transform3D at, Color color, int by)>> Squares = new Dictionary<(int, int), List<(Transform3D, Color, int)>>();
        }

        private readonly Dictionary<string, Group> _groups = new Dictionary<string, Group>();

        /// <summary>Declares a kind of prop. Past `range` metres it isn't drawn (0 = always drawn).</summary>
        public void Define(string name, Mesh mesh, Material material, bool shadow, float range = 0.0f)
        {
            _groups[name] = new Group { Name = name, Mesh = mesh, Material = material, Shadow = shadow, Range = range };
        }

        public void Add(string name, Transform3D at, Color color, [CallerMemberName] string by = "", [CallerFilePath] string file = "")
        {
            Group g = _groups[name];
            var key = (Mathf.FloorToInt(at.Origin.X / Square), Mathf.FloorToInt(at.Origin.Z / Square));
            if (!g.Squares.TryGetValue(key, out var list))
            {
                g.Squares[key] = list = new List<(Transform3D, Color, int)>();
            }

            list.Add((at, color, SceneryNotes.Number(file, by)));
        }

        /// <summary>Everything added so far of one kind, for scenery that builds on it.</summary>
        public List<Transform3D> Placed(string name)
        {
            var all = new List<Transform3D>();
            foreach (var square in _groups[name].Squares.Values)
            {
                foreach (var one in square) all.Add(one.at);
            }

            return all;
        }

        public void Commit(Node3D parent, DetailSet detail = null)
        {
            foreach (Group g in _groups.Values)
            {
                foreach (var square in g.Squares)
                {
                    var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = g.Mesh, InstanceCount = square.Value.Count };
                    for (int i = 0; i < square.Value.Count; i++)
                    {
                        multi.SetInstanceTransform(i, square.Value[i].at);
                        multi.SetInstanceColor(i, square.Value[i].color);
                    }

                    var node = new MultiMeshInstance3D
                    {
                        Name = $"{g.Name}_{square.Key.Item1}_{square.Key.Item2}",
                        Multimesh = multi,
                        MaterialOverride = g.Material,
                        CastShadow = g.Shadow ? GeometryInstance3D.ShadowCastingSetting.On : Off,
                    };
                    if (g.Range > 0.0f)
                    {
                        node.VisibilityRangeEnd = g.Range + Square * 0.7f; // measured from the middle of the square
                    }

                    detail?.TrackMesh(multi);
                    parent.AddChild(node);
                    SceneryNotes.Add(node, g.Name, square.Value.Select(p => p.at).ToArray(), square.Value.Select(p => p.by).ToArray());
                }
            }
        }

        // ---- Geometry ----------------------------------------------------

        public static Vector3 Flat(Vector3 v) { return new Vector3(v.X, 0.0f, v.Z).Normalized(); }

        /// <summary>A point beside the road: metres right of its centre line, and metres up from its surface.</summary>
        public static Vector3 Beside(TrackPath path, int i, float right, float up)
        {
            i = path.Wrap(i);
            return path.Points[i] + path.Rights[i] * right + path.Ups[i] * up;
        }

        public static Transform3D Box(Vector3 centre, Vector3 size) { return new Transform3D(Basis.Identity.Scaled(size), centre); }

        /// <summary>A box turned so that its length (z) runs along `along`, standing on `foot`.</summary>
        public static Transform3D Standing(Vector3 foot, Vector3 along, float width, float height, float length)
        {
            Vector3 z = Flat(along), x = Vector3.Up.Cross(z);
            return new Transform3D(new Basis(x * width, Vector3.Up * height, z * length), foot + Vector3.Up * height * 0.5f);
        }

        public static SurfaceTool Begin()
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            return st;
        }

        public static void Triangle(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            Vector3 n = (c - a).Cross(b - a).Normalized();
            st.SetNormal(n); st.SetColor(ca); st.AddVertex(a);
            st.SetNormal(n); st.SetColor(cb); st.AddVertex(b);
            st.SetNormal(n); st.SetColor(cc); st.AddVertex(c);
        }

        public static void Quad(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Triangle(st, a, b, c, color, color, color);
            Triangle(st, a, c, d, color, color, color);
        }

        /// <summary>A quad fading from one colour along a0-a1 to another along b0-b1.</summary>
        public static void Fade(SurfaceTool st, Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1, Color from, Color to)
        {
            Triangle(st, a0, b0, b1, from, to, to);
            Triangle(st, a0, b1, a1, from, to, from);
        }

        public static void Show(Node3D parent, string name, SurfaceTool st, Material material, bool shadow = false, [CallerMemberName] string by = "", [CallerFilePath] string file = "")
        {
            ArrayMesh mesh = st.Commit();
            if (mesh.GetSurfaceCount() > 0)
            {
                var node = new MeshInstance3D { Name = name, Mesh = mesh, MaterialOverride = material, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : Off };
                parent.AddChild(node);
                SceneryNotes.Add(node, name, null, new[] { SceneryNotes.Number(file, by) });
            }
        }

        // ---- Materials ---------------------------------------------------

        /// <summary>Sunlit paint, coloured per vertex or per instance.</summary>
        public static StandardMaterial3D Paint(float roughness = 0.85f, bool twoSided = true)
        {
            return new StandardMaterial3D
            {
                VertexColorUseAsAlbedo = true,
                VertexColorIsSrgb = true,
                AlbedoColor = new Color(0.94f, 0.94f, 0.94f), // keeps white paint from burning out in the sun
                Roughness = roughness,
                CullMode = twoSided ? BaseMaterial3D.CullModeEnum.Disabled : BaseMaterial3D.CullModeEnum.Back,
            };
        }

        /// <summary>Flat colour like Glow, but as bright as the time of day: for glass, icicles and far-off land, which have no light of their own.</summary>
        public static ShaderMaterial Outdoors(float energy = 1.0f, bool seeThrough = false, bool distant = false)
        {
            var material = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, cull_disabled" + (distant ? ", fog_disabled" : "") + @";
global uniform vec3 unlit;
global uniform vec3 haze;
global uniform float veil;
uniform float energy = 1.0;
void fragment() {
    vec3 c = mix(pow((COLOR.rgb + vec3(0.055)) / 1.055, vec3(2.4)), COLOR.rgb / 12.92, lessThan(COLOR.rgb, vec3(0.04045)));
    ALBEDO = c * energy * unlit;" + (distant ? "\n    ALBEDO = mix(ALBEDO, haze, veil); // land on the horizon, in place of fog" : "") + (seeThrough ? "\n    ALPHA = COLOR.a;" : "") + @"
}" } };
            material.SetShaderParameter("energy", energy <= 0.04045f ? energy / 12.92f : Mathf.Pow((energy + 0.055f) / 1.055f, 2.4f));
            return material;
        }

        /// <summary>Flat colour that ignores the light, for signs, lamps and see-through glass.</summary>
        public static StandardMaterial3D Glow(float energy = 1.0f, bool seeThrough = false)
        {
            return new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo = true,
                VertexColorIsSrgb = true,
                AlbedoColor = new Color(energy, energy, energy),
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                Transparency = seeThrough ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
            };
        }
    }
}
