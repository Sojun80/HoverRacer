using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The energy bar. Holding the boost button spends it. It comes back slowly by itself, and
    /// faster while the car is near its full speed. Braking for a corner pays some too: what the brake
    /// takes off is put aside, and goes into the bar as the car turns. Slides give none: they pay in drift boost.
    /// Only boosting uses it today.
    /// </summary>
    public sealed class EnergyTank
    {
        private const float CornerFrom = 15.0f; // degrees one way before a turn counts as a corner
        private const float PayOver = 40.0f;    // and the most a corner can pay is paid over this many more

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

        /// <summary>Put aside by braking, as a share of the bar: a corner pays it out, a straight lets it fade.</summary>
        public float Aside { get; private set; }

        /// <summary>True while a corner is paying out what braking put aside, for the HUD.</summary>
        public bool Paying { get; private set; }

        /// <summary>All that braking has put in the bar so far, for the tests.</summary>
        public float Braked { get; private set; }

        /// <summary>How hard the boost pushes now, as a share of its usual push: more in the first moment.</summary>
        public float Strength { get; private set; } = 1.0f;

        private bool _waitForRelease;
        private float _boosted;    // seconds of this boost so far
        private float _turned;     // degrees turned one way lately
        private float _sinceBrake; // seconds

        public void Refill(EnergyTuning e)
        {
            Level = e.StartLevel;
            Boosting = false;
            Aside = _turned = 0.0f;
            Paying = false;
        }

        /// <summary>Show what another PC says about its own car.</summary>
        public void Show(float level, bool boosting)
        {
            Level = level;
            Boosting = boosting;
            FillingFast = false;
            Aside = 0.0f;
            Paying = false;
        }

        /// <summary>Put some in at once: what a well timed start is worth.</summary>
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
        /// One physics tick. allowed: boosting makes sense here (not held on the line
        /// or braking). pushing: the craft is on the ground, so the boost does something.
        /// fast: at or over fast_share of the car's full speed, however it got there.
        /// fills: false on the start line, so everyone leaves it with the same.
        /// </summary>
        public void Step(EnergyTuning e, bool pressed, bool allowed, bool pushing, bool fast, bool fills, float dt)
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

            _boosted = wanted ? (Boosting ? _boosted + dt : 0.0f) : 0.0f;
            Boosting = wanted;
            // The kick at the start spends as much more as it pushes more, so tapping the button gains nothing.
            Strength = 1.0f + (e.KickTime > 0.0f ? e.Kick * Mathf.Clamp(1.0f - _boosted / e.KickTime, 0.0f, 1.0f) : 0.0f);
            FillingFast = !Boosting && fills && fast && e.FastRefillTime > 0.0f && Level < 1.0f;
            if (!Boosting)
            {
                float fill = !fills ? 0.0f : e.RefillShare * ((e.RefillTime > 0.0f ? dt / e.RefillTime : 0.0f) + (FillingFast ? dt / e.FastRefillTime : 0.0f));
                Level = Mathf.Min(1.0f, Level + fill);
            }
            else if (pushing)
            {
                Level -= dt * Strength / e.BoostTime;
                if (Level <= 0.0f)
                {
                    Level = 0.0f;
                    Refuse();
                }
            }
        }

        /// <summary>
        /// One physics tick of braking. slowed: metres a second the brake really took off this tick, on the road and
        /// from a good speed, or 0. turned: degrees the car's direction of travel changed, with its sign.
        /// </summary>
        public void Brake(EnergyTuning e, float slowed, float turned, float dt)
        {
            Paying = false;
            if (Boosting || e.BrakeGain * e.RefillShare <= 0.0f)
            {
                Aside = _turned = 0.0f;
                return;
            }

            float most = e.BrakeMost * e.RefillShare;
            _sinceBrake = slowed > 0.0f ? 0.0f : _sinceBrake + dt;
            Aside = Mathf.Min(most, Aside + slowed * e.BrakeGain * e.RefillShare);
            if (_sinceBrake > e.BrakeKeep) Aside = Mathf.MoveToward(Aside, 0.0f, dt * most); // no corner came

            // Weaving down a straight turns back and forth and never adds up to a corner.
            _turned = turned * _turned < 0.0f ? turned : _turned * Mathf.Exp(-dt / 2.0f) + turned;
            if (Aside <= 0.0f || Mathf.Abs(_turned) < CornerFrom) return;
            float paid = Mathf.Min(Aside, most * Mathf.Abs(turned) / PayOver);
            Paying = paid > 0.0f && Level < 1.0f;
            Aside -= paid;
            Braked += Mathf.Min(paid, 1.0f - Level);
            Level = Mathf.Min(1.0f, Level + paid);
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
