using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The energy bar. Holding the boost button spends it. It comes back slowly by itself, and
    /// faster while the car is near its full speed. Slides give none: they pay in drift boost.
    /// Only boosting uses it today.
    /// </summary>
    public sealed class EnergyTank
    {
        /// <summary>How full it is, 0 to 1.</summary>
        public float Level { get; private set; } = 1.0f;

        /// <summary>Nothing more fits: whatever comes in now is lost until some is spent.</summary>
        public bool Full => Level >= 1.0f;

        /// <summary>True while the boost is on. It stays on through the air, where nothing is spent.</summary>
        public bool Boosting { get; private set; }

        /// <summary>True while the car's speed is filling it, for the HUD.</summary>
        public bool FillingFast { get; private set; }

        /// <summary>Goes up each time the boost runs dry or is asked for with too little left, for the HUD and sound.</summary>
        public int Refusals { get; private set; }

        private bool _waitForRelease;

        public void Refill(EnergyTuning e)
        {
            Level = e.StartLevel;
            Boosting = false;
        }

        /// <summary>Show what another PC says about its own car.</summary>
        public void Show(float level, bool boosting)
        {
            Level = level;
            Boosting = boosting;
            FillingFast = false;
        }

        /// <summary>Put some in at once. Nothing in the game does today, only the tests.</summary>
        public void Earn(float share)
        {
            Level = Mathf.Min(1.0f, Level + share);
        }

        /// <summary>Ignore the button until it is let go (it may still be down from picking something in a menu).</summary>
        public void WaitForRelease()
        {
            _waitForRelease = true;
        }

        /// <summary>
        /// One physics tick. allowed: boosting makes sense here (not held on the line,
        /// braking or off the road). pushing: the craft is on the ground, so the boost does something.
        /// fast: at or over fast_share of the car's full speed, however it got there.
        /// </summary>
        public void Step(EnergyTuning e, bool pressed, bool allowed, bool pushing, bool fast, float dt)
        {
            if (!pressed)
            {
                _waitForRelease = false;
            }

            bool wanted = pressed && allowed && !_waitForRelease;
            if (wanted && !Boosting && Level < e.MinStart)
            {
                Refuse();
                wanted = false;
            }

            Boosting = wanted;
            FillingFast = !Boosting && fast && e.FastRefillTime > 0.0f && Level < 1.0f;
            if (!Boosting)
            {
                float fill = (e.RefillTime > 0.0f ? dt / e.RefillTime : 0.0f) + (FillingFast ? dt / e.FastRefillTime : 0.0f);
                Level = Mathf.Min(1.0f, Level + fill);
            }
            else if (pushing)
            {
                Level -= dt / e.BoostTime;
                if (Level <= 0.0f)
                {
                    Level = 0.0f;
                    Refuse();
                }
            }
        }

        // Out of energy: off until the button is let go, so holding it down doesn't stutter.
        private void Refuse()
        {
            Boosting = false;
            _waitForRelease = true;
            Refusals++;
        }
    }
}
