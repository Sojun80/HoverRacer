using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Makes the two roads look like one where the alternate route leaves the main road and comes back: the marks, wheel
    /// lines and snow run on from one to the other, and nothing is drawn along the line where they meet. The surfaces
    /// themselves already meet edge to edge (TrackPath.AttachBranch). Only the look: Snow tracks use it so far.
    /// </summary>
    public static class RoadJoin
    {
        private const int Bend = 18; // samples after the parting in which the marks swing over to the branch's own direction

        /// <summary>Where a road's marks think a point is.</summary>
        public struct Spot
        {
            public float Across, Along, Half; // metres right of the centre line, metres along, and half the road's width
            public float ToLeft, ToRight;     // metres to the outer edges of all the road there is here, both routes together
        }

        /// <summary>`along` is the distance along `path` of sample k.</summary>
        public static Spot At(TrackPath main, TrackPath path, int k, bool leftCorner, float along)
        {
            float half = path.HalfWidth(k), left = path.LeftEdge[k], x = leftCorner ? -left : half;
            var spot = new Spot { Across = x, Along = along, Half = half, ToLeft = x + left, ToRight = half - x };
            if (main.Branch == null) return spot;
            if (path == main)
            {
                if ((k > main.OuterSplit.Main && k < main.SplitMain) || (k > main.MeetMain && k < main.OuterMeet.Main)) spot.ToRight += Beyond(main, k);
                return spot;
            }

            bool split = k < path.Count / 2;
            int at = split ? main.SplitBranch : main.MeetBranch, on = split ? k - at : at - k; // samples past the parting, into the branch
            if (on >= Bend) return spot;
            int m = main.Wrap(split ? main.SplitMain : main.MeetMain);
            Vector3 p = path.Points[k] + path.Rights[k] * x - main.Points[m], middle = path.Points[at] - main.Points[m];
            float s = Mathf.SmoothStep(0.0f, 1.0f, Mathf.Clamp(on / (float)Bend, 0.0f, 1.0f));
            float start = m * TrackPath.Step + middle.Dot(main.Tangents[m]);
            spot.Across = Mathf.Lerp(p.Dot(main.Rights[m]), x, s);
            spot.Along = Mathf.Lerp(m * TrackPath.Step + p.Dot(main.Tangents[m]), start + (k - at) * TrackPath.Step, s);
            spot.Half = Mathf.Lerp(main.HalfWidth(m), half, s);
            if (on < 0) spot.ToLeft += main.HalfWidth(m) * 2.0f;
            return spot;
        }

        /// <summary>How far the branch reaches past the main road's right edge at sample i.</summary>
        private static float Beyond(TrackPath main, int i)
        {
            TrackPath branch = main.Branch;
            Vector3 edge = main.Points[i] + main.Rights[i] * main.HalfWidth(i);
            bool split = i < (main.SplitMain + main.MeetMain) / 2;
            float best = 0.0f, nearest = 1.5f;
            for (int k = split ? 0 : main.MeetBranch - 6; k < (split ? main.SplitBranch + 6 : branch.Count); k++)
            {
                Vector3 to = branch.Points[k] + branch.Rights[k] * branch.HalfWidth(k) - edge;
                float off = Mathf.Abs(to.Dot(main.Tangents[i]));
                if (off < nearest) { nearest = off; best = to.Dot(main.Rights[i]); }
            }

            return Mathf.Max(best, 0.0f);
        }
    }
}
