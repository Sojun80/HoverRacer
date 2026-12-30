using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HoverRacer
{
    /// <summary>Which line of a track file made the road from this sample on.</summary>
    public struct TrackSource
    {
        public int From, Line;
        public string Section, Text;
    }

    /// <summary>A stretch of plain track with a roof on, by sample index.</summary>
    public struct TrackRoof
    {
        public int From, To;
        public float Height;
    }

    /// <summary>Scenery a track file asks for by name, along one side of a stretch of road or both (Side 0).</summary>
    public struct TrackProp
    {
        public string Name;
        public int From, To, Side;
        public float Out, Every; // metres from the road's edge, and between one and the next
    }

    public partial class TrackPath
    {
        /// <summary>The track file this road came from ("tracks/oval.track"), or null for one laid out in C#.</summary>
        public string File;
        public readonly List<TrackSource> Source = new List<TrackSource>();
        /// <summary>The lines under the steps (width, height, giant...) and the stretch each is about, for the map viewer.</summary>
        public readonly List<(int From, int To, int Line, string Word, string Text)> Details = new List<(int, int, int, string, string)>();
        public readonly List<TrackRoof> Roofs = new List<TrackRoof>();
        public readonly List<TrackProp> Props = new List<TrackProp>();

        /// <summary>The line of the track file that laid sample i. Line 0 if there is no file.</summary>
        public TrackSource SourceAt(int i)
        {
            i = Wrap(i);
            return Source.FindLast(s => s.From <= i);
        }
    }

    /// <summary>
    /// Reads a track from a text file in tracks/, one step per line. The language is explained
    /// in tracks/README.md. Mistakes are listed by line, each with what to do about it, and
    /// then there is no track. This file splits lines into words; TrackFile.Layout.cs lays the road.
    /// </summary>
    public sealed partial class TrackFile
    {
        public const string Extension = ".track";

        public TrackPath Track { get; private set; }
        public readonly List<string> Errors = new List<string>();
        /// <summary>What was worked out for the ? marks, and other things worth knowing.</summary>
        public readonly List<string> Notes = new List<string>();

        /// <summary>One line of the file: its first word and what follows it.</summary>
        private sealed class Entry
        {
            public int Line;
            public string Text, Word;
            public readonly List<string> Rest = new List<string>();
            public readonly Dictionary<string, string> Options = new Dictionary<string, string>();

            public bool Has(string option) => Options.ContainsKey(option);
        }

        /// <summary>A piece of road: a straight, a turn or a jump. Length or Degrees is NaN where the file says ?.</summary>
        private sealed class Step
        {
            public Entry At;
            public float Length, Radius, Degrees; // degrees: right positive
            public bool Turn, Jump;
            public string Section = "";
            public float From, To;                // metres from the start of the road, once it is laid
        }

        /// <summary>The main road or the alternate route, as written.</summary>
        private sealed class Road
        {
            public string Name = "";
            public Entry Head;
            public bool Alternate;
            public readonly List<Step> Steps = new List<Step>();
            public readonly List<(Entry entry, int step)> Extras = new List<(Entry, int)>(); // with the step each belongs to, -1 before the first
            public readonly Dictionary<string, (int first, int last)> Sections = new Dictionary<string, (int, int)>();
            public float Width, Total;
        }

        private readonly Road _main = new Road();
        private Road _alternate;
        private float _walls = 4.0f, _start = float.NaN; // the height of the start line
        private int _checkpoints;
        private bool _raised;
        private bool _forest;    // look forest: the redwoods of Redbark Hollow instead of a plain floor
        private bool _scrap;     // look scrap: the heaps, pits and machines of Rustfall Waste City
        private bool _signs;     // signs before the turns
        private float _flood = float.NegativeInfinity;

        // The options each kind of line takes. * after one means it stands alone, with no value.
        private const string StepOptions = "up down curve bank ease width tunnel* brake* quiet* bowl floor";
        private static readonly Dictionary<string, string> Words = new Dictionary<string, string>
        {
            ["track"] = "", ["walls"] = "", ["checkpoints"] = "", ["banking"] = "", ["look"] = "", ["signs"] = "", ["flood"] = "", ["section"] = "",
            ["alternate"] = "from to width out raised*",
            ["straight"] = StepOptions, ["left"] = StepOptions, ["right"] = StepOptions,
            ["jump"] = "drop kick ramp landing up down runup flight speed bare* width",
            ["tunnel"] = StepOptions + " from to here* high",
            ["width"] = "at over from to", ["height"] = "at curve", ["checkpoint"] = "at",
            ["wall"] = "from to here*", ["mark"] = "at from to here*", ["giant"] = "at left* right* out radius", ["pad"] = "at long wide left right turn",
            ["water"] = "from to wide left right here*", ["sand"] = "from to wide left right here*", ["ice"] = "from to wide left right here*",
            ["scenery"] = "from to left* right* out every here*",
            ["yard"] = "from to left* right* here* wide", ["cliff"] = "from to left* right* here* floor out",
            ["pipe"] = "from to here* round close open narrow", ["cut"] = "from to left* right* width hump", ["bridge"] = "from to here*", ["machine"] = "at from to left* right* here* out",
            ["brand"] = "at left* right* out",
        };

        /// <summary>Reads a whole track. `name` is what to call the file in messages.</summary>
        public static TrackFile Read(string text, string name)
        {
            var file = new TrackFile();
            Road road = file._main;
            string section = "";
            int number = 0;
            foreach (string raw in text.Split('\n'))
            {
                number++;
                Entry e = file.Split(raw, number);
                if (e != null) road = file.Take(e, road, ref section);
            }

            if (file._main.Name == "" && file.Errors.Count == 0) file.Error(1, "the track has no name. Start the file with: track My Track");
            if (file._main.Steps.Count == 0 && file.Errors.Count == 0) file.Error(1, "there is no road yet. Add steps, such as: straight 120");
            if (file.Errors.Count == 0) file.Lay(name);
            if (file.Errors.Count > 0) file.Track = null;
            return file;
        }

        private void Error(int line, string what) => Errors.Add($"line {line}: {what}");

        /// <summary>Splits a line into its first word, plain values and options. Null for an empty line or a wrong one.</summary>
        private Entry Split(string raw, int number)
        {
            int comment = raw.IndexOf('#');
            string text = (comment >= 0 ? raw[..comment] : raw).Trim();
            string[] words = text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return null;
            var e = new Entry { Line = number, Text = text, Word = words[0].ToLowerInvariant() };
            if (!Words.TryGetValue(e.Word, out string takes))
            {
                Error(number, $"\"{words[0]}\" isn't a word this file knows. It has to start with one of: {string.Join(", ", Words.Keys)}.");
                return null;
            }

            string[] options = takes.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int k = 1; k < words.Length; k++)
            {
                string w = words[k].ToLowerInvariant();
                // "left" and "right" after "wall" say which wall, and any name may hold any word.
                bool plain = e.Word is "track" or "section" || (e.Word == "alternate" && k == 1);
                if (!plain && options.Contains(w + "*")) e.Options[w] = "";
                else if (!plain && options.Contains(w))
                {
                    if (k + 1 >= words.Length) { Error(number, $"\"{w}\" needs a value after it."); return null; }
                    e.Options[w] = words[++k];
                }
                else if (e.Word is "left" or "right" && w.Length > 1 && w[0] == 'r' && (char.IsDigit(w[1]) || w[1] == '.')) e.Options["radius"] = w[1..];
                else e.Rest.Add(words[k]);
            }

            int most = e.Word is "track" ? 99 : (e.Word is "wall" or "brand" ? 2 : (e.Word is "giant" or "pad" or "checkpoint" or "water" or "sand" or "ice" or "yard" or "cliff" or "cut" or "bridge" or "pipe" or "signs" ? 0 : 1));
            if (e.Rest.Count > most)
            {
                Error(number, $"\"{e.Rest[most]}\" doesn't belong here. After \"{e.Word}\" you can use: {(takes == "" ? "one value" : takes.Replace("*", "").Replace(" ", ", "))}.");
                return null;
            }

            return e;
        }

        /// <summary>Puts a line where it belongs, and returns the road the next one is about.</summary>
        private Road Take(Entry e, Road road, ref string section)
        {
            switch (e.Word)
            {
                case "track": _main.Name = string.Join(" ", e.Rest); break;
                case "walls": _walls = Value(e, 0.0f, 40.0f, "the height of the walls in metres"); break;
                case "checkpoints": _checkpoints = Mathf.RoundToInt(Value(e, 2.0f, 40.0f, "how many checkpoints, spread evenly")); break;
                case "banking":
                    if (e.Rest.Count == 1 && e.Rest[0] == "raised") _raised = true;
                    else Error(e.Line, "the only other kind of banking is: banking raised");
                    break;
                case "look":
                    if (e.Rest.Count == 1 && e.Rest[0] == "forest") _forest = true;
                    else if (e.Rest.Count == 1 && e.Rest[0] == "scrap") _scrap = _signs = true;
                    else Error(e.Line, "the looks are: look forest, look scrap. Leave the line out for a plain one.");
                    break;
                case "signs": _signs = true; break;
                case "flood": _flood = Value(e, -50.0f, 500.0f, "the height of the water"); break;
                case "section":
                    if (e.Rest.Count != 1 || !e.Rest[0].All(c => char.IsLetterOrDigit(c) || c == '_') || char.IsDigit(e.Rest[0][0]) || e.Rest[0].ToLowerInvariant() is "start" or "end")
                    {
                        Error(e.Line, "a section's name is one word that starts with a letter, such as: section Hairpin");
                    }
                    else if (_main.Sections.ContainsKey(e.Rest[0].ToLowerInvariant()) || (_alternate?.Sections.ContainsKey(e.Rest[0].ToLowerInvariant()) ?? false))
                    {
                        Error(e.Line, $"there is already a section called {e.Rest[0]}. Give this one another name.");
                    }
                    else
                    {
                        section = e.Rest[0];
                        road.Sections[section.ToLowerInvariant()] = (road.Steps.Count, road.Steps.Count - 1);
                    }
                    break;
                case "alternate":
                    if (_alternate != null) { Error(e.Line, "a track can have one alternate route, and this is the second."); break; }
                    if (e.Rest.Count == 0 || !e.Has("from") || !e.Has("to")) { Error(e.Line, "say where it leaves and joins the main road, such as: alternate HighRoad from Fork to Join width 14"); break; }
                    section = "";
                    road = _alternate = new Road { Name = e.Rest[0].Replace('_', ' '), Head = e, Alternate = true };
                    break;
                case "straight" or "left" or "right" or "jump":
                case "tunnel" when !e.Has("from") && !e.Has("to") && !e.Has("here"):
                    AddStep(e, road, section);
                    break;
                default:
                    road.Extras.Add((e, road.Steps.Count - 1));
                    break;
            }

            return road;
        }

        private void AddStep(Entry e, Road road, string section)
        {
            var s = new Step { At = e, Section = section, Turn = e.Word is "left" or "right", Jump = e.Word == "jump" };
            bool unknown = e.Rest.Count == 1 && e.Rest[0] == "?";
            if (s.Turn)
            {
                s.Degrees = unknown ? float.NaN : Value(e, 1.0f, 350.0f, "how many degrees it turns, or ?");
                s.Radius = Option(e, "radius", 0.0f, 12.0f, 1000.0f);
                if (!e.Has("radius")) Error(e.Line, $"how tight is this turn? Add its radius in metres, such as: {e.Word} {(e.Rest.Count > 0 ? e.Rest[0] : "90")} r60");
                if (e.Word == "left") s.Degrees = -s.Degrees;
            }
            else if (s.Jump)
            {
                s.Length = Mathf.Round(Value(e, 6.0f, 150.0f, "how many metres of road are missing") / TrackPath.Step) * TrackPath.Step;
                if (road.Alternate) Error(e.Line, "a jump can only be on the main road.");
            }
            else s.Length = unknown && e.Word == "straight" ? float.NaN : Value(e, 1.0f, 3000.0f, "its length in metres");

            if (!s.Turn && e.Has("bank")) Error(e.Line, "only a turn can be banked.");
            if (e.Has("up") && e.Has("down")) Error(e.Line, "use either up or down, not both.");
            road.Steps.Add(s);
            if (section != "") road.Sections[section.ToLowerInvariant()] = (road.Sections[section.ToLowerInvariant()].first, road.Steps.Count - 1);
        }

        /// <summary>The number right after the first word.</summary>
        private float Value(Entry e, float least, float most, string what)
        {
            if (e.Rest.Count == 0) { Error(e.Line, $"\"{e.Word}\" needs {what} after it."); return least; }
            return Number(e, e.Rest[^1], e.Word, least, most);
        }

        private float Option(Entry e, string option, float otherwise, float least = -1000.0f, float most = 1000.0f)
        {
            return e.Options.TryGetValue(option, out string text) ? Number(e, text, option, least, most) : otherwise;
        }

        private float Number(Entry e, string text, string what, float least, float most)
        {
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) || !float.IsFinite(v))
            {
                Error(e.Line, $"\"{text}\" after \"{what}\" should be a number.");
                return least;
            }

            if (v < least || v > most) Error(e.Line, FormattableString.Invariant($"{what} is {v:0.##}, and has to be from {least:0.##} to {most:0.##}."));
            return v;
        }

        /// <summary>
        /// A place on a road, in metres from its start. A plain number counts from the start of the step the
        /// line belongs to, "end-20" from that step's end, "50%" is half way along it, and "Hairpin+10" or
        /// "Hairpin.end-10" count from the ends of a section.
        /// </summary>
        private float Place(Entry e, string text, Road road, int step)
        {
            float from = step >= 0 ? Start(road.Steps[step]) : 0.0f, to = step >= 0 ? End(road.Steps[step]) : 0.0f;
            int percent = text.IndexOf('%');
            if (percent > 0) return Mathf.Lerp(from, to, Number(e, text[..percent], "%", -100.0f, 200.0f) / 100.0f) + (percent + 1 < text.Length ? Number(e, text[(percent + 1)..], text, -5000.0f, 5000.0f) : 0.0f);
            if (char.IsDigit(text[0]) || text[0] is '-' or '+' or '.') return from + Number(e, text, "a place", -5000.0f, 5000.0f);
            int sign = text.IndexOfAny(new[] { '+', '-' });
            string name = (sign < 0 ? text : text[..sign]).ToLowerInvariant();
            float extra = sign < 0 ? 0.0f : Number(e, text[sign..], text, -5000.0f, 5000.0f);
            if (name == "start") return from + extra;
            if (name == "end") return to + extra;
            bool end = name.EndsWith(".end");
            if (end) name = name[..^4];
            if (!road.Sections.TryGetValue(name, out var s) || s.last < s.first)
            {
                Error(e.Line, $"there is no section called \"{name}\" with road in it{(road.Alternate ? " on the alternate route" : "")}. There {(road.Sections.Count == 0 ? "are none yet" : "is: " + string.Join(", ", road.Sections.Keys))}.");
                return 0.0f;
            }

            return (end ? End(road.Steps[s.last]) : Start(road.Steps[s.first])) + extra;
        }

        // A jump starts and ends at a whole sample, where the road really stops and goes on.
        private static float Start(Step s) => s.Jump ? Sample(s.From) * TrackPath.Step : s.From;
        private static float End(Step s) => s.Jump ? Start(s) + s.Length : s.To;
    }
}
