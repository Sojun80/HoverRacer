using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The energy bar: how much boost is left. It glows while boosting, lights up where a
    /// slide just paid in, runs arrows along itself while your speed is filling it, and flashes red when there's too little left to boost. The small
    /// mark is the least that starts one.
    /// </summary>
    public partial class EnergyBar : Control
    {
        private static readonly Color Back = new Color(0.04f, 0.06f, 0.11f, 0.72f);
        private static readonly Color Fill = new Color(0.1f, 0.8f, 0.95f);
        private static readonly Color Boosting = new Color(0.45f, 0.75f, 1.0f);
        private static readonly Color Empty = new Color(1.0f, 0.25f, 0.2f);
        private const float FlashTime = 0.6f;
        private const float ArrowGap = 18.0f;

        public HoverCraft Craft { get; set; }

        private float _shown = 1.0f; // trails behind a gain, so what a slide paid in can be seen
        private float _flash;
        private float _fast; // 0 to 1, fades the arrows in and out
        private float _run;
        private int _refusals;

        public override void _Process(double delta)
        {
            if (Craft == null)
            {
                return;
            }

            EnergyTank energy = Craft.Energy;
            float level = energy.Level;
            _shown = level < _shown ? level : Mathf.MoveToward(_shown, level, 0.4f * (float)delta);
            _flash = Mathf.Max(0.0f, _flash - (float)delta);
            _fast = Mathf.MoveToward(_fast, energy.FillingFast ? 1.0f : 0.0f, (float)delta / 0.15f);
            _run = (_run + (float)delta * 90.0f) % ArrowGap;
            if (energy.Refusals != _refusals)
            {
                _refusals = energy.Refusals;
                _flash = FlashTime;
            }

            QueueRedraw();
        }

        public override void _Draw()
        {
            if (Craft == null)
            {
                return;
            }

            float level = Craft.Energy.Level;
            Color fill = Craft.Energy.Boosting ? Boosting : Fill;
            float red = _flash > 0.0f ? 0.5f + 0.5f * Mathf.Sin(_flash / FlashTime * Mathf.Tau * 3.0f) : 0.0f;
            Color edge = fill.Lerp(Empty, red);

            Font font = ThemeDB.FallbackFont;
            DrawStringOutline(font, new Vector2(0.0f, 14.0f), "ENERGY", HorizontalAlignment.Left, -1, 14, 5, new Color(0, 0, 0, 0.85f));
            DrawString(font, new Vector2(0.0f, 14.0f), "ENERGY", HorizontalAlignment.Left, -1, 14, new Color(0.8f, 0.88f, 1.0f).Lerp(Empty, red));
            var bar = new Rect2(0.0f, 20.0f, Size.X, 12.0f);
            DrawRect(bar, Back.Lerp(new Color(Empty, 0.6f), red), true);
            DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * level, bar.Size.Y)), Colors.White.Lerp(fill, 0.35f), true);
            DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * Mathf.Min(_shown, level), bar.Size.Y)), fill, true);
            DrawArrows(bar);
            float mark = bar.Size.X * Craft.Tuning.Energy.MinStart;
            DrawLine(new Vector2(mark, bar.Position.Y), new Vector2(mark, bar.End.Y), new Color(1.0f, 1.0f, 1.0f, 0.55f), 1.0f);
            DrawRect(bar, new Color(edge, 0.5f + 0.5f * Mathf.Max(Mathf.Max(red, _fast), Craft.Energy.Boosting ? 1.0f : 0.0f)), false, 1.0f + _fast);
        }

        /// <summary>White arrows running along the bar.</summary>
        private void DrawArrows(Rect2 bar)
        {
            if (_fast <= 0.0f)
            {
                return;
            }

            var color = new Color(1.0f, 1.0f, 1.0f, 0.85f * _fast);
            float half = bar.Size.Y * 0.5f - 2.0f, middle = bar.Position.Y + bar.Size.Y * 0.5f;
            for (float x = _run; x + half < bar.Size.X; x += ArrowGap)
            {
                DrawPolyline(new[] { new Vector2(x, middle - half), new Vector2(x + half, middle), new Vector2(x, middle + half) }, color, 2.0f, true);
            }
        }
    }
}
