using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The lap you're on, big, in the top right corner above the times. It
    /// swells and flashes for a moment when you cross the line and it goes up.
    /// </summary>
    public partial class LapBadge : Control
    {
        private const double PopTime = 1.2;
        private static readonly Color Text = new Color(0.95f, 0.97f, 1.0f);
        private static readonly Color Accent = new Color(1.0f, 0.85f, 0.2f);

        private int _lap, _laps;
        private double _pop;

        /// <summary>Show this lap number, or nothing for 0 (the test space). In a race, laps is how many there are.</summary>
        public void SetLap(int lap, int laps = 0)
        {
            if (lap == _lap && laps == _laps)
            {
                return;
            }

            _pop = lap > _lap && _lap > 0 ? PopTime : 0.0;
            _lap = lap;
            _laps = laps;
            Visible = lap > 0;
            QueueRedraw();
        }

        public override void _Process(double delta)
        {
            if (_pop > 0.0)
            {
                _pop = System.Math.Max(0.0, _pop - delta);
                QueueRedraw();
            }
        }

        public override void _Draw()
        {
            if (_lap <= 0)
            {
                return;
            }

            Font font = ThemeDB.FallbackFont;
            float pop = (float)(_pop / PopTime);
            int numberSize = Mathf.RoundToInt(76.0f * (1.0f + 0.35f * pop * pop));
            Color color = Text.Lerp(Accent, Mathf.Min(1.0f, pop * 1.5f));
            string number = _lap.ToString();
            float width = font.GetStringSize(number, HorizontalAlignment.Left, -1, numberSize).X;
            const float baseline = 66.0f;
            if (_laps > 0)
            {
                string of = $"/{_laps}";
                float ofWidth = font.GetStringSize(of, HorizontalAlignment.Left, -1, 40).X;
                Write(font, new Vector2(Size.X - ofWidth, baseline), of, 40, 8, new Color(Text, 0.85f));
                width += ofWidth + 4.0f;
            }

            Write(font, new Vector2(Size.X - width, baseline), number, numberSize, 12, color);
            const string word = "LAP";
            const int wordSize = 34;
            float wordWidth = font.GetStringSize(word, HorizontalAlignment.Left, -1, wordSize).X;
            Write(font, new Vector2(Size.X - width - 14.0f - wordWidth, baseline), word, wordSize, 8, color);
        }

        private void Write(Font font, Vector2 at, string text, int size, int outline, Color color)
        {
            DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, outline, new Color(0, 0, 0, 0.8f));
            DrawString(font, at, text, HorizontalAlignment.Left, -1, size, color);
        }
    }
}
