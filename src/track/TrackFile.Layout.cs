using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HoverRacer
{
    /// <summary>The second half of reading a track file: works out the ? marks and lays the road with TrackPathBuilder.</summary>
    public sealed partial class TrackFile
    {
        private const float WidthEase = 40.0f, BankEase = 25.0f, HeightCurve = 60.0f, Ramp = 60.0f, Kick = 14.0f;
        private const float Gravity = 25.0f;     // the usual car's, in craft.cfg
        private const float TopSpeed = 83.0f;    // m/s, for how far a fast car flies
        private const float Closed = 1.0f;       // metres: a gap in the loop smaller than this is no gap
        private const float RoofHeight = 9.0f;
        private float _startCurve = -1.0f;       // metres the road is rounded over at the start line, or -1 to suit

        private void Lay(string name)
        {
            TrackPathBuilder b = Shape(_main, Vector2.Zero, 0.0f, Vector2.Zero, 0.0f);
            if (Errors.Count > 0) return;
            _main.Width = WidthAtStart(_main, 22.0f);
            TrackPath path = Finish(_main, b, null, _main.Name);
            if (Errors.Count > 0) return;
            path.File = name;
            if (_alternate != null) LayAlternate(path, b);
            if (_forest && Errors.Count == 0) CheckForest(path);
            Track = path;
        }

        /// <summary>Lays the steps on flat ground, with the ? marks worked out so that the road ends at `target`, pointing `endHeading`.</summary>
        private TrackPathBuilder Shape(Road road, Vector2 start, float heading, Vector2 target, float endHeading)
        {
            string goal = road.Alternate ? "the main road" : "the start line";
            var turns = road.Steps.Where(s => s.Turn && float.IsNaN(s.Degrees)).ToList();
            float turned = road.Steps.Where(s => s.Turn && !float.IsNaN(s.Degrees)).Sum(s => s.Degrees);
            float missing = Mathf.PosMod(endHeading - heading - turned + 180.0f, 360.0f) - 180.0f;
            if (turns.Count > 1) { Error(turns[1].At.Line, "only one turn can have ? for its degrees. Give this one a number."); return null; }
            if (turns.Count == 1)
            {
                int side = turns[0].At.Word == "left" ? -1 : 1;
                turns[0].Degrees = side * Mathf.PosMod(missing * side, 360.0f);
                Notes.Add(FormattableString.Invariant($"line {turns[0].At.Line}: ? is {Mathf.Abs(turns[0].Degrees):0.0} degrees"));
                if (Mathf.Abs(turns[0].Degrees) is < 1.0f or > 330.0f) Error(turns[0].At.Line, FormattableString.Invariant($"this turn would have to be {Mathf.Abs(turns[0].Degrees):0} degrees to {turns[0].At.Word}. Change the other turns, or turn it the other way."));
            }
            else if (Mathf.Abs(missing) > 0.5f)
            {
                Step last = road.Steps.FindLast(s => s.Turn) ?? road.Steps[^1];
                Error(last.At.Line, FormattableString.Invariant($"the road reaches {goal} pointing {Mathf.Abs(missing):0.#} degrees wrong. Turn {Mathf.Abs(missing):0.#} more to the {(missing > 0 ? "right" : "left")}, or write ? for the degrees of one turn."));
            }

            if (Errors.Count > 0) return null;
            TrackPathBuilder Build(Func<Step, float> length)
            {
                var b = new TrackPathBuilder(start, heading) { SmoothKeys = !_raised, BankAboutCentre = !_raised, Open = road.Alternate };
                foreach (Step s in road.Steps)
                {
                    s.From = b.Distance;
                    if (s.Turn) b.Arc(s.Radius, s.Degrees);
                    else b.Straight(length(s));
                    s.To = b.Distance;
                }

                return b;
            }

            // Ends off the target with these two straights changed by how much.
            List<Step> open = road.Steps.Where(s => float.IsNaN(s.Length)).ToList();
            if (open.Count > 2) { Error(open[2].At.Line, "only two straights can have ?. Give this one a length."); return null; }
            Vector2 Along(Step s)
            {
                float h = heading;
                foreach (Step t in road.Steps) { if (t == s) break; h += t.Degrees; }
                return new Vector2(Mathf.Sin(Mathf.DegToRad(h)), -Mathf.Cos(Mathf.DegToRad(h)));
            }

            const float guess = 100.0f;
            Vector2 off = target - Build(s => float.IsNaN(s.Length) ? guess : s.Length).Position;
            bool Solve(Step one, Step two, out float a, out float b)
            {
                Vector2 da = Along(one), db = Along(two);
                float det = da.Cross(db);
                (a, b) = (off.Cross(db) / det, da.Cross(off) / det);
                return Mathf.Abs(det) > 0.05f;
            }

            string Best(Step fixedOne)
            {
                // The two straights that close it with the smallest change.
                (float cost, string say) best = (float.MaxValue, "Add straights and turns that lead back there.");
                List<Step> straights = road.Steps.Where(s => !s.Turn && !s.Jump).ToList();
                foreach (Step p in straights)
                {
                    // One alone will do if the road is only too long or too short.
                    float only = Along(p).Dot(off), was = float.IsNaN(p.Length) ? guess : p.Length;
                    if (fixedOne == null && Mathf.Abs(Along(p).Cross(off)) < Closed && was + only >= 10.0f && Mathf.Abs(only) < best.cost) best = (Mathf.Abs(only), FormattableString.Invariant($"It closes with line {p.At.Line} at {was + only:0.0} m."));
                    foreach (Step q in straights)
                    {
                        if (p.At.Line >= q.At.Line || (fixedOne != null && p != fixedOne && q != fixedOne) || !Solve(p, q, out float a, out float b)) continue;
                        float x = (float.IsNaN(p.Length) ? guess : p.Length) + a, y = (float.IsNaN(q.Length) ? guess : q.Length) + b, cost = Mathf.Abs(a) + Mathf.Abs(b);
                        if (x < 10.0f || y < 10.0f || cost >= best.cost) continue;
                        best = (cost, FormattableString.Invariant($"It closes with line {p.At.Line} at {x:0.0} m and line {q.At.Line} at {y:0.0} m, or write ? for the length of both."));
                    }
                }

                return best.say;
            }

            if (open.Count == 2)
            {
                if (!Solve(open[0], open[1], out _, out _)) { Error(open[1].At.Line, $"this straight points the same way as the ? on line {open[0].At.Line}, so together they can't lead back to {goal}. Give one a length and put the ? on a straight that points another way."); return null; }
                // The same way the tracks in C# do it, so that a track moved from there comes out the same to the millimetre.
                Vector2 lengths = TrackPathBuilder.SolveLengths((x, y) => Build(s => s == open[0] ? x : (s == open[1] ? y : s.Length)).Position, target);
                (open[0].Length, open[1].Length) = (lengths.X, lengths.Y);
                foreach (Step s in open)
                {
                    if (s.Length < 1.0f) Error(s.At.Line, FormattableString.Invariant($"this ? would have to be {s.Length:0} m long to lead back to {goal}. Make another straight that points the same way {1.0f - s.Length:0} m shorter, or one that points the opposite way that much longer."));
                    else Notes.Add(FormattableString.Invariant($"line {s.At.Line}: ? is {s.Length:0.0} m"));
                }

                if (Errors.Count > 0) return null;
            }
            else if (open.Count == 1)
            {
                Vector2 along = Along(open[0]);
                float miss = Mathf.Abs(off.Cross(along));
                if (miss > Closed) { Error(open[0].At.Line, FormattableString.Invariant($"with one ? the road still passes {miss:0.0} m beside {goal}. {Best(open[0])}")); return null; }
                open[0].Length = guess + off.Dot(along);
                if (open[0].Length < 1.0f) { Error(open[0].At.Line, FormattableString.Invariant($"this ? would have to be {open[0].Length:0} m long. Make the other straights that point this way shorter.")); return null; }
                Notes.Add(FormattableString.Invariant($"line {open[0].At.Line}: ? is {open[0].Length:0.0} m"));
            }
            else if (off.Length() > Closed)
            {
                var ahead = new Vector2(Mathf.Sin(Mathf.DegToRad(endHeading)), -Mathf.Cos(Mathf.DegToRad(endHeading)));
                float along = -off.Dot(ahead), side = ahead.Cross(-off);
                Error(road.Steps[^1].At.Line, FormattableString.Invariant($"the road ends {off.Length():0.0} m from {goal}: {Mathf.Abs(along):0.0} m {(along > 0 ? "past" : "short of")} it and {Mathf.Abs(side):0.0} m to its {(side > 0 ? "right" : "left")}. {Best(null)}"));
                return null;
            }

            TrackPathBuilder done = Build(s => s.Length);
            road.Total = road.Steps[^1].To;
            return done;
        }

        private float WidthAtStart(Road road, float otherwise)
        {
            foreach ((Entry e, int step) in road.Extras)
            {
                if (e.Word == "width" && step < 0 && !e.Has("at")) return Value(e, 8.0f, 60.0f, "the width of the road in metres");
            }

            return otherwise;
        }

        /// <summary>Gives a road its heights, widths, banking and walls, builds it, and adds what lies on it.</summary>
        private TrackPath Finish(Road road, TrackPathBuilder b, (float start, float end)? heights, string name)
        {
            float total = road.Total;
            float Here(int step) => step >= 0 ? End(road.Steps[step]) : 0.0f;
            float At(Entry e, int step) => e.Has("at") ? Place(e, e.Options["at"], road, step) : Here(step);
            (float from, float to) Range(Entry e, int step) => (
                e.Has("from") ? Place(e, e.Options["from"], road, step) : (step >= 0 ? road.Steps[step].From : 0.0f),
                e.Has("to") ? Place(e, e.Options["to"], road, step) : Here(step));

            foreach ((Entry e, int step) in road.Extras)
            {
                if (e.Word != "height" || step >= 0 || e.Has("at")) continue;
                float high = Value(e, -50.0f, 500.0f, "a height in metres");
                if (heights == null) (_start, _startCurve) = (high, Option(e, "curve", -1.0f, 0.0f, 400.0f));
                else heights = (high, heights.Value.end); // the alternate route's own height where it leaves
            }

            // High enough for the low edge of a banked turn to stay out of the ground.
            if (float.IsNaN(_start)) _start = _raised ? 0.0f : 4.0f;
            Heights(road, b, heights, At);
            Widths(road, b, At);
            Banks(road, b);
            Bowls(road, b);
            Pipes(road, b, Range);

            // Walls: the usual ones all round, then each line's in turn. What runs over the line carries on after it.
            void Wall(float from, float to, int side, float h)
            {
                if (!road.Alternate && from < 0.0f) { Wall(from + total, total + 1.0f, side, h); from = 0.0f; }
                if (!road.Alternate && to > total + 1.0f) { Wall(0.0f, to - total, side, h); to = total + 1.0f; }
                if (to < from) return;
                if (side <= 0) b.SideWall(from, to, -1, h);
                if (side >= 0) b.SideWall(from, to, 1, h);
            }

            Wall(0.0f, total + 1.0f, 0, _walls);
            var roofs = new List<TrackRoof>();
            void Roof(float from, float to, float high)
            {
                Wall(from, to, 0, high);
                roofs.Add(new TrackRoof { From = Sample(from), To = Sample(to), Height = high });
            }

            for (int k = 0; k <= road.Steps.Count; k++)
            {
                foreach ((Entry e, int step) in road.Extras.Where(x => x.step == k - 1))
                {
                    if (e.Word == "wall")
                    {
                        if (e.Rest.Count == 0) { Error(e.Line, "say how high, such as: wall 8, or: wall left 0"); continue; }
                        int side = e.Rest.Count == 1 ? 0 : (e.Rest[0] == "left" ? -1 : (e.Rest[0] == "right" ? 1 : 9));
                        if (side == 9) Error(e.Line, "a wall is on the left or on the right, such as: wall left 0");
                        (float from, float to) = Range(e, step);
                        bool on = !e.Has("from") && !e.Has("to") && !e.Has("here"); // from here to the end of the lap
                        Wall(on ? Here(step) : from, on || (e.Has("from") && !e.Has("to")) ? total + 1.0f : to, side, Value(e, 0.0f, 60.0f, "a height"));
                    }
                    else if (e.Word == "tunnel")
                    {
                        (float from, float to) = Range(e, step);
                        Roof(from, to, Option(e, "high", RoofHeight, 5.0f, 40.0f));
                    }
                }

                if (k < road.Steps.Count && (road.Steps[k].At.Word == "tunnel" || road.Steps[k].At.Has("tunnel"))) Roof(road.Steps[k].From, road.Steps[k].To, Option(road.Steps[k].At, "high", RoofHeight, 5.0f, 40.0f));
            }

            foreach (Step s in road.Steps.Where(s => s.Jump))
            {
                float lip = Sample(s.From) * TrackPath.Step;
                float runUp = s.At.Has("runup") ? Place(s.At, s.At.Options["runup"], road, road.Steps.IndexOf(s)) : Mathf.Max(lip - 120.0f, 0.0f);
                if (runUp < 0.0f || runUp > lip - 10.0f) Error(s.At.Line, "runup is where a car that missed the jump is put back, and has to be at least 10 m before it.");
                b.Ledge(lip, lip + s.Length, Option(s.At, "flight", 0.0f, 20.0f, 400.0f), runUp, Mathf.RoundToInt(Option(s.At, "speed", 0.0f, 30.0f, 400.0f)));
            }

            if (Errors.Count > 0) return null;
            int even = _checkpoints > 0 ? _checkpoints : Mathf.Max(4, Mathf.RoundToInt(total / 250.0f));
            TrackPath path = b.Build(name, road.Width, 0.0f, road.Alternate ? 1 : even);
            path.Roofs.AddRange(roofs);
            foreach (Step s in road.Steps)
            {
                path.Source.Add(new TrackSource { From = Sample(s.From), Line = s.At.Line, Section = s.Section, Text = s.At.Text });
                if (!s.Turn || s.At.Has("quiet") || Mathf.Abs(s.Degrees) < 30.0f) continue;
                path.Corners.Add(new TrackCorner { From = Sample(s.From), To = Sample(s.To), Direction = s.Degrees > 0 ? 1 : -1, Braking = s.At.Has("brake") });
                if (s.At.Has("brake")) path.BrakeBoards.Add(Sample(s.From));
            }

            path.Forest = _forest;
            path.Scrap = _scrap;
            path.Signs = _signs;
            path.OffRoad = (_forest || _scrap) && !road.Alternate;
            if (_scrap && !road.Alternate) path.OutOfPlay = p => false; // no fence line, but the same quick help for a car that is lost off the road
            if (!road.Alternate) path.WaterLevel = _flood;
            foreach (TrackLedge l in path.Ledges) (path.Woods.Lip, path.Woods.Land) = (l.Lip, l.Land); // the forest cuts its gully there
            Jumps(road, path);
            var checkpoints = new List<int> { 0 };
            foreach ((Entry e, int step) in road.Extras)
            {
                float right = e.Word is "scenery" or "giant" or "yard" or "cliff" or "cut" or "machine" or "brand" ? 0.0f : Option(e, "right", 0.0f) - Option(e, "left", 0.0f);
                (float from, float to) = Range(e, step);
                if (e.Has("at") || (!e.Has("from") && !e.Has("here") && e.Word is "width" or "height" or "pad" or "checkpoint")) from = to = At(e, step);
                path.Details.Add((Sample(from), Sample(to + (e.Word == "width" ? Option(e, "over", e.Has("from") ? 0.0f : WidthEase) : 0.0f)), e.Line, e.Word, e.Text));
                switch (e.Word)
                {
                    case "checkpoint":
                        if (road.Alternate) Error(e.Line, "checkpoints go on the main road. The alternate route passes the ones level with it.");
                        int at = Sample(At(e, step));
                        if (at <= 0 || at >= path.Count) Error(e.Line, "this checkpoint isn't between the start and the end of the lap. (The start line is one by itself.)");
                        checkpoints.Add(at);
                        break;
                    case "pad":
                        path.Pads.Add(new BoostPad { From = Sample(At(e, step)), Length = Sample(Option(e, "long", 16.0f, 4.0f, 80.0f)), Centre = PadAcross(e, path, Sample(At(e, step)), right), Width = Option(e, "wide", 3.8f, 1.0f, 40.0f) });
                        break;
                    case "water" or "sand" or "ice":
                        path.Patches.Add(new RoadPatch { From = Sample(from), To = Sample(to), Centre = right, Width = Option(e, "wide", 0.0f, 0.0f, 40.0f), Water = e.Word == "water", Ice = e.Word == "ice" });
                        break;
                    case "giant":
                        if (e.Has("left") == e.Has("right")) Error(e.Line, "say which side the giant stands on, such as: giant left at 50% out 14 radius 3.4");
                        path.Woods.Giants.Add(new ForestGiant { At = Sample(e.Has("at") ? At(e, step) : (from + to) * 0.5f), Side = e.Has("left") ? -1 : 1, Out = Option(e, "out", 14.0f, 4.0f, 60.0f), Radius = Option(e, "radius", 3.2f, 1.0f, 6.0f) });
                        break;
                    case "mark":
                        Mark(e, path, Sample(from), Sample(to), Sample(At(e, step)));
                        break;
                    case "yard" or "cliff" or "cut" or "bridge" or "machine":
                        Yard(e, road, path, Sample(from), Sample(to));
                        break;
                    case "brand":
                        BrandMark maker = BrandMark.Find(e.Rest.Count > 0 ? e.Rest[0] : "");
                        string sign = e.Rest.Count > 1 ? e.Rest[1].ToLowerInvariant() : "board";
                        if (maker == null || !BrandSigns.Kinds.Contains(sign)) { Error(e.Line, $"say who and what, such as: brand Drumlok board left at 40 out 8. There is: {string.Join(", ", BrandMark.All.Select(b => b.Name))}, and: {string.Join(", ", BrandSigns.Kinds)}."); break; }
                        path.Brands.Add(new BrandPlace { Brand = maker, Kind = sign, At = Sample(At(e, step)), Side = e.Has("left") ? -1 : 1, Out = Option(e, "out", sign == "wall" ? 0.0f : 7.0f, 0.0f, 60.0f) });
                        break;
                    case "scenery":
                        string what = e.Rest.Count > 0 ? e.Rest[0].ToLowerInvariant() : "";
                        if (_scrap) Error(e.Line, "the scrap city lays out its own heaps. By hand you can add: machine dozer at 50% left out 14");
                        if (_forest) Error(e.Line, "the forest plants itself. By hand you can add: giant left at 50% out 14 radius 3.4");
                        if (!TrackProps.Names.Contains(what)) Error(e.Line, $"there is no scenery called \"{what}\". There is: {string.Join(", ", TrackProps.Names)}.");
                        path.Props.Add(new TrackProp { Name = what, From = Sample(from), To = Sample(to), Side = e.Has("left") == e.Has("right") ? 0 : (e.Has("left") ? -1 : 1), Out = Option(e, "out", 14.0f, 2.0f, 200.0f), Every = Option(e, "every", 12.0f, 3.0f, 500.0f) });
                        break;
                }
            }

            checkpoints.Sort();
            if (checkpoints.Count > 1 && checkpoints.Count < 4) Error(road.Extras.First(x => x.entry.Word == "checkpoint").entry.Line, "with so few checkpoints most of the lap could be cut. Add more, or leave them all out to have them spread evenly.");
            if (checkpoints.Count > 1) path.Checkpoints = checkpoints.Distinct().ToArray();
            return path;
        }

        private void CheckForest(TrackPath path)
        {
            ForestMarks w = path.Woods;
            var missing = new List<string>();
            if (path.Branch == null) missing.Add("an alternate route (it becomes the wooden deck)");
            if (path.Ledges.Count != 1) missing.Add("one jump (it becomes the gully)");
            if (w.LogTo == 0) missing.Add("mark log");
            if (w.PondEnd == 0) missing.Add("mark pond");
            if (w.Mill.From == 0) missing.Add("mark mill");
            if (w.Creek.To == 0 || w.Creek.Ford1 == 0 || w.Creek.Ford2 == 0) missing.Add("mark creek, ford1 and ford2");
            if (missing.Count > 0) Error(1, $"look forest still needs: {string.Join("; ", missing)}.");
        }

        /// <summary>A place for one of the large things of the forest that are still built in C# (src/track/forest/), named so that they stay where they belong.</summary>
        private void Mark(Entry e, TrackPath path, int from, int to, int at)
        {
            ForestMarks w = path.Woods;
            if (!_forest || path.Open) { Error(e.Line, "a mark goes on the main road of a track with: look forest"); return; }
            switch (e.Rest.Count > 0 ? e.Rest[0].ToLowerInvariant() : "")
            {
                case "log": (w.LogFrom, w.LogTo) = (from, to); break;
                case "pond": (w.Pond, w.PondEnd) = (from, to); break;
                case "mill": w.Mill = (from, to); break;
                case "creek": w.Creek = (from, w.Creek.Ford1, w.Creek.Ford2, to); break;
                case "ford1": w.Creek = (w.Creek.From, at, w.Creek.Ford2, w.Creek.To); break;
                case "ford2": w.Creek = (w.Creek.From, w.Creek.Ford1, at, w.Creek.To); break;
                default: Error(e.Line, "there is no mark called that. There is: log, pond, mill, creek, ford1, ford2."); break;
            }
        }

        private static int Sample(float metres) => Mathf.RoundToInt(metres / TrackPath.Step);

        /// <summary>
        /// Height points. "height" puts the road at a height at one place, and the slope runs straight there from
        /// the point before. "up" and "down" climb over one step, from whatever height came before it. A jump
        /// brings its own ramp and landing.
        /// </summary>
        private void Heights(Road road, TrackPathBuilder b, (float start, float end)? fixedEnds, Func<Entry, int, float> at)
        {
            float start = fixedEnds?.start ?? _start;
            // Each point sets a height, adds to the last one, or (add = 0) keeps the last one up to here. Curve: metres, or -1 to suit.
            var points = new List<(float s, float set, float add, float curve, int line)>();
            var busy = new List<(float from, float to, int line)>();
            void Climb(float from, float to, float by, float curve, float curveBefore, int line)
            {
                points.Add((from, float.NaN, 0.0f, curveBefore, line));
                points.Add((to, float.NaN, by, curve, line));
                busy.Add((from, to, line));
            }

            foreach (Step s in road.Steps)
            {
                Entry e = s.At;
                float up = Option(e, "up", 0.0f, 0.0f, 300.0f);
                up -= Option(e, "down", 0.0f, 0.0f, 300.0f);
                if (!s.Jump)
                {
                    if (up != 0.0f) Climb(s.From, s.To, up, Option(e, "curve", -1.0f, 0.0f, 400.0f), -1.0f, e.Line);
                    continue;
                }

                if (e.Has("bare")) continue; // its lip and landing have height lines of their own
                float lip = Sample(s.From) * TrackPath.Step, land = lip + s.Length;
                float ramp = Option(e, "ramp", Ramp, 10.0f, 200.0f), rise = Option(e, "kick", Kick, 0.0f, 45.0f) / 100.0f * ramp, drop = Option(e, "drop", 4.0f, 0.0f, 40.0f);
                float back = up - (rise - drop), down = Option(e, "landing", Mathf.Max(60.0f, Mathf.Abs(back) / 0.10f), 10.0f, 400.0f);
                Climb(lip - ramp, lip, rise, 0.0f, -1.0f, e.Line);
                points.Add((land, float.NaN, -drop, 0.0f, e.Line));
                points.Add((land + down, float.NaN, back, -1.0f, e.Line));
                busy.Add((land, land + down, e.Line));
            }

            foreach ((Entry e, int step) in road.Extras)
            {
                if (e.Word != "height" || (step < 0 && !e.Has("at"))) continue;
                points.Add((at(e, step), Value(e, -50.0f, 500.0f, "a height in metres"), 0.0f, Option(e, "curve", -1.0f, 0.0f, 400.0f), e.Line));
            }

            busy.Sort((x, y) => x.from.CompareTo(y.from));
            for (int k = 1; k < busy.Count; k++)
            {
                if (busy[k].from < busy[k - 1].to - 0.5f)
                {
                    Error(busy[k].line, FormattableString.Invariant($"this climb or jump begins {busy[k - 1].to - busy[k].from:0} m before the one on line {busy[k - 1].line} is over. (A jump needs {Ramp:0} m of its own before it and a stretch after it: see ramp and landing.) Put a longer straight between them."));
                }
            }

            if (Errors.Count > 0) return;
            foreach (var p in points)
            {
                if (p.s < -0.5f || p.s > road.Total + 0.5f) Error(p.line, FormattableString.Invariant($"this needs road at {p.s:0} m, and the road runs from 0 to {road.Total:0} m. Move it, or the jump, away from the start line."));
            }

            // The alternate route's own height where it joins, a little past its end like the main road's.
            if (fixedEnds != null && points.Any(p => !float.IsNaN(p.set) && p.s > road.Total - 0.5f))
            {
                fixedEnds = (start, points.First(p => !float.IsNaN(p.set) && p.s > road.Total - 0.5f).set);
                points.RemoveAll(p => p.s > road.Total - 0.5f);
            }

            if (points.Count == 0 && fixedEnds == null && start == 0.0f) return; // flat
            // In order along the road; of two in one place, the one written first.
            var keys = new List<(float s, float h, float curve, int line)> { (0.0f, start, fixedEnds != null ? 10.0f : _startCurve, 0) };
            foreach (var p in points.OrderBy(p => p.s))
            {
                var last = keys[^1];
                float h = float.IsNaN(p.set) ? last.h + p.add : p.set;
                if (p.s < last.s + 0.5f)
                {
                    if (Mathf.Abs(h - last.h) > 0.01f) Error(p.line, FormattableString.Invariant($"this puts the road at {h:0.#} m where line {last.line} already has it at {last.h:0.#} m."));
                    if (p.curve >= 0.0f) keys[^1] = (last.s, last.h, p.curve, p.line);
                    continue;
                }

                if (float.IsNaN(p.set) && p.add == 0.0f && last.line == 0 && points.Count == 0) continue;
                keys.Add((p.s, h, p.curve, p.line));
            }

            if (fixedEnds != null) keys.Add((road.Total + 5.0f, fixedEnds.Value.end, 10.0f, 0));
            else if (keys.Count > 1 && keys[^1].s > road.Total - 2.0f)
            {
                var end = keys[^1];
                keys.RemoveAt(keys.Count - 1);
                if (Mathf.Abs(end.h - start) > 0.05f) Error(end.line, FormattableString.Invariant($"the lap ends {Mathf.Abs(end.h - start):0.##} m {(end.h > start ? "higher" : "lower")} than it starts. Go {(end.h > start ? "down" : "up")} that much more somewhere, or leave a step without up or down before the line: the road then comes back by itself."));
            }
            else if (keys.Count > 1 && Mathf.Abs(keys[^1].h - start) > 0.05f)
            {
                Notes.Add(FormattableString.Invariant($"after line {keys[^1].line} the road goes from {keys[^1].h:0.#} m back to {start:0.#} m at the start line by itself, over {road.Total - keys[^1].s:0} m"));
            }

            for (int k = 0; k < keys.Count; k++)
            {
                float curve = keys[k].curve;
                if (curve < 0.0f)
                {
                    float before = k > 0 ? keys[k].s - keys[k - 1].s : keys[k].s + road.Total - keys[^1].s, after = k < keys.Count - 1 ? keys[k + 1].s - keys[k].s : keys[0].s + road.Total - keys[k].s;
                    curve = Mathf.Clamp(Mathf.Min(before, after), 1.0f, HeightCurve);
                }

                b.Grade(keys[k].s, keys[k].h, curve);
            }
        }

        private void Widths(Road road, TrackPathBuilder b, Func<Entry, int, float> at)
        {
            var changes = new List<(float s, float w, float over)>();
            foreach (Step s in road.Steps.Where(s => s.At.Has("width"))) changes.Add((s.From, Option(s.At, "width", 0.0f, 8.0f, 60.0f), Mathf.Min(WidthEase, s.To - s.From)));
            foreach ((Entry e, int step) in road.Extras)
            {
                if (e.Word != "width" || (step < 0 && !e.Has("at"))) continue;
                float wide = Value(e, 8.0f, 60.0f, "the width of the road in metres");
                if (e.Has("from") != e.Has("to") || (e.Has("from") && (e.Has("at") || e.Has("over")))) { Error(e.Line, "say either from and to, or at and over, such as: width 16 from start to end-20"); continue; }
                if (e.Has("from"))
                {
                    float from = Place(e, e.Options["from"], road, step), to = Place(e, e.Options["to"], road, step);
                    if (to < from) Error(e.Line, "this ends before it begins.");
                    changes.Add((from, wide, to - from));
                }
                else changes.Add((at(e, step), wide, Option(e, "over", WidthEase, 2.0f, 1000.0f)));
            }

            if (changes.Count == 0) return;
            changes = changes.OrderBy(c => c.s).ToList();
            float now = road.Width;
            b.RoadWidth(Mathf.Min(0.0f, changes[0].s), now);
            for (int k = 0; k < changes.Count; k++)
            {
                float room = (k + 1 < changes.Count ? changes[k + 1].s : road.Total + 10.0f) - changes[k].s; // an ease stops where the next one starts
                b.RoadWidth(changes[k].s, now);
                now = changes[k].w;
                b.RoadWidth(changes[k].s + Mathf.Clamp(changes[k].over, 0.0f, Mathf.Max(room, 2.0f)), now);
            }

            if (!road.Alternate && now != road.Width)
            {
                // Back to the width at the line, by itself.
                b.RoadWidth(Mathf.Max(road.Total - WidthEase, changes[^1].s + changes[^1].over), now).RoadWidth(road.Total, road.Width);
                now = road.Width;
            }

            b.RoadWidth(road.Total + 10.0f, now);
        }

        /// <summary>Banks each turn into its bend, easing in and out. Turns too close together for that go straight from one tilt to the other.</summary>
        private void Banks(Road road, TrackPathBuilder b)
        {
            var turns = new List<(float from, float to, float tilt, float ease)>();
            foreach (Step s in road.Steps.Where(s => s.Turn && s.At.Has("bank")))
            {
                float length = s.To - s.From, ease = Option(s.At, "ease", Mathf.Min(BankEase, length * 0.45f), 1.0f, 200.0f);
                turns.Add((s.From, s.To, Option(s.At, "bank", 0.0f, -45.0f, 45.0f) * -Mathf.Sign(s.Degrees), Mathf.Min(ease, length * 0.5f)));
            }

            if (turns.Count == 0) return;
            if (turns[0].from - turns[0].ease > 0.0f) b.Bank(0.0f, 0.0f);
            for (int k = 0; k < turns.Count; k++)
            {
                var t = turns[k];
                bool joinsBefore = k > 0 && turns[k - 1].to + turns[k - 1].ease > t.from - t.ease + 0.5f;
                bool joinsAfter = k + 1 < turns.Count && t.to + t.ease > turns[k + 1].from - turns[k + 1].ease + 0.5f;
                if (!joinsBefore) b.Bank(Mathf.Max(t.from - t.ease, 0.0f), 0.0f);
                b.Bank(t.from + t.ease, t.tilt).Bank(t.to - t.ease, t.tilt);
                if (!joinsAfter) b.Bank(k + 1 < turns.Count ? t.to + t.ease : Mathf.Min(t.to + t.ease, Mathf.Max(road.Total, t.to + 1.0f)), 0.0f);
            }

            b.Bank(road.Total + 10.0f, 0.0f);
        }

        /// <summary>How fast a car has to leave the lip of a jump to reach the far side, m/s. Infinite if it never can.</summary>
        public static float SpeedToClear(float gap, float slope, float drop)
        {
            float room = gap * slope + drop; // how far a car flying straight on would be above the landing
            return room <= 0.01f ? float.PositiveInfinity : Mathf.Sqrt(Gravity * gap * gap * (1.0f + slope * slope) / (2.0f * room));
        }

        /// <summary>Fills in the speed each jump takes and how far a fast car flies, from the road as built.</summary>
        private void Jumps(Road road, TrackPath path)
        {
            List<Step> jumps = road.Steps.Where(s => s.Jump).ToList();
            for (int k = 0; k < path.Ledges.Count; k++)
            {
                TrackLedge l = path.Ledges[k];
                Vector3 lip = path.Point(l.Lip), before = path.Point(l.Lip - 1);
                float slope = (lip.Y - before.Y) / new Vector2(lip.X - before.X, lip.Z - before.Z).Length(), drop = lip.Y - path.Point(l.Land).Y;
                float speed = SpeedToClear(jumps[k].Length, slope, drop) * 3.6f;
                if (speed > TopSpeed * 3.6f) { Error(jumps[k].At.Line, FormattableString.Invariant($"no car can make this jump: {(float.IsInfinity(speed) ? "the far side is too high" : $"it takes {speed:0} km/h")}. Make it shorter, or raise kick or drop.")); continue; }
                if (l.ClearSpeed == 0) l.ClearSpeed = Mathf.CeilToInt(speed / 10.0f) * 10;
                if (!jumps[k].At.Has("flight"))
                {
                    // Where the flight of a car at top speed would meet a road that falls at about 10%.
                    float flown = 2.0f * TopSpeed * TopSpeed * (slope + 0.1f) / (Gravity * (1.0f + slope * slope));
                    l.FlightEnd = path.Wrap(l.Lip + Sample(Mathf.Clamp(flown, jumps[k].Length + 60.0f, 230.0f)));
                }

                path.Ledges[k] = l;
            }
        }

        private void LayAlternate(TrackPath path, TrackPathBuilder main)
        {
            Entry e = _alternate.Head;
            if (_alternate.Steps.Count == 0) { Error(e.Line, "the alternate route has no road yet. Its steps go under this line."); return; }
            int last = _main.Steps.Count - 1;
            float from = Place(e, e.Options["from"], _main, last), to = Place(e, e.Options["to"], _main, last), beside = Option(e, "out", 8.0f, 0.0f, 30.0f);
            _alternate.Width = Option(e, "width", 14.0f, 8.0f, 40.0f);
            if (Errors.Count > 0) return;
            if (from < 0.0f || to > _main.Total - 20.0f || to < from + 100.0f) { Error(e.Line, FormattableString.Invariant($"it leaves the main road at {from:0} m and joins it at {to:0} m. It has to join at least 100 m further on, and before the start line.")); return; }
            float need = 2.0f * beside + _alternate.Width - 0.5f; // both roads lie on the main one there
            foreach ((float s, string what) in new[] { (from, "leaves"), (to, "joins") })
            {
                float wide = path.HalfWidth(Sample(s)) * 2.0f;
                if (wide < need) Error(e.Line, FormattableString.Invariant($"where the alternate route {what} it, the main road is {wide:0.0} m wide and has to be at least {need:0} m. Add a \"width {Mathf.Ceil(need)}\" line about 60 m before that place."));
            }

            (Vector2 start, float startHeading) = main.Pose(from, beside);
            (Vector2 end, float endHeading) = main.Pose(to, beside);
            if (Errors.Count > 0) return;
            TrackPathBuilder b = Shape(_alternate, start, startHeading, end, endHeading);
            if (Errors.Count > 0) return;
            TrackPath branch = Finish(_alternate, b, (path.Point(Sample(from)).Y, path.Point(Sample(to)).Y), _alternate.Name);
            branch.FallPutsBack = e.Has("raised");
            if (Errors.Count > 0) return;
            try
            {
                path.AttachBranch(branch);
                if (_forest) (path.Woods.WalkFrom, path.Woods.WalkTo) = (path.SplitBranch + 3, path.MeetBranch - 3); // all of it a wooden deck
            }
            catch (ArgumentOutOfRangeException)
            {
                Error(e.Line, "the alternate route has to leave the main road to the right and come back to it from the right. Begin it with a wide turn such as \"right 22 r130\" and end it with \"right 18 r130\" and \"straight 6\".");
            }
        }
    }
}
