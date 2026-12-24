using Godot;

namespace HoverRacer
{
    /// <summary>Energy bar for turbo and abilities later on. Shown full; nothing uses it yet.</summary>
    public partial class EnergyBar : Control
    {
        private static readonly Color Back = new Color(0.04f, 0.06f, 0.11f, 0.72f);
        private static readonly Color Fill = new Color(0.1f, 0.8f, 0.95f);

        /// <summary>0..1. Stays at 1 until energy is used for something.</summary>
        public float Level { get; set; } = 1.0f;

        public override void _Draw()
        {
            Font font = ThemeDB.FallbackFont;
            DrawStringOutline(font, new Vector2(0.0f, 14.0f), "ENERGY", HorizontalAlignment.Left, -1, 14, 5, new Color(0, 0, 0, 0.85f));
            DrawString(font, new Vector2(0.0f, 14.0f), "ENERGY", HorizontalAlignment.Left, -1, 14, new Color(0.8f, 0.88f, 1.0f));
            var bar = new Rect2(0.0f, 20.0f, Size.X, 12.0f);
            DrawRect(bar, Back, true);
            DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * Mathf.Clamp(Level, 0.0f, 1.0f), bar.Size.Y)), Fill, true);
            DrawRect(bar, new Color(Fill, 0.5f), false, 1.0f);
        }
    }
}
