using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Remembers what each crowd of scenery is called, where every one of it stands and which method in the
    /// code put it there, so the map viewer can say so. Written while a map is built; nothing else reads it.
    /// </summary>
    public static class SceneryNotes
    {
        public sealed class Note
        {
            public string Kind;
            public bool Fine;          // small extras of the DETAIL steps, not scenery of its own
            public Transform3D[] At;
            public int[] By;           // for Caller, one for each
        }

        private static readonly Dictionary<ulong, Note> Notes = new Dictionary<ulong, Note>();
        private static readonly Dictionary<(string, string), int> Numbers = new Dictionary<(string, string), int>();
        private static readonly List<string> Callers = new List<string>();

        /// <summary>Forget the last map. Called as a new one starts being built.</summary>
        public static void Clear() => Notes.Clear();

        /// <summary>A short number for a method in a source file, to keep with each thing it places.</summary>
        public static int Number(string file, string method)
        {
            if (Numbers.TryGetValue((file, method), out int n)) return n;
            Callers.Add(Words(file, method));
            return Numbers[(file, method)] = Callers.Count - 1;
        }

        public static string Caller(int number) => number >= 0 && number < Callers.Count ? Callers[number] : "";

        /// <summary>"src/track/coast/CoastTown.cs, AddHouses()", or just the words given when there is no method</summary>
        public static string Words(string file, string method)
        {
            if (method == "") return file; // words already
            file = (file ?? "").Replace('\\', '/');
            int src = file.LastIndexOf("src/", System.StringComparison.Ordinal);
            return $"{(src >= 0 ? file[src..] : file)}, {method}()";
        }

        public static void Add(Node node, string kind, Transform3D[] at, int[] by, bool fine = false)
        {
            Notes[node.GetInstanceId()] = new Note { Kind = kind, At = at, By = by, Fine = fine };
        }

        public static Note Of(Node node) => Notes.GetValueOrDefault(node.GetInstanceId());
    }
}
