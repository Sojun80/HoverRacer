using Godot;
using System;
using System.Linq;

namespace HoverRacer
{
    /// <summary>The part of reading a track file about bowls, and the ground, short cuts and machines of the scrap look.</summary>
    public sealed partial class TrackFile
    {
        private const float BowlLead = 60.0f, BowlOut = 205.0f, BowlFloor = 7.0f;

        /// <summary>
        /// Turns whose outside curls up into a wall, like Icefall's ice bowl. The wall grows over the 60 m before
        /// the turn and dies away over 205 m after it, so a car high on it is let down gently. Bowls that follow
        /// each other the same way round are one long wall.
        /// </summary>
        private void Bowls(Road road, TrackPathBuilder b)
        {
            Step before = null;
            var bowls = road.Steps.Where(s => s.Turn && s.At.Has("bowl")).ToList();
            foreach (Step s in bowls)
            {
                float high = Option(s.At, "bowl", 110.0f, 30.0f, 125.0f), floor = Option(s.At, "floor", BowlFloor, 3.5f, 20.0f);
                int k = bowls.IndexOf(s);
                Step next = k + 1 < bowls.Count ? bowls[k + 1] : null;
                bool on = before != null && s.From - before.To < BowlLead + BowlOut, ahead = next != null && next.From - s.To < BowlLead + BowlOut;
                if (on && Mathf.Sign(before.Degrees) != Mathf.Sign(s.Degrees)) Error(s.At.Line, FormattableString.Invariant($"this bowl turns the other way from the one on line {before.At.Line}, and needs at least {BowlLead + BowlOut:0} m of road between them."));
                if (s.At.Has("bank")) Error(s.At.Line, "a bowl is its own banking: leave out bank.");
                if (!on && s.From < BowlLead) Error(s.At.Line, FormattableString.Invariant($"a bowl needs {BowlLead:0} m of road before it, and can't cross the start line."));
                if (!ahead && s.To + BowlOut > road.Total) Error(s.At.Line, FormattableString.Invariant($"a bowl needs {BowlOut:0} m of road after it, before the start line."));
                void Key(float at, float wide, float outer, float inner)
                {
                    if (s.Degrees > 0.0f) b.Tube(at, wide, outer, inner);
                    else b.Tube(at, wide, inner, outer);
                }

                if (!on)
                {
                    Key(s.From - BowlLead, 11.0f, 0.0f, 0.0f);
                    Key(s.From - 14.0f, floor + 0.5f, high * 0.6f, 12.0f);
                }

                Key(s.From + 22.0f, floor, high, 12.0f);
                Key(s.To + 50.0f, floor, high, 12.0f);
                if (!ahead)
                {
                    Key(s.To + 110.0f, floor, 88.0f, 22.0f);
                    Key(s.To + 165.0f, floor + 1.0f, 55.0f, 38.0f);
                    Key(s.To + BowlOut, 13.0f, 0.0f, 0.0f);
                }

                before = s;
            }
        }

        private void Yard(Entry e, Road road, TrackPath path, int from, int to)
        {
            if (!_scrap) { Error(e.Line, $"\"{e.Word}\" needs: look scrap"); return; }
            int side = e.Has("left") == e.Has("right") ? 0 : (e.Has("left") ? -1 : 1);
            switch (e.Word)
            {
                case "yard":
                    path.Grounds.Add(new GroundShape { From = from, To = to, Side = side, Wide = Option(e, "wide", 25.0f, 2.0f, 150.0f) });
                    break;
                case "cliff":
                    path.Grounds.Add(new GroundShape { From = from, To = to, Side = side, Cliff = true, Wide = Option(e, "out", 3.0f, 1.0f, 60.0f), Floor = Option(e, "floor", _flood, -50.0f, 500.0f) });
                    if (!e.Has("floor") && float.IsInfinity(_flood)) Error(e.Line, "say how high the ground below lies, such as: cliff left floor 20");
                    break;
                case "bridge":
                    path.Bridges.Add((from, to));
                    break;
                case "cut":
                    if (side == 0 || road.Alternate) { Error(e.Line, "a cut leaves the main road to one side, such as: cut right from Hook-20 to Hook.end+20 width 10"); return; }
                    if (to < from + 20) { Error(e.Line, "a cut has to come back at least 40 m further on."); return; }
                    path.Cuts.Add(new TrackCut { From = from, To = to, Side = side, Width = Option(e, "width", 10.0f, 6.0f, 30.0f), Hump = Option(e, "hump", 0.0f, -10.0f, 15.0f) });
                    break;
                case "machine":
                    string name = e.Rest.Count > 0 ? e.Rest[0].ToLowerInvariant() : "";
                    if (!ScrapMachines.Names.Contains(name)) { Error(e.Line, $"there is no machine called \"{name}\". There is: {string.Join(", ", ScrapMachines.Names)}."); return; }
                    path.Machines.Add(new TrackMachine { Name = name, From = from, To = to, Side = side == 0 ? 1 : side, Out = Option(e, "out", 12.0f, 0.0f, 150.0f) });
                    break;
            }
        }
    }
}
