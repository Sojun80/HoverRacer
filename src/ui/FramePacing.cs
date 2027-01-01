using Godot;

namespace HoverRacer
{
    /// <summary>
    /// VSYNC in the menus. ON shows the newest finished picture at each beat of the screen (mailbox), so one that comes a
    /// little late doesn't cost a whole beat as it does with plain vsync, and nothing tears. Where the graphics card can't do
    /// that, Godot uses plain vsync instead. OFF never waits, and may tear.
    /// </summary>
    public static class FramePacing
    {
        public static bool On
        {
            get => GameSettings.LoadNumber("graphics", "vsync", 1) > 0;
            set { GameSettings.SaveNumber("graphics", "vsync", value ? 1 : 0); Apply(); }
        }

        public static void Apply() => DisplayServer.WindowSetVsyncMode(On ? DisplayServer.VSyncMode.Mailbox : DisplayServer.VSyncMode.Disabled);

        /// <summary>For the line at the top of the screen.</summary>
        public static string Now => DisplayServer.WindowGetVsyncMode() switch
        {
            DisplayServer.VSyncMode.Mailbox => "vsync smooth",
            DisplayServer.VSyncMode.Disabled => "vsync off",
            _ => "vsync plain",
        };
    }
}
