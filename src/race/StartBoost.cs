using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The timed start: press the gas halfway between 2 and 1 on the countdown, keep it down until
    /// green, and the race starts with more energy. The closer to boost_at seconds before GO, the
    /// more. Only the first press counts, so mashing the gas never beats timing it. Gas that was
    /// already down when the count began isn't a press yet: let go of it in time and you still
    /// have yours. The numbers are in [start] in craft.cfg.
    /// </summary>
    public sealed class StartBoost
    {
        // How far down the gas counts as pressed, and how far up as let go. A trigger takes a moment to travel.
        private const float Down = 0.3f, Up = 0.15f;

        /// <summary>What to tell the player, or "" for nothing.</summary>
        public string Words { get; private set; } = "";
        /// <summary>Whether that is good news.</summary>
        public bool Good { get; private set; }
        /// <summary>Goes up with every new message, for the HUD and the sound.</summary>
        public int Messages { get; private set; }
        /// <summary>A bonus is set, and paid if the gas stays down until GO.</summary>
        public bool Holding { get; private set; }
        /// <summary>The bonus set by the press, as a share of the energy bar.</summary>
        public float Bonus { get; private set; }

        private bool _first, _down, _fromBefore, _used;

        /// <summary>A new countdown.</summary>
        public void Begin()
        {
            Words = "";
            Holding = _down = _fromBefore = _used = false;
            Bonus = 0.0f;
            _first = true;
        }

        /// <summary>The share of the energy bar for a press this many seconds before GO. 0 outside the window.</summary>
        public static float Worth(CraftTuning t, float left)
        {
            float off = Mathf.Abs(left - t.StartBoostAt) / t.StartBoostWindow;
            return off > 1.0001f ? 0.0f : Mathf.Lerp(t.StartBoostEnergy, Mathf.Min(t.StartBoostEdge, t.StartBoostEnergy), Mathf.Min(off, 1.0f));
        }

        /// <summary>One physics tick of the countdown: how far down the gas is, and the seconds left until GO.</summary>
        public void Tick(CraftTuning t, float gas, float left)
        {
            bool was = _down;
            _down = gas > (was ? Up : Down);
            if (_first)
            {
                _first = false;
                _fromBefore = was = _down;
            }

            if (Holding && !_down)
            {
                Holding = false;
                Bonus = 0.0f;
                Say("LET GO TOO SOON", false);
            }

            if (_used) return;
            if (_fromBefore)
            {
                if (!_down)
                {
                    _fromBefore = false;
                }
                else if (left < t.StartBoostAt + t.StartBoostWindow)
                {
                    _used = true;
                    TellTooEarly(t);
                }
            }
            else if (_down && !was)
            {
                _used = true;
                Bonus = Worth(t, left);
                Holding = Bonus > 0.0f;
                if (Holding) Say($"+{Percent(Bonus)}%  HOLD IT", true);
                else if (left > t.StartBoostAt) TellTooEarly(t);
                else if (t.StartBoostEnergy > 0.0f) Say("TOO LATE", false);
            }
        }

        /// <summary>GO: the share of the energy bar that was earned.</summary>
        public float Go()
        {
            if (!Holding) return 0.0f;
            Holding = false;
            Say($"START BOOST +{Percent(Bonus)}%", true);
            return Bonus;
        }

        private static int Percent(float share) => Mathf.RoundToInt(share * 100.0f);

        private void TellTooEarly(CraftTuning t)
        {
            if (t.StartBoostEnergy > 0.0f) Say("TOO EARLY", false);
        }

        private void Say(string words, bool good)
        {
            Words = words;
            Good = good;
            Messages++;
        }
    }
}
