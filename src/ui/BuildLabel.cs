using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The build number, small and quiet in the bottom left corner, over every screen
    /// (title, pause and while driving), so a screenshot shows which build it is.
    /// </summary>
    public partial class BuildLabel : CanvasLayer
    {
        public override void _Ready()
        {
            Layer = 20; // above the menus (10) and the race screen
            ProcessMode = ProcessModeEnum.Always;
            var label = new Label
            {
                Name = "Build",
                Text = "build " + BuildInfo.Number,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            label.AddThemeFontSizeOverride("font_size", 13);
            label.AddThemeColorOverride("font_color", new Color(1.0f, 1.0f, 1.0f, 0.42f));
            label.AddThemeColorOverride("font_shadow_color", new Color(0.0f, 0.0f, 0.0f, 0.35f));
            label.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
            label.GrowVertical = Control.GrowDirection.Begin;
            label.OffsetLeft = 10.0f;
            label.OffsetBottom = -6.0f;
            AddChild(label);
        }
    }
}
