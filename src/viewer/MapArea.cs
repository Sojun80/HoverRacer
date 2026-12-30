using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HoverRacer
{
    /// <summary>
    /// An area picked in the map viewer: the spots of road and ground in it and the things that stand there,
    /// and how to say it all in about 15 lines that an AI can find its way from.
    /// </summary>
    public sealed class MapArea
    {
        public readonly List<Vector3> Spots = new List<Vector3>(); // where the ground, the road or a wall was seen
        public readonly List<MapItem> Items = new List<MapItem>();
        public bool Single;     // one thing or one spot, picked with a click
        public string Picture = "";

        private const float Beside = 150.0f; // metres from the road that still count as beside it
        private static string F(FormattableString s) => FormattableString.Invariant(s);

        public bool Empty => Spots.Count == 0 && Items.Count == 0;

        /// <summary>A stretch of one of the two roads that the area lies along.</summary>
        private sealed class Stretch
        {
            public TrackPath Road;
            public string Route;
            public int From, To, Points;                       // samples; To may run past the end of a lap
            public float Left = float.MaxValue, Right = float.MinValue; // metres right of the middle
        }

        private Aabb Bounds()
        {
            bool any = false;
            var box = new Aabb();
            void Take(Vector3 p) { box = any ? box.Expand(p) : new Aabb(p, Vector3.Zero); any = true; }
            foreach (Vector3 p in Spots) Take(p);
            foreach (MapItem i in Items.Where(i => !i.Merged && !i.Fine)) { Take(i.Box.Position); Take(i.Box.End); }
            if (!any) foreach (MapItem i in Items) { Take(i.Merged ? i.Middle : i.Box.Position); }
            return box;
        }

        private List<Stretch> Along(TrackPath track)
        {
            var found = new List<Stretch>();
            if (track == null) return found;
            var points = new List<Vector3>(Spots);
            points.AddRange(Items.Where(i => !i.Merged).Select(i => i.Foot));
            if (points.Count > 1200) points = points.Where((_, k) => k % (points.Count / 1000 + 1) == 0).ToList();
            var at = new Dictionary<TrackPath, List<(int i, float right)>>();
            foreach (Vector3 p in points)
            {
                TrackPath best = null;
                int near = 0;
                float distance = Beside;
                foreach (TrackPath road in track.Branch != null ? new[] { track, track.Branch } : new[] { track })
                {
                    for (int i = 0; i < road.Count; i++)
                    {
                        // Height counts double, so a road overhead isn't taken for the one below it.
                        Vector3 d = p - road.Points[i];
                        float far = new Vector3(d.X, d.Y * 2.0f, d.Z).Length() - road.HalfWidth(i);
                        if (far < distance - 0.01f) (best, near, distance) = (road, i, far);
                    }
                }

                if (best == null) continue;
                if (!at.TryGetValue(best, out var list)) at[best] = list = new List<(int, float)>();
                list.Add((near, (p - best.Points[near]).Dot(CoastKit.Flat(best.Rights[near]))));
            }

            foreach (var (road, list) in at)
            {
                list.Sort((a, b) => a.i.CompareTo(b.i));
                const int apart = 25; // samples without a point end a stretch
                var own = new List<Stretch>();
                foreach ((int i, float right) in list)
                {
                    if (own.Count == 0 || i - own[^1].To > apart) own.Add(new Stretch { Road = road, Route = road == track ? "main route" : $"alternate route ({road.Name})", From = i });
                    Stretch s = own[^1];
                    s.To = i;
                    s.Points++;
                    s.Left = Mathf.Min(s.Left, right);
                    s.Right = Mathf.Max(s.Right, right);
                }

                // Across the start line it is one stretch.
                if (!road.Open && own.Count > 1 && own[0].From + road.Count - own[^1].To <= apart)
                {
                    Stretch a = own[^1], b = own[0];
                    (a.To, a.Points, a.Left, a.Right) = (b.To + road.Count, a.Points + b.Points, Mathf.Min(a.Left, b.Left), Mathf.Max(a.Right, b.Right));
                    own.RemoveAt(0);
                }

                found.AddRange(own);
            }

            return found.Where(s => s.Points * 12 >= points.Count).OrderByDescending(s => s.Points).Take(3).ToList();
        }

        /// <summary>The text for the clipboard.</summary>
        public string Words(TrackPath track, int mode, Vector3 eye, Vector3 looking)
        {
            var s = new StringBuilder();
            string map = track?.Name ?? "Test space";
            Aabb box = Bounds();
            Vector3 mid = box.GetCenter();
            s.AppendLine($"Hover Racer, {(Single ? "one spot" : "an area")} picked in the map viewer");
            s.AppendLine($"Map: {map} (mode={mode}), build {BuildInfo.Number}");
            List<Stretch> along = Along(track);
            if (along.Count == 0) s.AppendLine("Where: not near any road");
            for (int k = 0; k < along.Count; k++) s.AppendLine((k == 0 ? "Where: " : "  and: ") + Place(along[k]));
            s.AppendLine(F($"Middle: x {mid.X:0.0} y {mid.Y:0.0} z {mid.Z:0.0}. Size: {box.Size.X:0} m east-west, {box.Size.Z:0} m north-south, {box.Size.Y:0} m high"));
            if (along.Count > 0) s.AppendLine("Road there: " + Road(along[0]));
            string on = along.Count > 0 ? On(along[0], track) : "";
            if (on != "") s.AppendLine("On that stretch: " + on);

            List<MapItem> main = Items.Where(i => !i.Fine).ToList(), fine = Items.Where(i => i.Fine).ToList();
            s.AppendLine("Scenery: " + (main.Count > 0 ? Group(main, 12) : "none"));
            if (fine.Count > 0) s.AppendLine("Small extras: " + Group(fine, 6));
            foreach (string line in Sources(along, track, main.Concat(main.Count > 0 ? Enumerable.Empty<MapItem>() : fine).ToList())) s.AppendLine(line);
            if (Picture != "") s.AppendLine($"Picture: {Picture} in the marks folder");
            else s.AppendLine(F($"Seen from: x {eye.X:0} y {eye.Y:0} z {eye.Z:0}, looking {Compass(looking)}"));
            s.Append("Suggestion: ");
            return s.ToString().Replace("\r", "");
        }

        private static string Compass(Vector3 d)
        {
            if (d.Y < -0.97f) return "straight down";
            string[] ways = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };
            return ways[Mathf.PosMod(Mathf.RoundToInt(Mathf.Atan2(d.X, -d.Z) / (Mathf.Pi / 4.0f)), 8)] + (d.Y < -0.3f ? " and down" : "");
        }

        private static string Place(Stretch a)
        {
            float half = a.Road.HalfWidth((a.From + a.To) / 2);
            string Side(float right) => Mathf.Abs(right) < 1.0f ? "the middle" : F($"{Mathf.Abs(right):0} m {(right < 0 ? "left" : "right")}");
            string across = a.Left > half ? F($"right of the road, {a.Left - half:0} to {a.Right - half:0} m past its edge")
                : a.Right < -half ? F($"left of the road, {-a.Right - half:0} to {-a.Left - half:0} m past its edge")
                : a.Right - a.Left < 3.0f ? $"on the road, at {Side((a.Left + a.Right) * 0.5f)}"
                : F($"from {Side(a.Left)} to {Side(a.Right)} of the middle line (the road's edges are at {half:0} m)").Replace("the middle of the middle line", "the middle line");
            int to = a.To % a.Road.Count;
            string metres = a.From == a.To ? F($"at {a.From * 2} m") : F($"{a.From * 2} to {to * 2} m{(a.To >= a.Road.Count ? ", across the start line" : "")}");
            across = System.Text.RegularExpressions.Regex.Replace(across, @"(\d+) to \1 m", "$1 m");
            return F($"{a.Route}, {metres} ({(a.From == a.To ? $"sample {to}" : $"samples {a.From} to {to}")}), {across}");
        }

        private static string Road(Stretch a)
        {
            TrackPath r = a.Road;
            int from = a.From, to = Mathf.Max(a.To, a.From + 1);
            if (to - from < 6) { from -= 3; to += 3; } // too short to say anything about by itself
            if (r.Open) { from = Mathf.Max(from, 0); to = Mathf.Min(to, r.Count - 1); }
            Vector2 Flat(int i) { Vector3 t = r.Tangents[r.Wrap(i)]; return new Vector2(t.X, t.Z).Normalized(); }
            float tight = 0.0f;
            var bends = new List<float>(); // degrees, one for each way it turns in a row
            for (int i = from; i < to; i++)
            {
                float turn = Mathf.RadToDeg(Flat(i).AngleTo(Flat(i + 1)));
                if (Mathf.Abs(turn) > 0.02f)
                {
                    if (bends.Count > 0 && bends[^1] * turn > 0.0f) bends[^1] += turn;
                    else bends.Add(turn);
                }

                float bend = Flat(i - 2).AngleTo(Flat(i + 2)) / 8.0f;
                if (Mathf.Abs(bend) > Mathf.Abs(tight)) tight = bend;
            }

            string Range(Func<int, float> value, string unit)
            {
                float low = Enumerable.Range(from, to - from + 1).Min(i => value(r.Wrap(i))), high = Enumerable.Range(from, to - from + 1).Max(i => value(r.Wrap(i)));
                return high - low < 0.75f ? F($"{(low + high) * 0.5f:0.#}{unit}") : F($"{low:0.#} to {high:0.#}{unit}");
            }

            string Wall(string side, List<float> walls)
            {
                List<float> w = Enumerable.Range(from, to - from + 1).Select(i => Mathf.Max(walls[r.Wrap(i)], 0.0f)).ToList();
                return w.Max() <= 0.0f ? $"{side} edge open" : (w.Min() <= 0.0f ? F($"{side} wall {w.Max():0.#} m, open in places") : $"{side} wall {Range(i => walls[i], " m")}");
            }

            bends.RemoveAll(d => Mathf.Abs(d) < 3.0f);
            string shape = Mathf.Abs(tight) < 1.0f / 600.0f || bends.Count == 0 ? "straight" : F($"bends {string.Join(", then ", bends.Take(5).Select(d => F($"{Mathf.Abs(d):0} degrees {(d > 0 ? "right" : "left")}")))} (tightest {1.0f / Mathf.Abs(tight):0} m radius)");
            float y0 = r.Point(from).Y, y1 = r.Point(to).Y, slope = (y1 - y0) / ((to - from) * TrackPath.Step) * 100.0f;
            string climb = Mathf.Abs(slope) < 0.5f ? F($"level at y {y0:0.0}") : F($"{(slope > 0 ? "climbs" : "falls")} {Mathf.Abs(slope):0}% from y {y0:0.0} to {y1:0.0}");
            float lean = Enumerable.Range(from, to - from + 1).Select(i => r.Banks[r.Wrap(i)]).MaxBy(Mathf.Abs);
            string bank = Mathf.Abs(lean) < 0.01f ? "not banked" : F($"banked up to {Mathf.Abs(Mathf.RadToDeg(lean)):0} degrees, {(lean > 0 ? "left" : "right")} side low");
            return $"{shape}, {climb}, {Range(i => r.HalfWidth(i) * 2.0f, " m")} wide, {bank}, {Wall("left", r.LeftWalls)}, {Wall("right", r.RightWalls)}";
        }

        /// <summary>What belongs to the road itself on that stretch, and the named places it is part of.</summary>
        private static string On(Stretch a, TrackPath track)
        {
            TrackPath r = a.Road;
            var found = new List<string>();
            bool Meets(int from, int to)
            {
                if (to < from) to += r.Count;
                return new[] { -r.Count, 0, r.Count }.Any(by => from + by <= a.To && to + by >= a.From);
            }

            if (r == track)
            {
                for (int c = 0; c < r.Checkpoints.Length; c++) if (Meets(r.Checkpoints[c], r.Checkpoints[c])) found.Add(c == 0 ? "the start line" : F($"checkpoint {c} at {r.Checkpoints[c] * 2} m"));
                foreach (TrackLedge l in r.Ledges) if (Meets(l.Lip, l.Land)) found.Add(F($"a jump: lip at {l.Lip * 2} m, landing at {l.Land * 2} m, needs {l.ClearSpeed} km/h"));
                if (r.Branch != null && Meets(r.BranchFrom, r.SplitMain)) found.Add(F($"the fork at {r.BranchFrom * 2} m"));
                if (r.Branch != null && Meets(r.MeetMain, r.BranchTo)) found.Add(F($"where the routes meet, at {r.BranchTo * 2} m"));
            }

            foreach (BoostPad p in r.Pads) if (Meets(p.From, p.From + p.Length)) found.Add(F($"a boost pad at {p.From * 2} m, {Mathf.Abs(p.Centre):0.#} m {(p.Centre < 0 ? "left" : "right")} of the middle"));
            foreach (RoadPatch p in r.Patches) if (Meets(p.From, p.To)) found.Add(F($"{(p.Water ? "water" : (p.Ice ? "ice" : "sand"))} on the road, {p.From * 2} to {p.To * 2} m"));
            foreach (TrackRoof f in r.Roofs) if (Meets(f.From, f.To)) found.Add(F($"a tunnel, {f.From * 2} to {f.To * 2} m"));
            foreach (CoastPlace p in r.Places) if (Meets(p.From, p.To)) found.Add(F($"{p.Kind}{(p.Name != "" ? $" \"{p.Name}\"" : "")}, {p.From * 2} to {p.To * 2} m"));
            foreach (CityFeature f in r.Features) if (Meets(f.From, f.To)) found.Add(F($"{f.Kind}{(f.Name != "" ? $" \"{f.Name}\"" : "")}, {f.From * 2} to {f.To * 2} m"));
            return string.Join("; ", found.Take(8));
        }

        private static string Group(List<MapItem> items, int most)
        {
            var kinds = items.GroupBy(i => (i.Kind, i.Merged)).OrderByDescending(g => g.Key.Merged ? 0 : g.Count()).ToList();
            string all = string.Join(", ", kinds.Take(most).Select(g => g.Key.Merged ? $"part of {g.Key.Kind}" : $"{g.Count()} {g.Key.Kind}"));
            return all + (kinds.Count > most ? $", and {kinds.Count - most} more kinds" : "");
        }

        /// <summary>The width, height, giant and other lines that act on a stretch. A width or height is also set by the lines before and after it.</summary>
        private static string Shaped(Stretch a)
        {
            int n = a.Road.Count;
            var lines = new SortedDictionary<int, string>();
            foreach (var d in a.Road.Details)
            {
                int slack = d.Word == "giant" ? 6 : 1; // beside a bend the nearest sample is a little off
                if (new[] { -n, 0, n }.Any(by => d.From + by - slack <= a.To && d.To + by + slack >= a.From)) lines[d.Line] = d.Text;
            }

            foreach (string word in new[] { "width", "height" })
            {
                var all = a.Road.Details.Where(d => d.Word == word).ToList();
                if (all.Any(d => d.To <= a.From)) { var d = all.Where(q => q.To <= a.From).MaxBy(q => q.To); lines[d.Line] = d.Text; }
                if (word == "height" && all.Any(d => d.From >= a.To)) { var d = all.Where(q => q.From >= a.To).MinBy(q => q.From); lines[d.Line] = d.Text; }
            }

            return string.Join("; ", lines.Take(10).Select(l => $"line {l.Key}: {l.Value}")) + (lines.Count > 10 ? $"; and {lines.Count - 10} more" : "");
        }

        /// <summary>Where to change it: the lines of the track file or the C# method, for the road and for the scenery.</summary>
        private static IEnumerable<string> Sources(List<Stretch> along, TrackPath track, List<MapItem> items)
        {
            foreach (Stretch a in along.Take(2))
            {
                if (track.File == null) { yield return $"{(a.Road == track ? "Main" : "Alternate")} road laid by: {a.Road.MadeBy}"; continue; }
                var lines = new List<TrackSource>();
                for (int i = a.From; i <= a.To; i++)
                {
                    TrackSource s = a.Road.SourceAt(i);
                    if (lines.Count == 0 || lines[^1].Line != s.Line) lines.Add(s);
                }

                string Say(TrackSource s)
                {
                    // Places in the file count from the start of a step, so say how far into it the area lies.
                    int k = a.Road.Source.FindIndex(q => q.Line == s.Line), end = k + 1 < a.Road.Source.Count ? a.Road.Source[k + 1].From : a.Road.Count, from = Mathf.PosMod(a.From, a.Road.Count), to = Mathf.PosMod(a.To, a.Road.Count);
                    int first = from >= s.From && from < end ? from - s.From : 0, last = to >= s.From && to < end ? to - s.From : end - s.From;
                    return $"line {s.Line} ({(s.Section != "" ? $"section {s.Section}, " : "")}{(first == last ? $"at {first * 2}" : $"{first * 2} to {last * 2}")} of its {(end - s.From) * 2} m): {s.Text}";
                }

                yield return $"Road laid by: {track.File}, {string.Join("; ", lines.Take(4).Select(Say))}{(lines.Count > 4 ? $"; and on to line {lines[^1].Line}" : "")}";
                string shaped = Shaped(a);
                if (shaped != "") yield return "Also there, in the same file: " + shaped;
            }

            string folder = track == null ? "src/Main.cs" : (track.Coast ? "src/track/coast/" : (track.Snow ? "src/track/snow/" : (track.Forest ? "src/track/forest/" : track.Scrap ? "src/track/scrap/" : (track.NightCity ? "src/track/City*.cs" : "src/track/"))));
            var made = items.GroupBy(i => i.By != "" ? i.By : $"look for the name in {folder}")
                .Select(g => (by: g.Key, kinds: g.Select(i => i.Kind).Distinct().ToList(), count: g.Count())).OrderByDescending(g => g.count).ToList();
            foreach (var g in made.Take(5)) yield return $"{string.Join(", ", g.kinds.Take(5))}{(g.kinds.Count > 5 ? "..." : "")} made by: {g.by}";
        }
    }
}
