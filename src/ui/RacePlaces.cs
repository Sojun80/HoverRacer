using Godot;
using System.Collections.Generic;
using System.Linq;

namespace HoverRacer
{
    /// <summary>
    /// Your place in the race, big in the bottom right corner, with everyone's order and
    /// gaps above it. When you cross the line for the last time it says so across the screen.
    /// </summary>
    public partial class RacePlaces : Control
    {
        private const double PopTime = 0.7, FinishTime = 2.6;
        private static readonly Color Ink = new Color(0.95f, 0.97f, 1.0f);
        private static readonly Color Gold = new Color(1.0f, 0.85f, 0.2f);
        private static readonly Color Lost = new Color(1.0f, 0.45f, 0.35f);

        private Race _race;
        private int _place;
        private double _pop, _finish;
        private bool _better;

        /// <summary>Words to show when the network is struggling, or "".</summary>
        public string Trouble { get; set; } = "";

        public void SetRace(Race race)
        {
            _race = race;
            _place = race?.Player?.Place ?? 0;
            _pop = _finish = 0.0;
            Trouble = "";
            Visible = race != null;
        }

        public override void _Process(double delta)
        {
            if (_race == null || !IsInstanceValid(_race))
            {
                return;
            }

            _pop = Mathf.Max(0.0, _pop - delta);
            Racer me = _race.Player;
            if (me != null)
            {
                if (me.Place != _place)
                {
                    _better = me.Place < _place;
                    _place = me.Place;
                    _pop = _race.Started ? PopTime : 0.0;
                }

                _finish = me.Finished ? _finish + delta : 0.0;
            }

            QueueRedraw();
        }

        public override void _Draw()
        {
            if (_race == null || !IsInstanceValid(_race))
            {
                return;
            }

            Font font = ThemeDB.FallbackFont;
            Racer me = _race.Player;
            if (Trouble.Length > 0)
            {
                Middle(font, Trouble, Size.Y * 0.2f, 30, Lost);
            }

            if (me != null)
            {
                BigPlace(font, me);
            }

            Order(font, me);
            if (me is { Finished: true } && _finish < FinishTime)
            {
                float fade = Mathf.Clamp((float)(_finish / 0.15), 0.0f, 1.0f);
                Middle(font, me.Place == 1 ? "YOU WIN!" : "FINISH", Size.Y * 0.36f, 104, new Color(me.Place == 1 ? Gold : Ink, fade));
                Middle(font, $"{Race.Ordinal(me.Place)} PLACE   ·   {Main.FormatTime(me.FinishTime)}", Size.Y * 0.36f + 58.0f, 38, new Color(Ink, fade));
            }
        }

        private void BigPlace(Font font, Racer me)
        {
            float pop = (float)(_pop / PopTime);
            Color color = Ink.Lerp(_better ? Gold : Lost, Mathf.Min(1.0f, pop * 1.6f));
            string place = me.Place.ToString(), ending = Race.Ordinal(me.Place)[place.Length..];
            int size = Mathf.RoundToInt(128.0f * (1.0f + 0.25f * pop * pop));
            float y = Size.Y - 34.0f, right = Size.X - 24.0f;
            string of = $"/ {_race.Racers.Count(r => !r.Left)}";
            float ofWidth = Width(font, of, 34), placeWidth = Width(font, place, size);
            Write(font, new Vector2(right - ofWidth, y), of, 34, new Color(Ink, 0.8f));
            Write(font, new Vector2(right - ofWidth, y - 52.0f), ending, 40, color);
            Write(font, new Vector2(right - ofWidth - 10.0f - placeWidth, y), place, size, color);
        }

        /// <summary>Everyone in order, with how far each is behind you or ahead of you.</summary>
        private void Order(Font font, Racer me)
        {
            IReadOnlyList<Racer> order = _race.Standings;
            const float row = 27.0f, wide = 236.0f;
            float left = Size.X - 24.0f - wide, top = Size.Y - 200.0f - row * order.Count;
            double mine = me != null ? _race.Behind(me) : 0.0;
            for (int i = 0; i < order.Count; i++)
            {
                Racer racer = order[i];
                float y = top + i * row;
                bool own = racer == me;
                DrawRect(new Rect2(left, y, wide, row - 3.0f), new Color(0.02f, 0.03f, 0.07f, own ? 0.78f : 0.5f));
                DrawRect(new Rect2(left, y, 5.0f, row - 3.0f), racer.Color);
                Color ink = racer.Left ? new Color(Ink, 0.4f) : Ink;
                DrawString(font, new Vector2(left + 13.0f, y + 18.0f), racer.Place.ToString(), HorizontalAlignment.Left, -1, 17, ink);
                DrawString(font, new Vector2(left + 34.0f, y + 18.0f), racer.Name, HorizontalAlignment.Left, 128.0f, 17, own ? Gold : ink);
                string gap = "";
                if (racer.Left) gap = "LEFT";
                else if (racer.Finished) gap = Main.FormatTime(racer.FinishTime);
                else if (!own && _race.Started && _race.Clock > 3.0)
                {
                    double apart = _race.Behind(racer) - mine;
                    gap = $"{(racer.Place < (me?.Place ?? 0) ? "-" : "+")}{Mathf.Abs(apart):0.0}";
                }

                DrawString(font, new Vector2(left + wide - 88.0f, y + 18.0f), gap, HorizontalAlignment.Right, 80.0f, 16, new Color(ink, 0.85f));
            }
        }

        private static float Width(Font font, string text, int size) => font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;

        private void Middle(Font font, string text, float y, int size, Color color)
        {
            Write(font, new Vector2((Size.X - Width(font, text, size)) * 0.5f, y), text, size, color);
        }

        private void Write(Font font, Vector2 at, string text, int size, Color color)
        {
            DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, Mathf.Max(6, size / 9), new Color(0, 0, 0, 0.8f * color.A));
            DrawString(font, at, text, HorizontalAlignment.Left, -1, size, color);
        }
    }
}
