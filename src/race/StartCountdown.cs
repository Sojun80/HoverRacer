namespace HoverRacer
{
    /// <summary>
    /// GET READY and the 3, 2, 1, GO before a time trial lap or a race. Plain timing only: Main holds the
    /// craft and the lap clock while it runs, the HUD and the start lights show it.
    /// </summary>
    public class StartCountdown
    {
        /// <summary>Lights lit so far (0 to 3) while counting; 0 during GET READY, 3 at the last step before GO.</summary>
        public int Lit { get; private set; }
        /// <summary>True from Begin until GO.</summary>
        public bool Counting { get; private set; }
        /// <summary>True for a moment after GO, while "GO!" shows.</summary>
        public bool ShowingGo => !Counting && _goLeft > 0.0;
        /// <summary>0 to 1 through the current step (for the number's pop).</summary>
        public float StepProgress => _part > 0.0 ? (float)System.Math.Max(0.0, 1.0 - _left / _part) : 0.0f;
        /// <summary>Seconds until GO while counting.</summary>
        public double SecondsLeft => Counting ? _left + (Steps - Lit) * _step : 0.0;
        /// <summary>0 to 1 through the GO message, for fading it.</summary>
        public float GoProgress => _goTime > 0.0 ? (float)(1.0 - _goLeft / _goTime) : 1.0f;
        public const int Steps = 3;

        private double _step, _left, _goTime, _goLeft;
        private double _part; // how long the step showing now lasts: _step, or GET READY's own time

        /// <summary>Start counting: GET READY for readyTime seconds (0 = leave it out), three steps of stepTime seconds each, then GO.</summary>
        public void Begin(double stepTime, double goTime, double readyTime)
        {
            _step = System.Math.Max(stepTime, 0.05);
            _goTime = goTime;
            Lit = readyTime > 0.0 ? 0 : 1;
            _left = _part = Lit == 0 ? readyTime : _step;
            _goLeft = 0.0;
            Counting = true;
        }

        public void Stop()
        {
            Counting = false;
            _goLeft = 0.0;
            Lit = 0;
        }

        /// <summary>
        /// Count down to a set moment, for a start that several PCs share. Call every tick with the
        /// seconds left instead of Begin and Update. Returns true on the tick that GO happens.
        /// </summary>
        public bool CountTo(double left, double stepTime, double goTime, double readyTime)
        {
            if (left > 0.0)
            {
                _step = System.Math.Max(stepTime, 0.05);
                _goTime = goTime;
                _goLeft = 0.0;
                int steps = (int)System.Math.Ceiling(left / _step); // whole steps still to go
                Lit = steps > Steps ? 0 : Steps + 1 - steps;
                _left = left - (Steps - Lit) * _step;
                _part = Lit == 0 ? readyTime : _step;
                Counting = true;
                return false;
            }

            if (!Counting)
            {
                return false;
            }

            Counting = false;
            Lit = Steps;
            _goLeft = _goTime;
            return true;
        }

        /// <summary>Advance the clock. Returns true on the tick that GO happens.</summary>
        public bool Update(double delta)
        {
            if (!Counting)
            {
                _goLeft = System.Math.Max(0.0, _goLeft - delta);
                return false;
            }

            _left -= delta;
            if (_left > 0.0)
            {
                return false;
            }

            if (Lit < Steps)
            {
                Lit++;
                _left += _step;
                _part = _step;
                return false;
            }

            Counting = false;
            _goLeft = _goTime;
            return true;
        }

        /// <summary>The big words on screen: GET READY, 3, 2, 1, then GO!</summary>
        public string Text => Counting ? (Lit > 0 ? (Steps + 1 - Lit).ToString() : "GET READY") : (ShowingGo ? "GO!" : "");
    }
}
