using Godot;
using System;
using System.Linq;

namespace HoverRacer
{
    /// <summary>The part of reading a track file about pipes: road you can drive all the way round, over the ceiling too.</summary>
    public sealed partial class TrackFile
    {
        /// <summary>
        /// Stretches where the road's sides curl up and meet overhead. Over the first `close` metres they rise and shut,
        /// and over the last `open` they come down again: first a car on the ceiling is let down the wall, then the ceiling opens.
        /// </summary>
        private void Pipes(Road road, TrackPathBuilder b, Func<Entry, int, (float from, float to)> range)
        {
            float last = 0.0f;
            foreach (((Entry e, int step), float from, float to) in road.Extras.Where(x => x.entry.Word == "pipe").Select(x => (x, range(x.entry, x.step).from, range(x.entry, x.step).to)).OrderBy(x => x.from))
            {
                float round = Option(e, "round", 13.0f, 9.0f, 30.0f), close = Option(e, "close", 100.0f, 40.0f, 400.0f), open = Option(e, "open", 310.0f, 200.0f, 900.0f);
                if (from < last || to > road.Total) Error(e.Line, "a pipe can't cross the start line, or start before the one before it ends.");
                if (to - from < close + open + 40.0f) Error(e.Line, FormattableString.Invariant($"this pipe is {to - from:0} m long, and takes {close:0} m to close and {open:0} m to open again. Make it at least {close + open + 40.0f:0} m."));
                if (road.Steps.Any(s => s.Turn && s.At.Has("bowl") && s.From - BowlLead < to && s.To + BowlOut > from)) Error(e.Line, "a pipe and a bowl can't share a stretch of road.");
                b.Tube(from, 0.0f, 0.0f, 0.0f, round).Tube(from + close, 0.0f, 180.0f, 180.0f, round).Tube(to - open * TrackPath.OpeningShare, 0.0f, 180.0f, 180.0f, round).Tube(to, 0.0f, 0.0f, 0.0f, round);
                last = to;
            }
        }

        /// <summary>Where across the road a pad lies. In a pipe `turn` says it in degrees round the wall: 180 is the ceiling.</summary>
        private float PadAcross(Entry e, TrackPath path, int at, float right)
        {
            if (!e.Has("turn")) return right;
            if (!path.HasPipe(at)) { Error(e.Line, "turn is for a pad in a pipe. Elsewhere say left or right, in metres."); return right; }
            return Mathf.DegToRad(Option(e, "turn", 0.0f, -180.0f, 180.0f)) * path.Tubes[path.Wrap(at)].Round;
        }
    }
}
