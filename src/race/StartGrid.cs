using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The starting spots behind the line: two staggered columns, pole on the left.
    /// Painted on the road during a race.
    /// </summary>
    public static class StartGrid
    {
        private const float FirstBack = 10.0f;  // metres from the line to the first car's middle
        private const float RowBack = 7.0f;     // and from each car to the next one back
        private const float Side = 4.2f;        // metres either side of the centre line

        /// <summary>The road sample a spot is on, below 0 because it is before the line.</summary>
        public static int Sample(int spot) => -Mathf.RoundToInt((FirstBack + RowBack * spot) / TrackPath.Step);

        /// <summary>Where the car on a spot starts, 0 = pole.</summary>
        public static Transform3D Place(TrackPath track, int spot, float height = 1.6f)
        {
            Transform3D at = track.SpawnTransform(Sample(spot), height);
            at.Origin += at.Basis.X * Across(track, spot);
            return at;
        }

        private static float Across(TrackPath track, int spot)
        {
            float side = Mathf.Min(Side, track.HalfWidth(Sample(spot)) * 0.45f);
            return spot % 2 == 0 ? -side : side;
        }

        /// <summary>A painted bracket and a number for each spot.</summary>
        public static Node3D Build(TrackPath track, int spots)
        {
            var root = new Node3D { Name = "StartGrid" };
            var paint = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.96f, 1.0f), Roughness = 0.7f };
            for (int spot = 0; spot < spots; spot++)
            {
                var box = new Node3D { Name = $"Spot{spot + 1}", Transform = Place(track, spot, 0.05f) };
                root.AddChild(box);
                void Line(float width, float length, float x, float z) => box.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(width, 0.02f, length) },
                    MaterialOverride = paint,
                    Position = new Vector3(x, 0.0f, z),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
                Line(4.4f, 0.22f, 0.0f, -2.9f);
                Line(0.22f, 1.8f, -2.1f, -2.0f);
                Line(0.22f, 1.8f, 2.1f, -2.0f);
                box.AddChild(new Label3D
                {
                    Text = (spot + 1).ToString(),
                    FontSize = 128,
                    PixelSize = 0.012f,
                    OutlineSize = 0,
                    Modulate = paint.AlbedoColor,
                    Position = new Vector3(0.0f, 0.02f, 2.3f), // close behind the car, so you see it above the energy bar
                    RotationDegrees = new Vector3(-90.0f, 0.0f, 0.0f),
                });
            }

            return root;
        }
    }
}
