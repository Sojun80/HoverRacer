using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The race rule about the alternate route: a set number of a race's laps have to go by it.
    /// Any lap will do, but once the laps left are only just enough, each one must, and a lap
    /// that skips it then doesn't count. A time trial has no such rule.
    /// </summary>
    public partial class LapTimer
    {
        private bool _branchEntered; // on the first half of the alternate route this lap: joining it near its end isn't taking it
        private int _raceLaps;

        /// <summary>How many of the race's laps must go by the alternate route. 0 for no such rule.</summary>
        public int AlternateNeeded { get; private set; }
        /// <summary>How many of those are done, the lap being driven included once it has been that way.</summary>
        public int AlternateDone => Mathf.Min(AlternateNeeded, AlternateLaps + (_branchThisLap ? 1 : 0));
        /// <summary>True on a lap that only counts by the alternate route, until it has been taken.</summary>
        public bool MustTakeAlternate => AlternateNeeded > 0 && Lap <= _raceLaps && !_branchThisLap && _raceLaps - Lap + 1 <= AlternateNeeded - AlternateLaps;
        /// <summary>True once such a lap has gone past the fork on the main road: it won't count.</summary>
        public bool MissedAlternate => Missed(RoundTo(out _));
        /// <summary>Laps that had to be driven again.</summary>
        public int LapsNotCounted { get; private set; }

        /// <summary>Metres to where the routes part, below 0 once past it.</summary>
        public float ToFork => Path.Branch == null ? 0.0f : (Path.SplitMain - RoundTo(out _)) * TrackPath.Step;
        /// <summary>Whether the alternate route leaves on the right of the road.</summary>
        public bool ForkOnRight => Path.Branch == null
            || (Path.Branch.Points[Path.SplitBranch] - Path.Points[Path.SplitMain]).Dot(Path.Rights[Path.SplitMain]) >= 0.0f;

        /// <summary>Set the rule for a race. A track without an alternate route has none, and one lap is always free.</summary>
        public void RequireAlternate(int needed, int raceLaps)
        {
            _raceLaps = raceLaps;
            AlternateNeeded = Path.Branch == null ? 0 : Mathf.Clamp(needed, 0, Mathf.Max(0, raceLaps - 1));
        }

        private bool Missed(int round) => MustTakeAlternate && !_onBranch && round > Path.SplitMain + 10;

        /// <summary>Note how far along the alternate route the car is.</summary>
        private void OnBranchAt(int k)
        {
            if (k < Path.Branch.Count / 2) _branchEntered = true;
            else if (_branchEntered) _branchThisLap = true;
        }

        private void ClearAlternate()
        {
            AlternateLaps = LapsNotCounted = 0;
            _branchThisLap = _branchEntered = false;
        }
    }
}
