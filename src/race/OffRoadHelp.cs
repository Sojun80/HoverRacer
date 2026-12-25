using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Off the road on an open track: says when a car needs help to get back into the race. Two cases:
    /// it is over the fence, where the fence keeps it from driving back, or it has been off the road for
    /// a while without getting on round the lap or nearer the road (lost). Driving along beside the road,
    /// or cutting a corner, never counts.
    /// </summary>
    public class OffRoadHelp
    {
        private const double LostTime = 5.0;    // seconds off the road without any headway
        private const int HeadwayOnward = 15;   // samples (2 m each) further round the lap that count as headway
        private const float HeadwayBack = 8.0f; // metres nearer the road that count too
        private const float BackSpeed = 4.0f;   // m/s toward the road that count as driving back to it

        private double _lost;
        private int _onward;       // the furthest round the lap it has been since it left the road, in samples
        private int _mark;         // and where it was when it last made headway
        private float _furthest;   // the furthest from the road since then
        private float _past;       // metres past the edge last tick
        private bool _off;

        /// <summary>On its way back to the road right now: no help needed for the moment.</summary>
        public bool ComingBack { get; private set; }

        /// <summary>
        /// One tick. past: metres past the edge of the road. moved: samples gone round the lap this tick.
        /// trying: the part of the tick spent trying to drive; a parked car isn't lost. Returns true once the car is lost.
        /// </summary>
        public bool Lost(float past, int moved, double trying, double delta)
        {
            ComingBack = _off && _past - past > BackSpeed * delta;
            _past = past;
            if (past < 1.0f)
            {
                _off = false;
                _lost = 0;
                return false;
            }

            if (!_off || Mathf.Abs(moved) > 25) // just left the road, or cut across to another part of the lap
            {
                _off = true;
                _lost = 0;
                moved = 0;
                _onward = 0;
                _mark = 0;
                _furthest = past;
            }

            _onward += moved;
            _furthest = Mathf.Max(_furthest, past);
            _lost += trying;
            if (_onward >= _mark + HeadwayOnward)
            {
                _mark = _onward;
                _furthest = past;
                _lost = 0;
            }
            else if (past < _furthest - HeadwayBack)
            {
                _furthest = past;
                _lost = 0;
            }

            return _lost > LostTime && !ComingBack;
        }

        public void Restart()
        {
            _off = false;
            _lost = 0;
            ComingBack = false;
        }
    }
}
