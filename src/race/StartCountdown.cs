namespace HoverRacer
{
    /// <summary>
    /// The 3, 2, 1, GO before a time trial lap. Plain timing only: Main holds the
    /// craft and the lap clock while it runs, the HUD and the start lights show it.
    /// </summary>
    public class StartCountdown
    {
        /// <summary>Lights lit so far (0 to 3) while counting; 3 at the last step before GO.</summary>
        public int Lit { get; private set; }
        /// <summary>True from Begin until GO.</summary>
        public bool Counting { get; private set; }
        /// <summary>True for a moment after GO, while "GO!" shows.</summary>
        public bool ShowingGo => !Counting && _goLeft > 0.0;
        /// <summary>0 to 1 through the current step (for the number's pop).</summary>
        public float StepProgress => _step > 0.0 ? (float)(1.0 - _left / _step) : 0.0f;
        /// <summary>0 to 1 through the GO message, for fading it.</summary>
        public float GoProgress => _goTime > 0.0 ? (float)(1.0 - _goLeft / _goTime) : 1.0f;
        public const int Steps = 3;

        private double _step, _left, _goTime, _goLeft;

        /// <summary>Start counting: three steps of stepTime seconds each, then GO.</summary>
        public void Begin(double stepTime, double goTime)
        {
            _step = System.Math.Max(stepTime, 0.05);
            _goTime = goTime;
            _left = _step;
            _goLeft = 0.0;
            Lit = 1;
            Counting = true;
        }

        public void Stop()
        {
            Counting = false;
            _goLeft = 0.0;
            Lit = 0;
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
                return false;
            }

            Counting = false;
            _goLeft = _goTime;
            return true;
        }

        /// <summary>The big number on screen: 3, 2, 1, then GO!</summary>
        public string Text => Counting ? (Steps + 1 - Lit).ToString() : (ShowingGo ? "GO!" : "");
    }
}
