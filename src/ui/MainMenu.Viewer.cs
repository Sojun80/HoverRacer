namespace HoverRacer
{
    /// <summary>The menu's way into the map viewer and back. Only from the title and the time trial pause screen, so never in a race.</summary>
    public partial class MainMenu
    {
        /// <summary>The map viewer while it's open, else null.</summary>
        public MapViewer Viewer { get; private set; }
        private Screen _viewerBack = Screen.Title;

        private void OpenViewer(Screen back)
        {
            _viewerBack = back;
            Show(Screen.Viewer);
            Viewer = new MapViewer { Name = "MapViewer", Game = Game };
            Viewer.Closed = () =>
            {
                CloseViewer();
                Show(_viewerBack);
            };
            Viewer.Another = mode =>
            {
                CloseViewer();
                Game.Load(mode, () => Game.StartMode(mode), () => OpenViewer(_viewerBack));
            };
            Game.AddChild(Viewer);
        }

        private void CloseViewer()
        {
            Game.RemoveChild(Viewer);
            Viewer.QueueFree();
            Viewer = null;
        }
    }
}
