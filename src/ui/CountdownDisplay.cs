using Godot;

namespace HoverRacer
{
    /// <summary>The big GET READY, 3, 2, 1, GO! in the middle of the screen, and under it what a timed start earned.</summary>
    public partial class CountdownDisplay : Control
    {
        private static readonly Color Green = new Color(0.25f, 1.0f, 0.4f);

        private static readonly Color Amber = new Color(1.0f, 0.62f, 0.25f);
        private const float WordsTime = 1.6f; // seconds the words about the start boost stay

        public StartCountdown Countdown { get; set; }
        public StartBoost Boost { get; set; }
        /// <summary>Show a flashing WRONG WAY in the middle of the screen.</summary>
        public bool WrongWay { get; set; }
        private double _flash, _wordsAge;
        private int _messages;

        public override void _Process(double delta)
        {
            _flash = WrongWay ? _flash + delta : 0.0;
            _wordsAge += delta;
            if (Boost != null && Boost.Messages != _messages)
            {
                _messages = Boost.Messages;
                _wordsAge = 0.0;
            }

            QueueRedraw();
        }

        private void DrawWrongWay(Font font)
        {
            float scale = Mathf.Min(Size.Y / 900.0f, 1.6f);
            int size = Mathf.RoundToInt(96.0f * scale);
            const string text = "WRONG WAY";
            // Pulses, but never fades out completely.
            float alpha = 0.85f + 0.15f * Mathf.Cos((float)_flash * Mathf.Tau * 2.0f);
            Vector2 textSize = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
            var centre = new Vector2(Size.X * 0.5f, Size.Y * 0.30f);
            var box = new Rect2(centre - new Vector2(textSize.X * 0.5f + 30.0f * scale, textSize.Y * 0.62f), new Vector2(textSize.X + 60.0f * scale, textSize.Y * 1.1f));
            DrawRect(box, new Color(0.12f, 0.0f, 0.0f, 0.7f * alpha));
            DrawRect(box, new Color(1.0f, 0.15f, 0.1f, alpha), false, 4.0f * scale);
            var at = new Vector2(centre.X - textSize.X * 0.5f, centre.Y + textSize.Y * 0.3f);
            DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, Mathf.Max(6, size / 12), new Color(0, 0, 0, 0.8f * alpha));
            DrawString(font, at, text, HorizontalAlignment.Left, -1, size, new Color(1.0f, 0.32f, 0.26f, alpha));
        }

        /// <summary>What the press of the gas was worth, between the car and the energy bar it goes into.</summary>
        private void DrawBoostWords(Font font)
        {
            if (Boost == null || Boost.Words.Length == 0) return;
            float alpha = Boost.Holding ? 1.0f : Mathf.Clamp((WordsTime - (float)_wordsAge) / 0.4f, 0.0f, 1.0f);
            if (alpha <= 0.0f) return;
            float pop = 1.0f + 0.3f * Mathf.Max(0.0f, 1.0f - (float)_wordsAge * 6.0f);
            int size = Mathf.RoundToInt(48.0f * pop * Mathf.Min(Size.Y / 900.0f, 1.6f));
            Vector2 textSize = font.GetStringSize(Boost.Words, HorizontalAlignment.Left, -1, size);
            var at = new Vector2((Size.X - textSize.X) * 0.5f, Size.Y * 0.83f);
            DrawStringOutline(font, at, Boost.Words, HorizontalAlignment.Left, -1, size, Mathf.Max(6, size / 7), new Color(0, 0, 0, 0.8f * alpha));
            DrawString(font, at, Boost.Words, HorizontalAlignment.Left, -1, size, new Color(Boost.Good ? Green : Amber, alpha));
        }

        public override void _Draw()
        {
            if (WrongWay)
            {
                DrawWrongWay(ThemeDB.FallbackFont);
            }

            DrawBoostWords(ThemeDB.FallbackFont);
            if (Countdown == null || (!Countdown.Counting && !Countdown.ShowingGo))
            {
                return;
            }

            Font font = ThemeDB.FallbackFont;
            bool go = !Countdown.Counting;
            // Each number pops in big and settles; GO fades out.
            float t = go ? Countdown.GoProgress : Countdown.StepProgress;
            float pop = go ? 1.0f + 0.25f * t : 1.0f + 0.35f * Mathf.Max(0.0f, 1.0f - t * 4.0f);
            float alpha = go ? 1.0f - t * t : 1.0f;
            float full = Countdown.Counting && Countdown.Lit == 0 ? 105.0f : 150.0f; // GET READY is long
            int size = Mathf.RoundToInt(full * pop * Mathf.Min(Size.Y / 900.0f, 1.6f));
            string text = Countdown.Text;
            Color color = go ? Green : Colors.White;
            color.A = alpha;

            // Centre of the number: below the start lights, above the car.
            var centre = new Vector2(Size.X * 0.5f, Size.Y * 0.43f);
            Vector2 textSize = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
            var at = new Vector2(centre.X - textSize.X * 0.5f, centre.Y + textSize.Y * 0.3f);
            DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, Mathf.Max(8, size / 12), new Color(0, 0, 0, 0.75f * alpha));
            DrawString(font, at, text, HorizontalAlignment.Left, -1, size, color);

        }
    }
}
