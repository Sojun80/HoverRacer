using Godot;
using System.Collections.Generic;
using System.Linq;

namespace HoverRacer
{
    /// <summary>One thing standing in the world: a tree, a house, a sign, or one large mesh made of many pieces.</summary>
    public sealed class MapItem
    {
        public string Kind, By = "";
        public bool Fine;       // a small extra of the DETAIL steps
        public bool Merged;     // a mesh spread over a large part of the map: only a piece of it is ever meant
        public Mesh Mesh;       // null for a sign
        public Transform3D At;
        public Aabb Box;        // in the world
        public Vector3 Middle => Box.GetCenter();
        public Vector3 Foot => new Vector3(Middle.X, Box.Position.Y, Middle.Z);
    }

    /// <summary>Lists everything on a map for the viewer, and finds the thing under a line of sight.</summary>
    public sealed class MapItems
    {
        private const float Large = 60.0f; // metres: a single mesh wider than this counts as many pieces
        // The road and the ground are described by themselves, and the far background can't be pointed at.
        private static readonly string[] Ground = { "Road", "Land", "Verge", "Sea", "FarIslands", "FarPeaks", "StartLine", "Surfaces", "Shadow" };

        public readonly List<MapItem> All = new List<MapItem>();
        private readonly Dictionary<Mesh, TriangleMesh> _triangles = new Dictionary<Mesh, TriangleMesh>();
        private readonly Dictionary<MapItem, Vector3[]> _pieces = new Dictionary<MapItem, Vector3[]>();

        public MapItems(Node world)
        {
            if (world != null) Walk(world, "", "");
        }

        /// <summary>A node's own name without the square of the map or the number Godot puts after it. Empty if it was given none.</summary>
        private static string Plain(Node node)
        {
            string name = node.Name.ToString();
            if (name.StartsWith('@')) return "";
            while (name.Contains('_') && name[(name.LastIndexOf('_') + 1)..].TrimStart('-').All(char.IsDigit)) name = name[..name.LastIndexOf('_')];
            return name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
        }

        private void Walk(Node node, string parent, string by)
        {
            string own = Plain(node), name = own != "" ? own : parent;
            SceneryNotes.Note note = SceneryNotes.Of(node);
            if (note?.By is { Length: > 0 }) by = SceneryNotes.Caller(note.By[0]);
            if (node is CollisionObject3D or HoverCraft) return;
            switch (node)
            {
                case Label3D sign when sign.Text.Trim() != "":
                    var around = new Aabb(sign.GlobalPosition, Vector3.Zero).Grow(1.5f);
                    All.Add(new MapItem { Kind = $"sign \"{sign.Text.Replace("\n", " ")}\"", By = by, At = sign.GlobalTransform, Box = around });
                    break;
                case MultiMeshInstance3D many when many.Multimesh?.Mesh != null:
                    if (note != null && note.Kind == null) break; // another part of something listed already
                    Crowd(many, note, name, by);
                    break;
                case MeshInstance3D one when one.Mesh != null && !Ground.Contains(own) && !(own == "" && Wide(one)):
                    Aabb box = one.GlobalTransform * one.Mesh.GetAabb();
                    if (box.Size.X < 3000.0f) All.Add(new MapItem { Kind = own != "" ? own : (name == "" ? "unnamed thing" : $"unnamed thing in {name}"), By = by, Mesh = one.Mesh, At = one.GlobalTransform, Box = box, Merged = Wide(one) });
                    break;
            }

            foreach (Node child in node.GetChildren()) Walk(child, name.StartsWith("Track_") || name is "World" ? "" : name, by);
        }

        private static bool Wide(MeshInstance3D one)
        {
            Vector3 size = one.Mesh.GetAabb().Size;
            return Mathf.Max(size.X, size.Z) > Large;
        }

        private void Crowd(MultiMeshInstance3D many, SceneryNotes.Note note, string name, string by)
        {
            Aabb box = many.Multimesh.Mesh.GetAabb();
            int count = note?.At?.Length ?? many.Multimesh.InstanceCount;
            for (int i = 0; i < count; i++)
            {
                Transform3D at = many.GlobalTransform * (note?.At != null ? note.At[i] : many.Multimesh.GetInstanceTransform(i));
                string placed = note?.By == null ? by : SceneryNotes.Caller(note.By[Mathf.Min(i, note.By.Length - 1)]);
                All.Add(new MapItem { Kind = note?.Kind ?? name, By = placed, Fine = note?.Fine ?? false, Mesh = many.Multimesh.Mesh, At = at, Box = at * box });
            }
        }

        /// <summary>The middles of a large mesh's triangles, in the world.</summary>
        public Vector3[] Pieces(MapItem item)
        {
            if (_pieces.TryGetValue(item, out Vector3[] middles)) return middles;
            Vector3[] f = item.Mesh.GetFaces();
            middles = new Vector3[f.Length / 3];
            for (int k = 0; k < middles.Length; k++) middles[k] = item.At * ((f[k * 3] + f[k * 3 + 1] + f[k * 3 + 2]) / 3.0f);
            return _pieces[item] = middles;
        }

        /// <summary>How far along a line of sight a box begins: 0 from inside it, a huge number if it misses.</summary>
        public static float Enters(Aabb box, Vector3 from, Vector3 along)
        {
            float near = 0.0f, far = float.MaxValue;
            for (int k = 0; k < 3; k++)
            {
                float low = box.Position[k] - from[k], high = box.End[k] - from[k];
                if (Mathf.Abs(along[k]) < 1e-7f)
                {
                    if (low > 0.0f || high < 0.0f) return float.MaxValue;
                    continue;
                }

                (low, high) = (low / along[k], high / along[k]);
                near = Mathf.Max(near, Mathf.Min(low, high));
                far = Mathf.Min(far, Mathf.Max(low, high));
            }

            return near <= far ? near : float.MaxValue;
        }

        /// <summary>The first thing a line of sight meets within `reach` metres, and how far off it is. Null if none.</summary>
        public MapItem Hit(Vector3 from, Vector3 along, float reach, out float distance)
        {
            MapItem best = null;
            distance = reach;
            var near = new List<(MapItem item, float at)>();
            foreach (MapItem item in All)
            {
                float at = Enters(item.Box.Grow(0.05f), from, along);
                if (at < reach) near.Add((item, at));
            }

            foreach ((MapItem item, float at) in near.OrderBy(n => n.at))
            {
                if (at > distance) break;
                float hit = at;
                if (item.Mesh != null)
                {
                    if (!_triangles.TryGetValue(item.Mesh, out TriangleMesh triangles)) _triangles[item.Mesh] = triangles = item.Mesh.GenerateTriangleMesh();
                    if (triangles == null) continue;
                    Transform3D back = item.At.AffineInverse();
                    var met = triangles.IntersectRay(back * from, (back.Basis * along).Normalized());
                    if (met == null || met.Count == 0) continue;
                    hit = (item.At * met["position"].AsVector3()).DistanceTo(from);
                }

                // A small extra lying on something else gives way to it.
                if (hit < distance) (best, distance) = (item, hit);
            }

            return best;
        }
    }
}
