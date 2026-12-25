using Godot;

namespace HoverRacer
{
    /// <summary>
    /// In a race that asks for laps by the alternate route: how many are done, under the times
    /// in the top right, with a checkmark once that's all of them. On a lap that has to go that way
    /// it says so across the screen as the lap starts and again before the fork, and tells you
    /// when a lap didn't count.
    /// </summary>
    public partial class AlternatePrompt : Control
    {
        private const double StartTime = 5.0, MissedTime = 3.5, PopTime = 1.2;
        private const float WarnSeconds = 6.0f, WarnAtLeast = 250.0f; // before the fork, in time or metres, whichever is further
        private static readonly Color Green = new Color(0.3f, 1.0f, 0.45f); // the alternate routes' own colour
        private static readonly Color Amber = new Color(1.0f, 0.8f, 0.2f);
        private static readonly Color Red = new Color(1.0f, 0.42f, 0.32f);
        private static readonly Color Ink = new Color(0.95f, 0.97f, 1.0f);

        private Race _race;
        private int _lap, _done, _notCounted;
        private bool _wasMissed;
        private double _start, _missed, _pop, _time;

        public void SetRace(Race race)
        {
            _race = race;
            _lap = 1;
            _done = _notCounted = 0;
            _wasMissed = false;
            _start = _missed = _pop = 0.0;
            Visible = race?.Player != null && race.Player.Laps.AlternateNeeded > 0;
        }

        public override void _Process(double delta)
        {
            if (!Visible || !IsInstanceValid(_race))
            {
                return;
            }

            LapTimer laps = _race.Player.Laps;
            _time += delta;
            _start -= delta;
            _missed -= delta;
            _pop -= delta;
            if (laps.Lap != _lap || laps.LapsNotCounted != _notCounted)
            {
                _start = laps.MustTakeAlternate ? StartTime : 0.0;
                _missed = 0.0;
            }

            if (laps.MissedAlternate && !_wasMissed) _missed = MissedTime;
            if (laps.AlternateDone > _done) _pop = PopTime;
            (_lap, _done, _wasMissed) = (laps.Lap, laps.AlternateDone, laps.MissedAlternate);
            if (laps.LapsNotCounted != _notCounted)
            {
                _notCounted = laps.LapsNotCounted;
                _refused = true;
            }
            else if (_start <= 0.0)
            {
                _refused = false;
            }

            QueueRedraw();
        }

        private bool _refused; // the lap starting now is one to drive again

        public override void _Draw()
        {
            if (!IsInstanceValid(_race) || _race.Player == null)
            {
                return;
            }

            Racer me = _race.Player;
            LapTimer laps = me.Laps;
            Font font = ThemeDB.FallbackFont;
            Count(font, laps, me.Finished);
            if (me.Finished || !_race.Started || laps.WrongWay)
            {
                return;
            }

            bool right = laps.ForkOnRight;
            string side = right ? "right" : "left";
            float toFork = laps.ToFork;
            bool near = laps.MustTakeAlternate && !laps.OnAlternateRoute && toFork > 0.0f
                && toFork < Mathf.Max(WarnAtLeast, me.Craft.LinearVelocity.Length() * WarnSeconds);
            if (near)
            {
                Banner(font, $"ALTERNATE ROUTE: KEEP {side.ToUpper()}", $"{_race.Track.Branch.Name}   ·   {Mathf.CeilToInt(toFork / 10.0f) * 10} m", Green, right ? 1 : -1);
            }
            else if (laps.MissedAlternate && _missed > 0.0)
            {
                Banner(font, "YOU MISSED THE ALTERNATE ROUTE", "This lap won't count", Red, 0);
            }
            else if (laps.MustTakeAlternate && _start > 0.0)
            {
                if (_refused) Banner(font, $"LAP {laps.Lap} DIDN'T COUNT", $"Drive it again by the alternate route: it's on the {side}", Red, 0);
                else Banner(font, "TAKE THE ALTERNATE ROUTE THIS LAP", $"It's on the {side}. Skip it and the lap won't count", Amber, 0);
            }
        }

