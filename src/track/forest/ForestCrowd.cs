using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace HoverRacer
{
    /// <summary>
    /// Thousands of trees and ferns as a few MultiMeshes, split into squares of ground. A tree
    /// has a full version for close by, a simple one for further off, and the simple one always
    /// casts the shadow. How far the full ones reach follows the DETAIL level; at PLAIN there are
    /// only simple ones.
    /// </summary>
    public partial class ForestCrowd : Node3D
    {
        private const float Overlap = 5.0f;

        /// <summary>Metres along the side of a square of ground. Wider ones suit trees that stand further apart.</summary>
        public float Square = 80.0f;

        private class Kind
        {
            public string Name;
            public (Mesh mesh, Material material)[] Near;
            public Mesh Far;
            public Material FarMaterial;
            public float From, Until, Range; // for kinds with no simple version: the levels they show at and how far off
            public bool Thin, Tree;
            public readonly Dictionary<(int, int), List<(Transform3D at, Color color, int by)>> Squares = new Dictionary<(int, int), List<(Transform3D, Color, int)>>();
        }

        private readonly Dictionary<string, Kind> _kinds = new Dictionary<string, Kind>();
        private readonly List<(Kind kind, MultiMeshInstance3D node, int part)> _nodes = new List<(Kind, MultiMeshInstance3D, int)>(); // part 0 near, 1 far, 2 shadow

        /// <summary>A kind of tree: its full version in one or more parts, and its simple one, drawn out to `range` metres at the top level (0: always).</summary>
        public void Tree(string name, (Mesh, Material)[] near, Mesh far, Material farMaterial, float range = 0.0f)
        {
            _kinds[name] = new Kind { Name = name, Near = near, Far = far, FarMaterial = farMaterial, Range = range, Tree = true };
        }

        /// <summary>A small thing drawn from one DETAIL level up to another, out to `range` metres at the top level.</summary>
        public void Small(string name, Mesh mesh, Material material, float from, float until, float range, bool thin)
        {
            _kinds[name] = new Kind { Name = name, Near = new[] { (mesh, material) }, From = from, Until = until, Range = range, Thin = thin };
        }

        public void Add(string name, Transform3D at, Color color, [CallerMemberName] string by = "", [CallerFilePath] string file = "")
        {
            Kind kind = _kinds[name];
            var key = (Mathf.FloorToInt(at.Origin.X / Square), Mathf.FloorToInt(at.Origin.Z / Square));
            if (!kind.Squares.TryGetValue(key, out var list)) kind.Squares[key] = list = new List<(Transform3D, Color, int)>();
            list.Add((at, color, SceneryNotes.Number(file, by)));
        }

        public void Commit()
        {
            foreach (Kind kind in _kinds.Values)
            {
                foreach (var list in kind.Squares.Values)
                {
                    foreach (var (mesh, material) in kind.Near) Put(kind, mesh, material, list, 0, !kind.Tree && mesh == kind.Near[0].mesh);
                    if (!kind.Tree) continue;
                    Put(kind, kind.Far, kind.FarMaterial, list, 1, true);
                    Put(kind, kind.Far, kind.FarMaterial, list, 2, false);
                }

                // The nodes have them now. Holding on to them here would keep them past the end of the game.
                kind.Near = null;
                kind.Far = null;
                kind.FarMaterial = null;
                kind.Squares.Clear();
            }

            _kinds.Clear();
        }

        private void Put(Kind kind, Mesh mesh, Material material, List<(Transform3D at, Color color, int by)> list, int part, bool noted)
        {
            var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = list.Count };
            for (int i = 0; i < list.Count; i++)
            {
                multi.SetInstanceTransform(i, list[i].at);
                multi.SetInstanceColor(i, list[i].color);
            }

            var node = new MultiMeshInstance3D
            {
                Name = kind.Name, Multimesh = multi, MaterialOverride = material,
                CastShadow = part == 2 ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.Off,
            };
            if (!kind.Tree) node.Layers = DetailKit.SmallLayer; // left out of the mirror
            SceneryNotes.Add(node, noted ? kind.Name : null, noted ? list.Select(p => p.at).ToArray() : null, noted ? list.Select(p => p.by).ToArray() : null);
            AddChild(node);
            _nodes.Add((kind, node, part));
        }

        public override void _EnterTree()
        {
            SceneryDetail.Changed += Follow;
            Follow(SceneryDetail.Level);
        }

        public override void _ExitTree() { SceneryDetail.Changed -= Follow; }

        private void Follow(float level)
        {
            float full = level < 0.125f ? 0.0f : Mathf.Lerp(70.0f, 190.0f, level); // how far the full trees reach
            foreach (var (kind, node, part) in _nodes)
            {
                if (!kind.Tree)
                {
                    node.Visible = level >= kind.From && level < kind.Until;
                    node.VisibilityRangeEnd = kind.Range * Mathf.Lerp(0.4f, 1.0f, level) + Square * 0.5f;
                    if (kind.Thin) node.Multimesh.VisibleInstanceCount = Mathf.CeilToInt(node.Multimesh.InstanceCount * Mathf.Lerp(0.3f, 1.0f, level));
                }
                else if (part == 0)
                {
                    node.Visible = full > 0.0f;
                    node.VisibilityRangeEnd = full + Overlap;
                }
                else if (part == 1)
                {
                    node.VisibilityRangeBegin = Mathf.Max(full - Overlap, 0.0f);
                    if (kind.Range > 0.0f) node.VisibilityRangeEnd = kind.Range * Mathf.Lerp(0.5f, 1.0f, level) + Square * 0.7f;
                }
                else
                {
                    node.VisibilityRangeEnd = Mathf.Lerp(GraphicsQuality.BaseShadowDistance, 400.0f, level) + Square;
                }
            }
        }
    }
}
