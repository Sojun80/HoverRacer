using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace HoverRacer
{
    /// <summary>
    /// Buildings, people and street things made with SmoothShape, as MultiMeshes split into squares of ground.
    /// Each kind has a full version for close by and a simple one for further off, which also casts the shadow.
    /// How far the full ones reach follows the DETAIL level, and at PLAIN there are only simple ones. Each copy
    /// has a colour and a random number of its own for CraftedLook.
    /// </summary>
    public partial class CraftedCrowd : Node3D
    {
        private const float ShadowSquare = 120.0f;

        private class Kind
        {
            public string Name;
            public Mesh Near, Far;
            public Material Material;
            public float Full, Range, Square, Grow;
            public bool Shadow;
            public readonly Dictionary<(int, int), List<(Transform3D at, Color custom, int by)>> Squares = new Dictionary<(int, int), List<(Transform3D, Color, int)>>();
        }

        private readonly Dictionary<string, Kind> _kinds = new Dictionary<string, Kind>();
        private readonly List<(GeometryInstance3D node, float full, float range, float reach, int part)> _nodes = new List<(GeometryInstance3D, float, float, float, int)>(); // part 0 near, 1 far, 2 shadow

        /// <summary>
        /// A kind: its full version is drawn out to `full` metres at the top DETAIL level and its simple one out to
        /// `range` (0: always). A null simple one leaves nothing beyond the full one. Grow is room for what its shader moves.
        /// </summary>
        public void Define(string name, Mesh near, Mesh far, Material material, float full, float range, float square, bool shadow = true, float grow = 0.0f)
        {
            _kinds[name] = new Kind { Name = name, Near = near, Far = far, Material = material, Full = full, Range = range, Square = square, Shadow = shadow, Grow = grow };
        }

        public void Add(string name, Transform3D at, Color color, float number = 0.0f, [CallerMemberName] string by = "", [CallerFilePath] string file = "")
        {
            Kind kind = _kinds[name];
            var key = (Mathf.FloorToInt(at.Origin.X / kind.Square), Mathf.FloorToInt(at.Origin.Z / kind.Square));
            if (!kind.Squares.TryGetValue(key, out var list)) kind.Squares[key] = list = new List<(Transform3D, Color, int)>();
            list.Add((at, new Color(color, number), SceneryNotes.Number(file, by)));
        }

        public void Commit()
        {
            foreach (Kind kind in _kinds.Values)
            {
                foreach (var (square, list) in kind.Squares)
                {
                    string where = $"_{square.Item1}_{square.Item2}";
                    Put(kind, where, kind.Near, list, 0);
                    if (kind.Far == null) continue;
                    Put(kind, where, kind.Far, list, 1);
                }

                if (!kind.Shadow || kind.Far == null) continue;
                // Shadows never change over from full to simple, so they go in bigger squares: fewer things to draw.
                foreach (var group in kind.Squares.Values.SelectMany(list => list).GroupBy(p => (Mathf.FloorToInt(p.at.Origin.X / ShadowSquare), Mathf.FloorToInt(p.at.Origin.Z / ShadowSquare)))) Put(kind, $"_{group.Key.Item1}_{group.Key.Item2}", kind.Far, group.ToList(), 2);
            }

            _kinds.Clear(); // the nodes have the meshes now
        }

        private void Put(Kind kind, string where, Mesh mesh, List<(Transform3D at, Color custom, int by)> list, int part)
        {
            var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = list.Count };
            for (int i = 0; i < list.Count; i++)
            {
                multi.SetInstanceTransform(i, list[i].at);
                multi.SetInstanceCustomData(i, list[i].custom);
            }

            var node = new MultiMeshInstance3D
            {
                Name = kind.Name + new[] { "", "Far", "Shadow" }[part] + where, Multimesh = multi, MaterialOverride = kind.Material, ExtraCullMargin = kind.Grow,
                CastShadow = part == 2 ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.Off,
            };
            if (kind.Range > 0.0f && kind.Range <= 300.0f) node.Layers = DetailKit.SmallLayer; // left out of the mirror
            bool noted = part == 1 || kind.Far == null;
            SceneryNotes.Add(node, noted ? kind.Name : null, noted ? list.Select(p => p.at).ToArray() : null, noted ? list.Select(p => p.by).ToArray() : null);
            AddChild(node);
            // Distances are measured from the middle of what is drawn, so half the square's width comes on top.
            float reach = list.Count > 1 ? multi.GetAabb().Size.Length() * 0.35f : 0.0f;
            _nodes.Add((node, kind.Full, kind.Range, reach, kind.Far == null ? 3 : part));
        }

        public override void _EnterTree()
        {
            SceneryDetail.Changed += Follow;
            Follow(SceneryDetail.Level);
        }

        public override void _ExitTree() { SceneryDetail.Changed -= Follow; }

        private void Follow(float level)
        {
            foreach (var (node, full, range, reach, part) in _nodes)
            {
                float near = level < 0.125f ? 0.0f : full * Mathf.Lerp(0.25f, 1.0f, level) + reach, end = range > 0.0f ? range * Mathf.Lerp(0.55f, 1.0f, level) + reach : 0.0f;
                switch (part)
                {
                    case 0:
                    case 3:
                        node.Visible = near > 0.0f;
                        node.VisibilityRangeEnd = near;
                        break;
                    case 1:
                        node.VisibilityRangeBegin = near;
                        node.VisibilityRangeEnd = end;
                        break;
                    default:
                        node.Visible = range <= 0.0f || range > 300.0f || level > 0.4f; // small things cast none on weaker graphics cards
                        node.VisibilityRangeEnd = Mathf.Lerp(GraphicsQuality.BaseShadowDistance, 400.0f, level) + reach;
                        if (end > 0.0f) node.VisibilityRangeEnd = Mathf.Min(node.VisibilityRangeEnd, end);
                        break;
                }
            }
        }
    }
}
