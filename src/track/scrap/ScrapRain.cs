using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>A light rain that goes where the camera goes, and stops inside the halls and the drum.</summary>
    public partial class ScrapRain : Node3D
    {
        private readonly List<(Vector3 at, float reach)> _dry = new List<(Vector3, float)>();
        private readonly GpuParticles3D _drops;

        public ScrapRain(TrackPath[] roads)
        {
            foreach (TrackPath road in roads)
            {
                foreach (TrackMachine m in road.Machines)
                {
                    if (m.Name is not ("crusher" or "drum")) continue;
                    for (int i = m.From + 2; i <= m.To - 2; i += 3) _dry.Add((road.Point(i), road.HalfWidth(i) + 2.0f));
                }
            }

            _drops = new GpuParticles3D
            {
                Amount = 1100, Lifetime = 0.75, Preprocess = 0.75, LocalCoords = false, FixedFps = 0, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                VisibilityAabb = new Aabb(new Vector3(-45.0f, -30.0f, -45.0f), new Vector3(90.0f, 60.0f, 90.0f)),
                ProcessMaterial = new ParticleProcessMaterial
                {
                    EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(34.0f, 3.0f, 34.0f),
                    Direction = new Vector3(0.12f, -1.0f, 0.05f), Spread = 1.5f, InitialVelocityMin = 34.0f, InitialVelocityMax = 42.0f, Gravity = Vector3.Zero,
                },
                DrawPass1 = new BoxMesh
                {
                    Size = new Vector3(0.022f, 1.1f, 0.022f),
                    Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.72f, 0.82f, 0.90f, 0.22f) },
                },
            };
            AddChild(_drops);
        }

        public override void _Process(double delta)
        {
            Camera3D camera = GetViewport().GetCamera3D();
            if (camera == null) return;
            Vector3 at = camera.GlobalPosition;
            _drops.GlobalPosition = at - camera.GlobalBasis.Z * 16.0f + Vector3.Up * 14.0f;
            bool dry = false;
            foreach (var (p, reach) in _dry) dry |= p.DistanceSquaredTo(at) < (reach + 4.0f) * (reach + 4.0f);
            _drops.Visible = !dry;
        }
    }
}
