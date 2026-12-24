using System.Collections.Generic;
using Godot;

namespace HoverRacer
{
    /// <summary>
    /// A car's headlights, on at night. The light comes from 3 m above the nose, because from the nose it
    /// would only graze the road: a wide, short one for close by and a narrow one that reaches far ahead.
    /// Two small lamps on the nose show the car to the others.
    /// </summary>
    public partial class Headlights : Node3D
    {
        private const float LampOut = 0.30f; // metres from the car's middle
        private static readonly Color Warm = new Color(1.0f, 0.95f, 0.84f);
        private static readonly Dictionary<CarShape, Vector3> Noses = new Dictionary<CarShape, Vector3>();

        private readonly HoverCraft _craft;
        private SpotLight3D _near, _far;
        private Node3D _lamps;

        public Headlights(HoverCraft craft)
        {
            _craft = craft;
            Name = "Headlights";
        }

        public Headlights() { }

        public override void _Ready()
        {
            _near = AddSpot(70.0f, 42.0f, 12.0f);
            _far = AddSpot(210.0f, 17.0f, 3.2f);
            Visible = false;
        }

        public override void _Process(double delta)
        {
            bool on = DayLight.Headlights;
            if (on && (_lamps == null || !IsInstanceValid(_lamps) || _lamps.GetParent() != _craft.Model))
            {
                _craft.Model.AddChild(_lamps = MakeLamps(_craft.Model, _craft.Profile.Shape)); // on the body, so they lean with it
            }

            if (Visible == on)
            {
                return;
            }

            Visible = on;
            if (_lamps != null && IsInstanceValid(_lamps)) _lamps.Visible = on;
            _near.LightEnergy = 26.0f * DayLight.LampStrength;
            _far.LightEnergy = 190.0f * DayLight.LampStrength;
        }

        private static Node3D MakeLamps(Node3D model, CarShape shape)
        {
            if (!Noses.TryGetValue(shape, out Vector3 nose)) Noses[shape] = nose = FindNose(model);
            var glow = new StandardMaterial3D { AlbedoColor = Warm, EmissionEnabled = true, Emission = Warm, EmissionEnergyMultiplier = 6.0f };
            var lamps = new Node3D { Name = "Lamps" };
            foreach (int side in new[] { -1, 1 })
            {
                lamps.AddChild(new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = 0.07f, Height = 0.10f, RadialSegments = 8, Rings = 4 },
                    Position = new Vector3(nose.X * side, nose.Y, nose.Z),
                    MaterialOverride = glow,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
            }

            return lamps;
        }

        /// <summary>Where a lamp sits on this body: on top of its skin, just behind the front edge.</summary>
        private static Vector3 FindNose(Node3D model)
        {
            var faces = new List<Vector3>();
            foreach (Node child in model.GetChildren())
            {
                if (child is not MeshInstance3D { Mesh: ArrayMesh mesh } part) continue;
                foreach (Vector3 v in mesh.GetFaces()) faces.Add(part.Transform * v);
            }

            for (float z = -2.6f; z < 0.0f; z += 0.04f)
            {
                if (Top(faces, z) is not null && Top(faces, z + 0.15f) is float y) return new Vector3(LampOut, y + 0.02f, z + 0.15f);
            }

            return new Vector3(LampOut, 0.1f, -1.5f);
        }

        /// <summary>The highest point of the body over one spot, or null where there is none.</summary>
        private static float? Top(List<Vector3> faces, float z)
        {
            float? top = null;
            var at = new Vector2(LampOut, z);
            for (int i = 0; i + 2 < faces.Count; i += 3)
            {
                Vector3 a = faces[i], b = faces[i + 1], c = faces[i + 2];
                Vector2 ab = new Vector2(b.X - a.X, b.Z - a.Z), ac = new Vector2(c.X - a.X, c.Z - a.Z), ap = at - new Vector2(a.X, a.Z);
                float area = ab.Cross(ac);
                if (Mathf.Abs(area) < 1e-6f) continue;
                float u = ap.Cross(ac) / area, v = ab.Cross(ap) / area;
                if (u < 0.0f || v < 0.0f || u + v > 1.0f) continue;
                float y = a.Y + u * (b.Y - a.Y) + v * (c.Y - a.Y);
                if (top == null || y > top) top = y;
            }

            return top;
        }

        private SpotLight3D AddSpot(float range, float angle, float down)
        {
            var spot = new SpotLight3D
            {
                Position = new Vector3(0.0f, 3.2f, -2.4f),
                RotationDegrees = new Vector3(-down, 0.0f, 0.0f),
                SpotRange = range,
                SpotAngle = angle,
                SpotAttenuation = 1.0f,
                SpotAngleAttenuation = 0.8f,
                LightColor = Warm,
                LightVolumetricFogEnergy = 0.045f,
                LightSpecular = 0.4f,
                ShadowEnabled = false,
            };
            AddChild(spot);
            return spot;
        }
    }
}
