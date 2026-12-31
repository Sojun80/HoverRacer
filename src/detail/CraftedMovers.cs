using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Things that move along, like skiers and the chairs of a lift: each frame the ones near the camera are drawn
    /// with their full mesh and the rest with a simple one. Call Begin, Put for each, then End.
    /// </summary>
    public partial class CraftedMovers : Node3D
    {
        private readonly MultiMesh _near, _far;
        private readonly float _full;
        private int _nears, _fars;
        private float _reach;
        private Vector3 _eye;

        /// <param name="full">How far the full mesh is used at the top DETAIL level, in metres.</param>
        /// <param name="room">Everywhere they can go.</param>
        public CraftedMovers(string name, Mesh near, Mesh far, Material material, int count, float full, float range, Aabb room)
        {
            Name = name;
            _full = full;
            MultiMesh Make(string part, Mesh mesh)
            {
                var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = count, VisibleInstanceCount = 0 };
                AddChild(new MultiMeshInstance3D { Name = part, Multimesh = multi, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = room, VisibilityRangeEnd = range, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
                return multi;
            }

            _near = Make("Near", near);
            _far = Make("Far", far);
        }

        public CraftedMovers() { }

        public void Begin()
        {
            _nears = _fars = 0;
            Camera3D camera = IsInsideTree() ? GetViewport().GetCamera3D() : null;
            float level = SceneryDetail.Level;
            _reach = camera == null || level < 0.125f ? 0.0f : _full * Mathf.Lerp(0.35f, 1.0f, level);
            if (camera != null) _eye = camera.GlobalPosition;
        }

        public void Put(Transform3D at, Color custom)
        {
            bool near = at.Origin.DistanceSquaredTo(_eye) < _reach * _reach;
            MultiMesh to = near ? _near : _far;
            int k = near ? _nears++ : _fars++;
            to.SetInstanceTransform(k, at);
            to.SetInstanceCustomData(k, custom);
        }

        public void End()
        {
            _near.VisibleInstanceCount = _nears;
            _far.VisibleInstanceCount = _fars;
        }
    }
}
