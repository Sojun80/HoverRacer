using Godot;

namespace HoverRacer
{
    /// <summary>
    /// A bar of three lamps over the start line: they light red one by one
    /// on 3, 2, 1 and all turn green on GO. Built from the track, so every
    /// time trial track gets one.
    /// </summary>
    public partial class StartLights : Node3D
    {
        private const float BarHeight = 6.2f;
        private const float LampSpacing = 2.6f;
        private static readonly Color Red = new Color(1.0f, 0.02f, 0.01f);
        private static readonly Color Green = new Color(0.02f, 1.0f, 0.15f);
        private static readonly Color Dark = new Color(0.08f, 0.08f, 0.1f);

        private readonly StandardMaterial3D[] _lamps = new StandardMaterial3D[StartCountdown.Steps];
        private int _shownLit = -1;
        private bool _shownGreen;

        public static StartLights Build(TrackPath track)
        {
            var lights = new StartLights { Name = "StartLights" };
            Vector3 p = track.Points[0];
            Vector3 up = track.Ups[0].Normalized();
            Vector3 right = track.Rights[0].Normalized();
            Vector3 forward = up.Cross(right).Normalized(); // along the track, the way you drive
            // The lamps face back down the track, towards the grid.
            lights.Transform = new Transform3D(new Basis(right, up, forward), p);

            float half = track.HalfWidth(0) + 1.0f;
            var frame = new StandardMaterial3D { AlbedoColor = new Color(0.12f, 0.13f, 0.16f), Metallic = 0.4f, Roughness = 0.5f };
            var post = new BoxMesh { Size = new Vector3(0.6f, BarHeight + 0.8f, 0.6f) };
            foreach (float side in new[] { -half, half })
            {
                var body = new StaticBody3D { Position = new Vector3(side, (BarHeight + 0.8f) * 0.5f, 0.0f), CollisionLayer = TrackBuilder.WallLayer, CollisionMask = 0 };
                body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = post.Size } });
                body.AddChild(new MeshInstance3D { Mesh = post, MaterialOverride = frame });
                lights.AddChild(body);
            }

            lights.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(half * 2.0f + 0.6f, 0.4f, 0.5f) },
                MaterialOverride = frame,
                Position = new Vector3(0.0f, BarHeight + 0.6f, 0.0f),
            });

            // Lamp housing in the middle, lamps on its back face (towards the grid).
            float boxWidth = LampSpacing * StartCountdown.Steps + 0.6f;
            lights.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(boxWidth, 2.2f, 0.7f) },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.03f, 0.03f, 0.04f) },
                Position = new Vector3(0.0f, BarHeight - 0.6f, 0.0f),
            });
            var lampMesh = new CylinderMesh { TopRadius = 0.75f, BottomRadius = 0.75f, Height = 0.2f, RadialSegments = 24 };
            for (int i = 0; i < StartCountdown.Steps; i++)
            {
                // Unshaded so a lit lamp reads as strong red or green in daylight too.
                var mat = new StandardMaterial3D { AlbedoColor = Dark, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, EmissionEnabled = true, Emission = Colors.Black };
                lights._lamps[i] = mat;
                float x = (i - (StartCountdown.Steps - 1) * 0.5f) * LampSpacing;
                lights.AddChild(new MeshInstance3D
                {
                    Mesh = lampMesh,
                    MaterialOverride = mat,
                    Position = new Vector3(x, BarHeight - 0.6f, -0.42f),
                    RotationDegrees = new Vector3(90.0f, 0.0f, 0.0f),
                });
            }

            lights.Show(0, false);
            return lights;
        }

        /// <summary>Light the first `lit` lamps red, or all of them green.</summary>
        public void Show(int lit, bool green)
        {
            if (lit == _shownLit && green == _shownGreen)
            {
                return;
            }

            _shownLit = lit;
            _shownGreen = green;
            for (int i = 0; i < _lamps.Length; i++)
            {
                bool on = green || i < lit;
                Color c = green ? Green : Red;
                _lamps[i].AlbedoColor = on ? c : Dark;
                _lamps[i].Emission = on ? c : Colors.Black;
                _lamps[i].EmissionEnergyMultiplier = on ? 1.2f : 0.0f;
            }
        }
    }
}
