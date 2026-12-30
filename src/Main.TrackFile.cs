using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>Tracks that come from a text file in tracks/: which map uses which, and loading one again when it's saved.</summary>
    public partial class Main
    {
        private ulong _trackModifiedTime;
        private double _trackCheckTimer;

        /// <summary>The track file a map is made from, or null for a map laid out in C#.</summary>
        private static string FileOf(int mode) => mode == 1 ? "oval" : (mode == 6 && !TrackFiles.FromCode ? "redbark" : (mode == 7 ? "rustfall" : (mode == PipeMode ? "pipes" : (mode == FileMode ? TrackFiles.Asked : null))));

        /// <summary>Straight to the track named when the game was started, if there was one.</summary>
        private void OpenAskedTrack()
        {
            if (TrackFiles.Asked == "") return;
            _menu.Show(MainMenu.Screen.Hidden);
            SetMode(FileMode);
        }

        /// <summary>
        /// Lays the track again whenever its file is saved, and starts from the line. With a mistake in the
        /// file the track stays as it was, and the screen says which line is wrong. Never during a race. Returns what happened, if anything did.
        /// </summary>
        public string WatchTrackFile(double delta)
        {
            _trackCheckTimer -= delta;
            if (_trackCheckTimer > 0.0 || _race != null || IsLoading || FileOf(_mode) is not string name) return "";
            _trackCheckTimer = TuningCheckInterval;
            ulong modified = FileAccess.GetModifiedTime(TrackFiles.PathOf(name));
            if (modified == 0 || modified == _trackModifiedTime) return "";
            _trackModifiedTime = modified;
            IReadOnlyList<string> errors = TrackFiles.Read(name).Errors;
            if (errors.Count == 0)
            {
                GD.Print($"tracks/{name}{TrackFile.Extension} was saved: laid again");
                int mode = _mode;
                _mode = -1;
                SetMode(mode);
                return "The track was laid again from its file";
            }

            string message = $"tracks/{name}{TrackFile.Extension} {errors[0]}{(errors.Count > 1 ? $" (and {errors.Count - 1} more)" : "")}";
            _hud.ShowStatus(message, true);
            foreach (string error in errors) GD.Print($"tracks/{name}{TrackFile.Extension} {error}");
            return message;
        }
    }
}
