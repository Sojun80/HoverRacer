using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Follows the craft round a track: ordered checkpoints, lap times and a
    /// safe reset to the last checkpoint if you leave the road. Deliberately
    /// simple for now (no splits or medals yet).
    /// </summary>
    public partial class LapTimer
    {
        private const double OffTrackTime = 1.0;
        private const double AfterFlight = 1.0;       // seconds on the ground after flying off an ice run and past a checkpoint
        private const double JammedTime = 2.0;
        // Going nowhere: trying to drive (throttle or reverse) for this long without getting HeldRadius
        // from where it started trying, or turning round, puts the car back. Catches a car rocking
        // in a pocket, which never sits still long enough to count as jammed.
        private const double HeldTime = 4.0;
        private const double HeldTimeOffRoad = 3.0; // beside the road, where nothing is gained by waiting
        private const float HeldRadius = 6.0f;
        private const float HeldTurn = 2.6f; // radians, about 150 degrees: turning round, not wiggling in a pocket

        public TrackPath Path { get; }
        public int Lap { get; private set; } = 1;
        public double CurrentLapTime { get; private set; }
        public double LastLapTime { get; private set; } = -1;
        public double BestLapTime { get; private set; } = -1;
        public bool LapValid => true;
        public string LastEvent { get; private set; } = "";
        /// <summary>True once every checkpoint is behind you and the next one is the finish line.</summary>
        public bool ComingToLine => _nextCheckpoint == 0;

        private int _index;
        private float _past;              // metres past the nearest sample
        // Off-road tracks: the last piece of road the craft was properly on, to put it back near.
        private int _safeIndex;
        private bool _safeOnBranch;
        private int _nextCheckpoint = 1; // checkpoint 0 is the start/finish line
        private int _lastCheckpoint;
        private double _offTrack;
        private double _jammed;           // time spent going nowhere with the throttle on
        private double _held;             // time spent trying to drive without getting anywhere
        private Vector3 _heldFrom;        // where that started
        private Vector3 _heldNose;        // and which way the car faced
        private readonly OffRoadHelp _help = new OffRoadHelp();
        private bool _onBranch;           // on the alternate route
        private int _branchIndex;
        private bool _lastCheckpointOnBranch;
        private bool _branchThisLap;
        private bool _started;
        private double _wrongTime;        // how long the craft has been heading back down the road

        // Wrong way: travelling back along the road faster than WrongWaySpeed (or, when
        // slow, pointing back along it) for WrongWayDelay seconds. Clears as soon as it
        // heads the right way again. The delay keeps drifts, spins and a short reverse
        // off a wall from setting it off.
        private const float WrongWaySpeed = 8.0f;     // m/s, about 29 km/h
        private const double WrongWayDelay = 1.0;

        /// <summary>True while the craft is going the wrong way round the track.</summary>
        public bool WrongWay { get; private set; }
        /// <summary>Why the craft last counted as off the track (for testing).</summary>
        public string OffReason { get; private set; } = "";

        /// <summary>Laps finished by way of the alternate route. A race can require a number of these: see LapTimer.Alternate.cs.</summary>
        public int AlternateLaps { get; private set; }
        /// <summary>Best lap by each route, or -1.</summary>
        public double BestMainTime { get; private set; } = -1;
        public double BestAlternateTime { get; private set; } = -1;
        public bool OnAlternateRoute => _onBranch;

        /// <summary>For a player's own car: it may look around where the track allows that, like down a crevasse. AI cars are put back.</summary>
        public bool Explores;

        public LapTimer(TrackPath path)
        {
            Path = path;
        }

        /// <summary>A fresh start. startIndex is the sample the car sits at: 0 or a little behind it.</summary>
        public void Restart(int startIndex = 0)
        {
            _index = Path.Wrap(startIndex);
            _nextCheckpoint = 1;
            _lastCheckpoint = 0;
            CurrentLapTime = 0;
            _offTrack = 0;
            _putBackAsked = false;
            _started = false;
            _jammed = 0;
            _held = 0;
            _flewOff = false;
            _missedInFlight = 0.0;
            _help.Restart();
            _onBranch = false;
            _lastCheckpointOnBranch = false;
            ClearAlternate();
            _safeIndex = 0;
            _safeOnBranch = false;
            _wrongTime = 0;
            WrongWay = false;
            Lap = 1;
        }

        /// <summary>
        /// Metres raced since the start line, for working out places. Never counts past a
        /// checkpoint that hasn't been driven through, so a cut can't gain a place.
        /// Below 0 on the grid, before the line.
        /// </summary>
        public float Distance
        {
            get
            {
                int round = RoundTo(out bool atGate);
                // A lap that skipped the alternate route it needs goes no further than the fork, so that can't gain a place either.
                if (Missed(round)) (round, atGate) = (Path.SplitMain, true);
                // Plus how far it is past that sample, so two cars side by side don't swap places every 2 m.
                return ((Lap - 1) * Path.Count + round) * TrackPath.Step + (atGate ? 0.0f : _past);
            }
        }

        /// <summary>Samples raced this lap, no further than the next checkpoint. Below 0 before the start line.</summary>
        private int RoundTo(out bool atGate)
        {
            int n = Path.Count, last = Path.Checkpoints[_lastCheckpoint];
            int leg = Path.Wrap(Path.Checkpoints[_nextCheckpoint] - last);
            if (leg == 0) leg = n; // a track with only a start line
            int done = Path.Wrap(_index - last);
            if (done > leg)
            {
                done = done - leg < n - done ? leg : done - n; // past it without driving through, or backing up
            }

            atGate = done >= leg;
            return last + done;
        }

        /// <summary>The nearest sample of the main road (its place level with the car on the alternate route).</summary>
        public int Index => _index;
        /// <summary>The nearest sample of the alternate route, while on it.</summary>
        public int BranchIndex => _branchIndex;

        /// <summary>Show where another PC says its own car is.</summary>
        public void Show(int index, bool onBranch, int branchIndex)
        {
            _index = Path.Wrap(index);
            _onBranch = onBranch && Path.Branch != null;
            _branchIndex = _onBranch ? Mathf.Clamp(branchIndex, 0, Path.Branch.Count - 1) : 0;
        }

        /// <summary>Put the car back on the road at the next tick, for a racer who is stuck.</summary>
        public void AskPutBack()
        {
            _putBackAsked = true;
        }

        private bool _putBackAsked;
        private bool _flewOff;           // thrown off an ice run, and not back on the road yet
        private double _missedInFlight;  // seconds left on the ground before it is put back for a checkpoint it flew past

        /// <summary>Best times saved from earlier runs (-1 for none).</summary>
        public void LoadBests(double best, double main, double alternate)
        {
            BestLapTime = best;
            BestMainTime = main;
            BestAlternateTime = alternate;
        }

        /// <summary>Start the lap clock now (at GO), rather than when the craft first moves.</summary>
        public void StartClock()
        {
            _started = true;
        }

        /// <summary>Returns a respawn transform when the craft should be put back on the road.</summary>
        public Transform3D? Update(HoverCraft craft, double delta)
        {
            Vector3 pos = craft.GlobalPosition;
            // Search a window around where we were last, so roads that cross can't confuse it.
            int previous = _index;
            TrackPath road = Path; // the road we're on: the main one or the alternate route
            int at;                // and the nearest sample on it
            bool crevasse = Path.Crevasse != null && Path.Crevasse(pos), exploring = crevasse && Explores;
            if (exploring)
            {
                _onBranch = false;
                at = _index; // it keeps its place in the lap: a way through down there is no way round
            }
            else if (!_onBranch)
            {
                at = Nearest(Path, _index, pos);
                _index = at;
                // The routes part here: whichever road is under the craft is the one it took.
                if (Path.Branch != null && _index >= Path.SplitMain - 1 && _index <= Path.SplitMain + 20)
                {
                    int k = Nearest(Path.Branch, Path.SplitBranch + _index - Path.SplitMain, pos);
                    if (Beside(Path.Branch, k, pos) < Beside(Path, at, pos))
                    {
                        _onBranch = true;
                        _branchIndex = k;
                    }
                }
            }
            else
            {
                at = 0;
            }

            // Going backward past where the routes join: if the craft is on the alternate
            // route's end rather than the main road, follow the alternate route back.
            if (!_onBranch && Path.Branch != null && _index < previous && _index >= Path.MeetMain - 20 && _index <= Path.MeetMain + 1)
            {
                int k = Nearest(Path.Branch, Path.MeetBranch + _index - Path.MeetMain - 10, pos);
                if (Beside(Path.Branch, k, pos) < Beside(Path, at, pos))
                {
                    _onBranch = true;
                    _branchIndex = k;
                }
            }

            if (_onBranch)
            {
                road = Path.Branch;
                at = _branchIndex = Nearest(road, _branchIndex, pos);
                _index = Path.BranchToMain(_branchIndex);
                OnBranchAt(_branchIndex);
                if (_branchIndex >= road.Count - 2)
                {
                    _onBranch = false; // back on the main road
                }
                else if (_branchIndex <= 1)
                {
                    // Backed out of the alternate route at the fork: on the main road again.
                    _onBranch = false;
                    _index = Path.BranchFrom;
                    road = Path;
                    at = _index = Nearest(Path, _index - 10, pos);
                }
            }

            // Off the edge of a raised road: back up on it, even if there is another road below.
            bool raised = road.FallPutsBack && at > Path.SplitBranch + FallMargin && at < Path.MeetBranch - FallMargin;
            float past = Mathf.Abs((pos - road.Points[at]).Dot(road.Rights[at])) - road.HalfWidth(at);
            bool fell = road.FallPutsBack && (pos.Y < road.Points[at].Y - FallenOff || (raised && craft.GroundedRays == 0 && past > ThrownOff));
            _past = Mathf.Clamp((pos - road.Points[at]).Dot(road.Tangents[at]), -0.5f * TrackPath.Step, 0.5f * TrackPath.Step);
            float dist = craft.InPipe ? 0.0f : road.Points[at].DistanceTo(pos); // anywhere on the wall of a pipe is on the road
            // Not for a car that ran wide where the snow is banked up for it to come back: the road up the hill beyond may be nearer.
            SideBank? bank = _onBranch ? null : Path.BankBeside(at, -1) ?? Path.BankBeside(at, 1);
            bool wide = bank != null && dist < road.HalfWidth(at) + bank.Value.Width + BankRoom && Mathf.Abs(pos.Y - road.Points[at].Y) < BankRoom;
            if (Path.OffRoad && !fell && !wide && !exploring && dist > road.HalfWidth(at) + ReacquireDistance)
            {
                // A long way from where we thought: a cut across open ground. Find the
                // nearest piece of either route again, anywhere round the lap.
                Reacquire(pos);
                road = _onBranch ? Path.Branch : Path;
                at = _onBranch ? _branchIndex : _index;
                dist = road.Points[at].DistanceTo(pos);
            }

            if (!_started && craft.LinearVelocity.Length() > 1.0f)
            {
                _started = true;
            }

            if (_started)
            {
                CurrentLapTime += delta;
            }

            if (!exploring) UpdateWrongWay(craft, road, at, delta);
            bool roams = exploring || (Explores && Path.Wander != null && Path.Wander(pos)); // somewhere to look around for as long as you like

            // Checkpoints, in order. Only forward progress passes one, so driving
            // backward over the line or a checkpoint never counts.
            int target = Path.Checkpoints[_nextCheckpoint];
            bool missed = false;
            // Thrown off an ice run, the car may finish its flight before it is put back, and goes back
            // to where it left the ice even if it flew past a checkpoint.
            if (craft.ThrownOff) _flewOff = true;
            if (_missedInFlight > 0.0 && !craft.ThrownOff && (_missedInFlight -= delta) <= 0.0) missed = true;
            if (Passed(previous, _index, target) && Path.OffRoad && !_onBranch && !ThroughGate(target, pos))
            {
                // Got past this checkpoint without going through it: a cut too far.
                if (_flewOff) _missedInFlight = AfterFlight;
                else missed = true;
            }
            else if (Passed(previous, _index, target))
            {
                _lastCheckpoint = _nextCheckpoint;
                _lastCheckpointOnBranch = _onBranch;
                if (_nextCheckpoint == 0 && MustTakeAlternate)
                {
                    // The alternate route was needed this lap and skipped: the same lap again.
                    LapsNotCounted++;
                    LastEvent = "Lap not counted";
                    _branchEntered = false;
                    CurrentLapTime = 0;
                }
                else if (_nextCheckpoint == 0)
                {
                    LastLapTime = CurrentLapTime;
                    if (BestLapTime < 0 || LastLapTime < BestLapTime)
                    {
                        BestLapTime = LastLapTime;
                        LastEvent = "New best lap!";
                    }
                    else
                    {
                        LastEvent = "Lap";
                    }

                    if (_branchThisLap)
                    {
                        AlternateLaps++;
                        BestAlternateTime = BestAlternateTime < 0 ? LastLapTime : System.Math.Min(BestAlternateTime, LastLapTime);
                    }
                    else
                    {
                        BestMainTime = BestMainTime < 0 ? LastLapTime : System.Math.Min(BestMainTime, LastLapTime);
                    }

                    _branchThisLap = _branchEntered = false;
                    Lap++;
                    CurrentLapTime = 0;
                }

                _nextCheckpoint = (_nextCheckpoint + 1) % Path.Checkpoints.Length;
            }

            // Remember the last good spot on the road (off-road tracks put you back there).
            if (craft.OnTrack && craft.GroundedRays >= 3 && !WrongWay && dist < road.HalfWidth(at) + 1.0f)
            {
                _safeIndex = at;
                _safeOnBranch = _onBranch;
                _flewOff = _missedInFlight > 0.0;
            }

            // Off the road (on the ground, too far from the line, or fallen) for a moment: put it back.
            // Also counts as off: well below the road you're meant to be on (fell short of a jump,
            // or off a high edge onto the ground far below).
            bool below = !roams && pos.Y < road.Points[at].Y - 4.0f && (!Path.OffRoad || craft.GroundedRays == 0 || pos.Y < road.Points[at].Y - LowGround);
            // Or tipped over / stuck on its side against a wall.
            bool flipped = craft.GlobalTransform.Basis.Y.Dot(Vector3.Up) < 0.5f && !craft.OnIceRun && !craft.InPipe && !craft.ThrownOff // up the wall of an ice run is fine, and any way up in a pipe
                && (craft.SincePipe > 3.0f || craft.GroundedRays > 0); // or falling out of one: it comes upright on the way down
            bool stuck = craft.GroundedRays == 0 && craft.LinearVelocity.Length() < 3.0f;
            // Off-road tracks: the ground beside the road is fair game, only wandering
            // far from both routes counts as off.
            bool offGround = !Path.OffRoad && !craft.OnTrack && craft.GroundedRays > 0;
            float far = Path.OffRoad ? road.HalfWidth(at) + OffRoadLimit : Mathf.Max(road.HalfWidth(at) * 2.0f, 22.0f) * 1.6f;
            // Or over the fence in front of the trees, which then keeps the car from driving back.
            bool overFence = Path.OutOfPlay != null && (!_onBranch || dist > road.HalfWidth(at) + 6.0f) && Path.OutOfPlay(pos);
            bool outside = Path.OutOfBounds != null ? Path.OutOfBounds(pos) && !craft.ThrownOff : dist > far;
            bool off = offGround || outside || pos.Y < -10.0f || below || flipped || stuck || overFence;
            if (off)
            {
                OffReason = overFence ? "over the fence" : offGround ? "off the road" : (outside ? $"far ({dist:0} m)" : (below ? "below the road" : (flipped ? "flipped" : (stuck ? "stuck in the air" : "fell"))));
            }
            _offTrack = off ? _offTrack + delta * (exploring ? 0.25 : 1.0) : 0.0; // time to come upright after the fall
            // Into the sea, on a track that has one: no point waiting. The road itself may run under it.
            bool splash = pos.Y < Path.WaterLevel && road.Points[at].Y > Path.WaterLevel;
            if (splash)
            {
                _offTrack = OffTrackTime + 1.0;
            }

            // Fell into the hole of a jump: put it back as soon as it's clearly not going to make it.
            TrackLedge? missedJump = null;
            foreach (TrackLedge ledge in Path.Ledges)
            {
                if (!_onBranch && !exploring && _index > ledge.Lip && _index < ledge.FlightEnd && pos.Y < Mathf.Min(Path.Points[ledge.Land].Y, Path.Points[_index].Y) - JumpMissed)
                {
                    missedJump = ledge;
                    _offTrack = OffTrackTime + 1.0;
                    OffReason = "missed the jump";
                }
            }

            if (fell)
            {
                _offTrack = OffTrackTime + 1.0;
                OffReason = $"fell off {road.Name}";
            }

            // Under the open ground (through a gap in it, or knocked down past it): put it back at once
            // rather than let it drive about out of sight. A road that runs under the land itself, a cave
            // or a tunnel, doesn't count.
            bool under = Path.OffRoad && !fell && !exploring && dist > road.HalfWidth(at) + 2.0f && UnderLand(craft, pos) && !RoadUnderLand(craft, road, at);
            if (under)
            {
                _offTrack = OffTrackTime + 1.0;
                OffReason = "under the ground";
            }

            // An AI car down a crevasse would never find its way out.
            bool hole = crevasse && !Explores;
            if (hole)
            {
                _offTrack = OffTrackTime + 1.0;
                OffReason = "in the crevasse";
            }

            // Off the road for a while, trying to drive and not getting anywhere: lost among the trees.
            bool trying = _started && (craft.Controls.Throttle > 0.3f || craft.Controls.Brake > 0.3f);
            int moved = Path.Wrap(_index - previous + Path.Count / 2) - Path.Count / 2;
            if (roams) _help.Restart();
            bool lost = Path.OutOfPlay != null && !roams && _help.Lost(dist - road.HalfWidth(at), moved, trying ? delta : 0.0, delta);
            if (lost)
            {
                _offTrack = OffTrackTime + 1.0;
                OffReason = "lost";
            }

            // Nose against a wall with the throttle held and not moving: help out too.
            bool jammed = _started && craft.LinearVelocity.Length() < 1.0f && craft.Controls.Throttle > 0.5f;
            _jammed = jammed ? _jammed + delta : 0.0;
            // Trying to drive but going nowhere: rocking back and forth, or holding reverse against something.
            // Not during the countdown, not for a parked car (no throttle or reverse held), and not for a
            // car turning round, which counts as getting somewhere.
            Vector3 heldNose = -craft.GlobalTransform.Basis.Z;
            heldNose.Y = 0.0f;
            if (!trying || _held <= 0.0 || pos.DistanceTo(_heldFrom) > HeldRadius || (heldNose.LengthSquared() > 0.01f && _heldNose.LengthSquared() > 0.01f && heldNose.AngleTo(_heldNose) > HeldTurn))
            {
                _held = trying ? delta : 0.0;
                _heldFrom = pos;
                _heldNose = heldNose;
            }
            else
            {
                _held += delta;
            }
            if (missed)
            {
                _offTrack = OffTrackTime + 1.0;
            }

            float patience = exploring ? 2.5f : 1.0f; // room to turn round down there
            bool held = _held > patience * (Path.OutOfPlay != null && dist > road.HalfWidth(at) + 1.0f ? HeldTimeOffRoad : HeldTime) && !_help.ComingBack;
            if (_offTrack > OffTrackTime || _jammed > JammedTime * patience || held || _putBackAsked)
            {
                _putBackAsked = false;
                _jammed = 0;
                _held = 0;
                _offTrack = 0;
                _wrongTime = 0;
                WrongWay = false;
                LastEvent = _flewOff ? "Flew off the ice: back on the track" : missed ? "Missed a checkpoint: back on the track" : (splash ? "Splash! Back on the track" : (missedJump != null ? $"Missed the jump: be over {missedJump.Value.ClearSpeed} at the edge" : (fell ? $"Fell off {road.Name}: back up you go" : (outside && Path.OutOfBounds != null ? "Out of bounds: back on the track" : under ? "Under the ground: back on the track" : (overFence ? "Over the fence: back on the track" : (lost ? (Path.Scrap ? "Lost in the scrap: back on the track" : Path.Snow ? "Lost in the snow: back on the track" : "Lost in the trees: back on the track") : "Back on the track"))))));
                bool flew = _flewOff;
                _flewOff = false;
                _missedInFlight = 0.0;
                if (Path.OffRoad && (!missed || flew))
                {
                    // Back on the road a little before where you left it, facing the right way.
                    _onBranch = _safeOnBranch;
                    if (_onBranch && _safeIndex - PutBackBehind > 1)
                    {
                        _branchIndex = _safeIndex - PutBackBehind;
                        _index = Path.BranchToMain(_branchIndex);
                        return Path.Branch.SpawnTransform(_branchIndex);
                    }

                    _onBranch = false;
                    int from = _safeOnBranch ? Path.BranchFrom : _safeIndex;
                    _index = Path.Wrap(from - PutBackBehind);
                    foreach (TrackLedge ledge in Path.Ledges)
                    {
                        if (_index > ledge.RunUp && _index <= ledge.Land) _index = ledge.RunUp; // room to reach the speed the jump takes
                    }

                    _safeIndex = _index;
                    return Path.SpawnTransform(_index);
                }

                int cp = Path.Checkpoints[_lastCheckpoint];
                _index = cp;
                _onBranch = _lastCheckpointOnBranch;
                if (_onBranch)
                {
                    _branchIndex = Path.MainToBranch(cp);
                    return Path.Branch.SpawnTransform(_branchIndex);
                }

                foreach (TrackLedge ledge in Path.Ledges)
                {
                    // Not on the run-up to a jump: too close to reach the speed it takes.
                    if (cp > ledge.RunUp && cp <= ledge.Land)
                    {
                        cp = _index = ledge.RunUp;
                    }
                }

                return Path.SpawnTransform(cp);
            }

            return null;
        }

        /// <summary>Does the road run under the land here, or a few metres on or back? At the mouth of a cave a car is still under its rim.</summary>
        private static bool RoadUnderLand(HoverCraft craft, TrackPath road, int at)
        {
            for (int by = -6; by <= 6; by += 6)
            {
                if (UnderLand(craft, road.Points[road.Wrap(at + by)] + Vector3.Up * 1.5f)) return true;
            }

            return false;
        }

        /// <summary>Is there open ground (the land beside the road) above this point?</summary>
        private static bool UnderLand(HoverCraft craft, Vector3 from)
        {
            var ray = PhysicsRayQueryParameters3D.Create(from, from + Vector3.Up * 80.0f, TrackBuilder.RoadLayer);
            ray.HitBackFaces = true;
            var hit = craft.GetWorld3D().DirectSpaceState.IntersectRay(ray);
            return hit.Count > 0 && hit["collider"].AsGodotObject() is Node node && node.IsInGroup(TrackBuilder.OffRoadGroup);
        }

        private const float JumpMissed = 7.0f; // metres below the far edge of a jump, or below the road beyond it

        private const float FallenOff = 5.0f;  // metres below a raised road that count as fallen off it
        private const float ThrownOff = 8.0f;  // metres past its edge, in the air, that count too
        private const int FallMargin = 20;     // samples at each end of it that are still beside the main road

        // Off-road tracks.
        private const float ReacquireDistance = 25.0f; // metres past the road edge before searching the whole lap
        public const float OffRoadLimit = 90.0f;       // metres past the road edge that count as off
        public const float SolidPast = OffRoadLimit + 20.0f; // open ground stays solid this far past the road edge, so you're put back before it ends
        private const float BankRoom = 12.0f;          // metres past the foot of a side bank, and up or down, that still count as on it
        private const float LowGround = 10.0f;         // this far below the road, even on the ground, counts as off
        private const int PutBackBehind = 8;           // samples (2 m each) behind where you left the road
        private const float TightGateMargin = 14.0f;   // the same for the middle of a tight bend: room to clip it, not to cut it
        private const float GateMargin = 35.0f;        // how far past the road edge a checkpoint still counts

        /// <summary>Did the craft go through checkpoint sample cp (on the road, or close beside it)?</summary>
        private bool ThroughGate(int cp, Vector3 pos)
        {
            Vector3 offset = pos - Path.Points[cp];
            float across = Mathf.Abs(offset.Dot(Path.Rights[cp]));
            float along = Mathf.Abs(offset.Dot(Path.Tangents[cp]));
            // Round a tight bend the inside is the short way: only a clip of it counts. Running wide is no gain.
            float margin = !Path.TightGates.Contains(cp) ? GateMargin : (offset.Dot(Path.Rights[cp]) * Path.BendAt(cp) > 0.0f ? TightGateMargin : OffRoadLimit);
            return across <= Path.HalfWidth(cp) + margin && along <= 30.0f;
        }

        /// <summary>Find the nearest sample of either route to pos, anywhere round the lap.</summary>
        private void Reacquire(Vector3 pos)
        {
            float best = float.MaxValue;
            for (int i = 0; i < Path.Count; i++)
            {
                float d = Path.Points[i].DistanceSquaredTo(pos);
                if (d < best)
                {
                    best = d;
                    _index = i;
                    _onBranch = false;
                }
            }

            if (Path.Branch != null)
            {
                for (int k = 2; k < Path.Branch.Count - 2; k++)
                {
                    if (Path.Branch.FallPutsBack && pos.Y < Path.Branch.Points[k].Y - FallenOff) continue; // under it, not on it
                    float d = Path.Branch.Points[k].DistanceSquaredTo(pos);
                    if (d < best)
                    {
                        best = d;
                        _branchIndex = k;
                        _onBranch = true;
                        _index = Path.BranchToMain(k);
                    }
                }
            }
        }

        private void UpdateWrongWay(HoverCraft craft, TrackPath road, int at, double delta)
        {
            if (craft.GroundedRays == 0)
            {
                return; // in the air: keep whatever it was
            }

            Vector3 up = road.Ups[at];
            Vector3 along = road.Tangents[at];
            Vector3 velocity = craft.LinearVelocity;
            velocity -= up * velocity.Dot(up);
            Vector3 nose = -craft.GlobalTransform.Basis.Z;
            nose -= up * nose.Dot(up);
            float speed = velocity.Length();
            float noseHeading = nose.LengthSquared() > 0.01f ? nose.Normalized().Dot(along) : 1.0f;
            // Moving: go by the direction of travel, but not while reversing with the
            // nose still pointing the right way. Slow or stopped: go by the nose.
            float heading = speed > WrongWaySpeed
                ? Mathf.Max(velocity.Normalized().Dot(along), noseHeading > 0.3f ? 1.0f : -1.0f)
                : noseHeading;

            if (heading < -0.5f)
            {
                _wrongTime += delta;
            }
            else if (heading > 0.2f)
            {
                _wrongTime = 0;
            }

            WrongWay = _wrongTime > WrongWayDelay;
        }

        private static int Nearest(TrackPath path, int from, Vector3 pos)
        {
            int best = path.Wrap(from);
            float bestDist = float.MaxValue;
            for (int k = -10; k <= 30; k++)
            {
                int i = path.Wrap(from + k);
                float d = path.Points[i].DistanceSquaredTo(pos);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }

            return best;
        }

        /// <summary>How far to the side of a road's own lane a point is: under 1 is on it.</summary>
        private static float Beside(TrackPath path, int i, Vector3 pos)
        {
            return Mathf.Abs((pos - path.Points[i]).Dot(path.Rights[i])) / path.HalfWidth(i);
        }

        private bool Passed(int from, int to, int target)
        {
            int n = Path.Count;
            int forward = ((to - from) % n + n) % n;
            if (forward == 0 || forward > n / 2)
            {
                return false;
            }

            int toTarget = ((target - from) % n + n) % n;
            return toTarget > 0 && toTarget <= forward;
        }
    }
}
