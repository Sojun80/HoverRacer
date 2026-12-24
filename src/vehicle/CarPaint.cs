using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Tells the cars in a race apart: a colour for each, washed over the hull's paint and
    /// put in its glowing lines. Works on any car whose drawn body is a mesh called "Hull".
    /// </summary>
    public static class CarPaint
    {
        public static readonly Color[] Colors =
        {
            new Color(0.10f, 0.80f, 1.00f), // cyan, as the car comes
            new Color(1.00f, 0.42f, 0.08f), // orange
            new Color(0.35f, 1.00f, 0.25f), // green
            new Color(1.00f, 0.20f, 0.75f), // pink
            new Color(1.00f, 0.88f, 0.15f), // yellow
            new Color(0.60f, 0.35f, 1.00f), // violet
            new Color(1.00f, 0.15f, 0.15f), // red
            new Color(0.92f, 0.94f, 1.00f), // white
        };

        public static readonly string[] Names = { "CYAN", "ORANGE", "GREEN", "PINK", "YELLOW", "VIOLET", "RED", "WHITE" };

        /// <summary>Paint a car. 0 leaves it as made.</summary>
        public static void Apply(HoverCraft craft, int paint)
        {
            var hull = craft.FindChild("Hull", true, false) as MeshInstance3D;
            if (hull?.Mesh == null)
            {
                return;
            }

            Color color = Colors[paint % Colors.Length];
            for (int s = 0; s < hull.Mesh.GetSurfaceCount(); s++)
            {
                hull.SetSurfaceOverrideMaterial(s, null);
                if (paint % Colors.Length == 0 || hull.Mesh.SurfaceGetMaterial(s) is not StandardMaterial3D made)
                {
                    continue;
                }

                var material = (StandardMaterial3D)made.Duplicate();
                if (made.EmissionEnabled)
                {
                    material.Emission = color;
                    material.AlbedoColor = new Color(color.R * 0.3f, color.G * 0.3f, color.B * 0.3f);
                }
                else
                {
                    // Mostly the colour, with enough white left that the panels still differ.
                    material.AlbedoColor = made.AlbedoColor * new Color(1.0f, 1.0f, 1.0f).Lerp(color, 0.72f) * 1.25f;
                }

                hull.SetSurfaceOverrideMaterial(s, material);
            }
        }
    }
}
