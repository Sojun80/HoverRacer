using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The energy bar. Holding the boost button spends it; it comes back slowly by
    /// itself, and faster from slides that earn a drift boost. Only boosting uses it today.
    /// </summary>
    public sealed class EnergyTank
    {
        /// <summary>How full it is, 0 to 1.</summary>
        public float Level { get; private set; } = 1.0f;

        /// <summary>True while the boost is on. It stays on through the air, where nothing is spent.</summary>
        public bool Boosting { get; private set; }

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
        }

        /// <summary>Pay in a slide's share.</summary>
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
        /// </summary>
        public void Step(EnergyTuning e, bool pressed, bool allowed, bool pushing, float dt)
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
            if (!Boosting)
            {
                Level = e.RefillTime > 0.0f ? Mathf.Min(1.0f, Level + dt / e.RefillTime) : Level;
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
