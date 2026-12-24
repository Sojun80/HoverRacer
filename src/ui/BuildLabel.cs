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
            label.AddThemeColorOverride("font_color", new Color(1.0f, 1.0f, 1.0f, 0.6f));
            label.AddThemeColorOverride("font_outline_color", new Color(0.0f, 0.0f, 0.0f, 0.45f));
            label.AddThemeConstantOverride("outline_size", 3); // readable on white kerbs and dark road alike
            label.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
            label.GrowVertical = Control.GrowDirection.Begin;
            label.OffsetLeft = 10.0f;
            label.OffsetBottom = -6.0f;
            AddChild(label);

            // For the build command's quick check: `-- --check-frames N` runs N frames, then
            // quits the way the QUIT button does (sound stopped first).
            string[] args = OS.GetCmdlineUserArgs();
            int at = System.Array.IndexOf(args, "--check-frames");
            if (at >= 0 && at + 1 < args.Length) int.TryParse(args[at + 1], out _checkFrames);
        }

        private int _checkFrames, _frames;

        public override void _Process(double delta)
        {
            if (_checkFrames > 0 && ++_frames == _checkFrames)
            {
                GameAudio.QuitGame(GetTree());
            }
        }
    }
}