        /// <summary>ALT 0/1 under the times, with a checkmark when it's done.</summary>
        private void Count(Font font, LapTimer laps, bool finished)
        {
            const int size = 38;
            bool all = laps.AlternateDone >= laps.AlternateNeeded, must = laps.MustTakeAlternate && !finished;
            float pop = Mathf.Max(0.0f, (float)(_pop / PopTime)), beat = 0.85f + 0.15f * Mathf.Cos((float)_time * Mathf.Tau * 1.3f);
            Color color = laps.MissedAlternate ? Red : (must ? new Color(Amber, beat) : (all ? Green : Ink.Lerp(Green, pop)));
            float right = Size.X - 24.0f, y = 236.0f;
            if (all)
            {
                var mark = new[] { new Vector2(right - 32.0f, y - 14.0f), new Vector2(right - 20.0f, y - 2.0f), new Vector2(right, y - 28.0f) };
                DrawPolyline(mark, new Color(0, 0, 0, 0.8f), 12.0f, true);
                DrawPolyline(mark, color, 6.0f, true);
                right -= 46.0f;
            }

            string count = $"{laps.AlternateDone}/{laps.AlternateNeeded}";
            int big = Mathf.RoundToInt(size * (1.0f + 0.4f * pop * pop));
            right -= Width(font, count, big);
            Write(font, new Vector2(right, y), count, big, color);
            Write(font, new Vector2(right - 12.0f - Width(font, "ALT", 28), y), "ALT", 28, color);
            string say = laps.MissedAlternate ? "THIS LAP WON'T COUNT" : (must ? "NEEDED THIS LAP" : "");
            if (say.Length > 0) Write(font, new Vector2(Size.X - 24.0f - Width(font, say, 20), y + 28.0f), say, 20, color);
        }

        /// <summary>Two lines in a box above the road, with arrows at the side to steer to: 1 right, -1 left, 0 none.</summary>
        private void Banner(Font font, string title, string words, Color color, int arrows)
        {
            float scale = Mathf.Min(Size.Y / 900.0f, 1.6f);
            int big = Mathf.RoundToInt(46.0f * scale), small = Mathf.RoundToInt(26.0f * scale);
            float room = arrows == 0 ? 0.0f : 120.0f * scale;
            float wide = Mathf.Max(Width(font, title, big), Width(font, words, small)) + 60.0f * scale;
            var box = new Rect2((Size.X - wide) * 0.5f, Size.Y * 0.205f, wide, 112.0f * scale);
            var back = new Rect2(box.Position - new Vector2(arrows < 0 ? room : 0.0f, 0.0f), box.Size + new Vector2(room, 0.0f));
            DrawRect(back, new Color(0.02f, 0.04f, 0.05f, 0.72f));
            DrawRect(back, color, false, 4.0f * scale);
            Write(font, new Vector2((Size.X - Width(font, title, big)) * 0.5f, box.Position.Y + 55.0f * scale), title, big, color);
            Write(font, new Vector2((Size.X - Width(font, words, small)) * 0.5f, box.Position.Y + 94.0f * scale), words, small, Ink);
            for (int k = 0; k < 3 && arrows != 0; k++)
            {
                // Three arrowheads that light up one after the other, toward the fork.
                float lit = 0.35f + 0.65f * Mathf.Max(0.0f, 1.0f - Mathf.PosMod((float)_time * 2.5f - k * 0.33f, 1.0f) * 1.6f);
                var tip = new Vector2((arrows > 0 ? box.End.X : box.Position.X) + arrows * (22.0f + 34.0f * k) * scale, box.Position.Y + 56.0f * scale);
                Vector2 wing = new Vector2(-arrows * 24.0f, 30.0f) * scale;
                DrawPolyline(new[] { tip + wing, tip, tip + new Vector2(wing.X, -wing.Y) }, new Color(color, lit), 9.0f * scale, true);
            }
        }

        private static float Width(Font font, string text, int size) => font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;

        private void Write(Font font, Vector2 at, string text, int size, Color color)
        {
            DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, Mathf.Max(6, size / 9), new Color(0, 0, 0, 0.8f * color.A));
            DrawString(font, at, text, HorizontalAlignment.Left, -1, size, color);
        }
    }
}
