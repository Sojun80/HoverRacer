using Godot;
using System.Collections.Generic;
using System.Linq;

namespace HoverRacer
{
    /// <summary>
    /// Finds the track files. From the project they are in tracks/; the finished game has them built in,
    /// and a file of the same name in a tracks folder beside the game is used instead.
    /// </summary>
    public static class TrackFiles
    {
        /// <summary>The track to load with "-- track=NAME", for one that isn't in the menu. Empty without it.</summary>
        public static readonly string Asked = OS.GetCmdlineUserArgs().Where(a => a.StartsWith("track=")).Select(a => a["track=".Length..]).FirstOrDefault() ?? "";

        /// <summary>For tests, "-- laid=code": Redbark Hollow as its C# lays it, to compare with its file. The C# goes once Sojun has driven the file's.</summary>
        public static readonly bool FromCode = OS.GetCmdlineUserArgs().Contains("laid=code");

        public static string PathOf(string name)
        {
            string file = "tracks/" + name + TrackFile.Extension;
            if (!OS.HasFeature("editor"))
            {
                string beside = OS.GetExecutablePath().GetBaseDir().PathJoin(file);
                if (FileAccess.FileExists(beside)) return beside;
            }

            return "res://" + file;
        }

        public static TrackFile Read(string name)
        {
            string path = PathOf(name);
            return TrackFile.Read(FileAccess.FileExists(path) ? FileAccess.GetFileAsString(path) : "", $"tracks/{name}{TrackFile.Extension}");
        }

        /// <summary>The track in a file, or `otherwise` if the file has mistakes; `errors` then says which.</summary>
        public static TrackPath Make(string name, System.Func<TrackPath> otherwise, out IReadOnlyList<string> errors)
        {
            TrackFile file = Read(name);
            errors = file.Errors;
            return file.Track ?? otherwise();
        }
    }
}
