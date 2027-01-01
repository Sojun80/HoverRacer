using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace HoverRacer
{
    /// <summary>
    /// The one setting for how rich the scenery is: 0 is the plain look the
    /// maps started with, 1 is everything. Change it at any time; whatever is
    /// loaded follows at once. It only changes what is drawn: collision, laps
    /// and the road are the same at every level.
    /// </summary>
    public static class SceneryDetail
    {
        public const float Default = 0.5f;
        private static float _level = Default;

        /// <summary>Called with the new level, after a change.</summary>
        public static event Action<float> Changed;

        public static float Level
        {
            get => _level;
            set
            {
                float level = Mathf.Clamp(value, 0.0f, 1.0f);
                if (Mathf.IsEqualApprox(level, _level)) return;
                _level = level;
                Changed?.Invoke(level);
            }
        }
    }

    /// <summary>
    /// Holds the parts of one map that depend on SceneryDetail, and switches
    /// them when it changes. Add one to the map's node tree; it goes with it.
    /// </summary>
    public partial class DetailSet : Node3D
    {
        private readonly List<(Node3D node, float from, float until)> _nodes = new List<(Node3D, float, float)>();
        private readonly List<(MeshInstanceSet node, float from)> _crowds = new List<(MeshInstanceSet, float)>();
        private readonly List<(GeometryInstance3D node, Material plain, Material fine)> _materials = new List<(GeometryInstance3D, Material, Material)>();
        private readonly List<ShaderMaterial> _shaders = new List<ShaderMaterial>();

        // Each kind shares one mesh across all of its map squares. Keep the original
        // for Plain/Low, and build the finer versions only when first selected.
        private sealed class MeshLevels
        {
            public Func<int, Mesh> Build;
            public readonly Mesh[] Versions = new Mesh[4];
            public readonly List<MultiMesh> Batches = new List<MultiMesh>();
        }

        private readonly Dictionary<Mesh, MeshLevels> _levels = new Dictionary<Mesh, MeshLevels>();

        public Mesh Vary(Func<int, Mesh> build)
        {
            Mesh original = build(0);
            var levels = new MeshLevels { Build = build };
            levels.Versions[0] = original;
            _levels.Add(original, levels);
            return original;
        }

        public void TrackMesh(MultiMesh batch)
        {
            if (_levels.TryGetValue(batch.Mesh, out MeshLevels levels))
            {
                levels.Batches.Add(batch);
            }
        }

        /// <summary>The level small pieces cast shadows from.</summary>
        public const float SmallShadows = 0.7f;

        private class MeshInstanceSet
        {
            public MultiMeshInstance3D Node;
            public int Count;
            public float Range;
            public bool Thin;    // fewer of them at lower levels
            public bool Shadow;
            public float ShadowFrom;
        }

        public override void _EnterTree()
        {
            SceneryDetail.Changed += Apply;
            Apply(SceneryDetail.Level);
        }

        public override void _ExitTree() { SceneryDetail.Changed -= Apply; }

        /// <summary>Draws the node only while from is at or below the level and the level is below until.</summary>
        public void Show(Node3D node, float from, float until = 2.0f) { _nodes.Add((node, from, until)); }

        /// <summary>Uses the plain material at level 0 and the fine one above it. The fine shader's "detail" follows the level.</summary>
        public void Swap(GeometryInstance3D node, ShaderMaterial fine)
        {
            _materials.Add((node, node.MaterialOverride, fine));
            Follow(fine);
        }

        /// <summary>Keeps a shader's "detail" parameter at the level.</summary>
        public void Follow(ShaderMaterial material)
        {
            if (!_shaders.Contains(material)) _shaders.Add(material);
        }

        /// <summary>A MultiMesh whose draw distance (and, if thin, how many there are) grows with the level.</summary>
        public void Crowd(MultiMeshInstance3D node, int count, float from, float range, bool thin, bool shadow, float shadowFrom = SmallShadows)
        {
            _crowds.Add((new MeshInstanceSet { Node = node, Count = count, Range = range, Thin = thin, Shadow = shadow, ShadowFrom = shadowFrom }, from));
        }

        private void Apply(float level)
        {
            int tier = level >= 1.0f ? 3 : level >= 0.75f ? 2 : level >= 0.5f ? 1 : 0;
            foreach (MeshLevels levels in _levels.Values)
            {
                if (levels.Batches.Count == 0) continue;
                Mesh mesh = levels.Versions[tier] ??= levels.Build(tier);
                foreach (MultiMesh batch in levels.Batches)
                {
                    batch.Mesh = mesh;
                }
            }

            foreach (var n in _nodes)
            {
                n.node.Visible = level >= n.from && level < n.until;
            }

            foreach (var c in _crowds)
            {
                MeshInstanceSet set = c.node;
                bool on = level > 0.0f && level >= c.from;
                set.Node.Visible = on;
                if (!on) continue;
                float share = c.from < 1.0f ? (level - c.from) / (1.0f - c.from) : 1.0f; // 0 where it first shows, 1 at the top
                set.Node.Multimesh.VisibleInstanceCount = set.Thin ? Mathf.Clamp(Mathf.CeilToInt(set.Count * Mathf.Lerp(0.30f, 1.0f, share)), 1, set.Count) : -1;
                if (set.Range > 0.0f)
                {
                    set.Node.VisibilityRangeEnd = set.Range * Mathf.Lerp(0.30f, 1.0f, level) + set.Node.Multimesh.GetAabb().Size.Length() * 0.5f;
                }

                // Small things only cast shadows near the top: that is the dearest part of them.
                set.Node.CastShadow = set.Shadow && level >= set.ShadowFrom ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
            }

            foreach (var m in _materials)
            {
                m.node.MaterialOverride = level > 0.0f ? m.fine : m.plain;
            }

            foreach (ShaderMaterial s in _shaders)
            {
                s.SetShaderParameter("detail", level);
            }
        }
    }

    /// <summary>
    /// Collects thousands of small pieces and turns them into MultiMeshes, one
    /// per kind and per square of ground, so what is out of view or far off
    /// isn't drawn. Each piece carries a tint and one number for its shader.
    /// </summary>
    public class DetailKit
    {
        private class Group
        {
            public string Name;
            public Mesh Mesh;
            public Material Material;
            public float From, Range, Square, Grow, ShadowFrom;
            public bool Shadow, Thin;
            public readonly Dictionary<(int, int), List<(Transform3D at, Color custom, int by)>> Squares = new Dictionary<(int, int), List<(Transform3D, Color, int)>>();
        }

        /// <summary>The render layer small pieces are on. The rear-view mirror leaves it out, which halves their cost.</summary>
        public const uint SmallLayer = 1u << 1;

        private readonly Dictionary<string, Group> _groups = new Dictionary<string, Group>();
        private readonly Material _material;

        public DetailKit(Material material) { _material = material; }

        /// <summary>
        /// A kind of piece: the level it first shows at, how far off it is drawn
        /// at the top level (0 = any distance), whether there are fewer at lower
        /// levels, and the size of the squares it is split into. Grow is room
        /// for pieces whose shader moves them, in metres. ShadowFrom is the level
        /// its shadow starts at.
        /// </summary>
        public void Define(string name, Mesh mesh, float from, float range, bool shadow = false, bool thin = false, float square = 120.0f, Material material = null, float grow = 0.0f, float shadowFrom = DetailSet.SmallShadows)
        {
            _groups[name] = new Group { Name = name, Mesh = mesh, Material = material ?? _material, From = from, Range = range, Shadow = shadow, Thin = thin, Square = square, Grow = grow, ShadowFrom = shadowFrom };
        }

        public void Add(string name, Transform3D at, Color tint, float number = 0.0f, [CallerMemberName] string by = "", [CallerFilePath] string file = "")
        {
            Group g = _groups[name];
            var key = (Mathf.FloorToInt(at.Origin.X / g.Square), Mathf.FloorToInt(at.Origin.Z / g.Square));
            if (!g.Squares.TryGetValue(key, out var list))
            {
                g.Squares[key] = list = new List<(Transform3D, Color, int)>();
            }

            list.Add((at, new Color(tint, number), SceneryNotes.Number(file, by)));
        }

        public int Count(string name)
        {
            int n = 0;
            foreach (var s in _groups[name].Squares.Values) n += s.Count;
            return n;
        }

        public void Commit(DetailSet set)
        {
            var random = new Random(5);
            foreach (Group g in _groups.Values)
            {
                foreach (var square in g.Squares)
                {
                    List<(Transform3D at, Color custom, int by)> list = square.Value;
                    for (int i = list.Count - 1; g.Thin && i > 0; i--)
                    {
                        int k = random.Next(i + 1); // so that a part of them is spread evenly
                        (list[i], list[k]) = (list[k], list[i]);
                    }

                    var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = g.Mesh, InstanceCount = list.Count };
                    for (int i = 0; i < list.Count; i++)
                    {
                        multi.SetInstanceTransform(i, list[i].at);
                        multi.SetInstanceCustomData(i, list[i].custom);
                    }

                    var node = new MultiMeshInstance3D { Name = $"{g.Name}_{square.Key.Item1}_{square.Key.Item2}", Multimesh = multi, MaterialOverride = g.Material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = g.Grow };
                    if (g.Range > 0.0f && g.Range <= 300.0f) node.Layers = SmallLayer; // left out of the mirror
                    set.TrackMesh(multi);
                    set.AddChild(node);
                    SceneryNotes.Add(node, g.Name, list.Select(p => p.at).ToArray(), list.Select(p => p.by).ToArray(), true);
                    set.Crowd(node, list.Count, g.From, g.Range, g.Thin, g.Shadow, g.ShadowFrom);
                }
            }
        }
    }
}
