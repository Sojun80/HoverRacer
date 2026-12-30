using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The energy bar: how much boost is left. It glows while boosting, runs arrows along itself while
    /// your speed is filling it, shows what braking has put aside as a pale piece at its end that turns bright as a corner pays it, and flashes red when there's too little left to boost. A full bar runs
    /// with colour and beats until some is spent, because energy that comes in then is lost; RaceGauges
    /// lights the same colours either side of the car. The small mark is the least that starts a boost.
    /// It lies flat at the bottom of the screen, in the gap between the two gauges.
    /// </summary>
    public partial class EnergyBar : Control
    {
        private static readonly Color Back = new Color(0.04f, 0.06f, 0.11f, 0.72f);
        private static readonly Color Fill = new Color(0.1f, 0.8f, 0.95f);
        private static readonly Color Boosting = new Color(0.45f, 0.75f, 1.0f);
        private static readonly Color Braked = new Color(0.55f, 1.0f, 0.6f);
        private static readonly Color Empty = new Color(1.0f, 0.25f, 0.2f);
        private const float FlashTime = 0.6f;
        private const float ArrowGap = 18.0f;
        private const int Slices = 40; // of colour along a full bar

        public HoverCraft Craft { get; set; }

        private readonly FullGlow _full = new FullGlow();
        private float _flash;
        private float _fast; // 0 to 1, fades the arrows in and out
        private float _paid; // 0 to 1, lights the bar while a corner pays for braking
        private float _aside; // what braking has put aside, smoothed
        private float _run;
        private int _refusals;

        public override void _Process(double delta)
        {
            if (Craft == null)
            {
                return;
            }

            EnergyTank energy = Craft.Energy;
            _full.Update(energy.Full, (float)delta);
            _flash = Mathf.Max(0.0f, _flash - (float)delta);
            _fast = Mathf.MoveToward(_fast, energy.FillingFast ? 1.0f : 0.0f, (float)delta / 0.15f);
            _paid = Mathf.MoveToward(_paid, energy.Paying ? 1.0f : 0.0f, (float)delta / (energy.Paying ? 0.08f : 0.45f));
            _aside = Mathf.Lerp(_aside, energy.Aside, 1.0f - Mathf.Exp(-20.0f * (float)delta));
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

            float lit = _full.Lit;
            Color fill = (Craft.Energy.Boosting ? Boosting : Fill).Lerp(Braked, 0.75f * _paid);
            float red = _flash > 0.0f ? 0.5f + 0.5f * Mathf.Sin(_flash / FlashTime * Mathf.Tau * 3.0f) : 0.0f;
            Color edge = fill.Lerp(Empty, red);

            Font font = ThemeDB.FallbackFont;
            var ink = new Color(0.8f, 0.88f, 1.0f).Lerp(Empty, red).Lerp(Colors.White, lit);
            Write(font, new Vector2(0.0f, 15.0f), "ENERGY", 16, ink);
            // It grows a little when it's full, so the shape changes too and not only the colour.
            var bar = new Rect2(0.0f, 22.0f, Size.X, 18.0f + 5.0f * lit);
            if (lit > 0.0f)
            {
                DrawBeat(bar, lit);
                string words = "FULL";
                float width = font.GetStringSize(words, HorizontalAlignment.Left, -1, 20).X;
                Write(font, new Vector2(Size.X - width, 15.0f), words, 20, new Color(_full.At(0.9f).Lerp(Colors.White, 0.5f), lit));
            }

            DrawRect(bar, Back.Lerp(new Color(Empty, 0.6f), red), true);
            DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * Craft.Energy.Level, bar.Size.Y)), fill, true);
            float from = bar.Size.X * Craft.Energy.Level, more = Mathf.Min(bar.Size.X * _aside, bar.Size.X - from);
            if (more > 0.5f && lit <= 0.0f) DrawRect(new Rect2(bar.Position.X + from, bar.Position.Y, more, bar.Size.Y), new Color(Braked, 0.45f), true);
            for (int k = 0; k < Slices && lit > 0.0f; k++)
            {
                float wide = bar.Size.X / Slices;
                DrawRect(new Rect2(bar.Position.X + k * wide, bar.Position.Y, wide, bar.Size.Y), new Color(_full.At((k + 0.5f) / Slices), lit), true);
            }

            DrawArrows(bar);
            float mark = bar.Size.X * Craft.Tuning.Energy.MinStart;
            DrawLine(new Vector2(mark, bar.Position.Y), new Vector2(mark, bar.End.Y), new Color(1.0f, 1.0f, 1.0f, 0.55f * (1.0f - lit)), 1.0f);
            float strong = Mathf.Max(Mathf.Max(Mathf.Max(red, _fast), _paid), Craft.Energy.Boosting ? 1.0f : lit);
            DrawRect(bar, new Color(edge.Lerp(Colors.White, lit), 0.5f + 0.5f * strong), false, 1.0f + Mathf.Max(Mathf.Max(_fast, lit), 2.0f * _paid));
        }

        /// <summary>Behind a full bar: a dark rim, so it stands out over snow and sand too, a glow, and a frame that spreads outward on each beat.</summary>
        private void DrawBeat(Rect2 bar, float lit)
        {
            DrawRect(bar.Grow(9.0f), new Color(0.0f, 0.0f, 0.04f, 0.55f * lit), true);
            for (int ring = 3; ring > 0; ring--)
            {
                DrawRect(bar.Grow(ring * 2.5f), new Color(_full.At(0.5f), (0.12f + 0.2f * _full.Pulse) * lit), true);
            }

            float out1 = _full.Beat * 16.0f;
            DrawRect(bar.Grow(2.0f + out1), new Color(_full.At(0.5f).Lerp(Colors.White, 0.4f), 0.9f * lit * (1.0f - _full.Beat)), false, 3.0f);
        }

        private void Write(Font font, Vector2 at, string words, int size, Color color)
        {
            DrawStringOutline(font, at, words, HorizontalAlignment.Left, -1, size, 5, new Color(0, 0, 0, 0.85f * color.A));
            DrawString(font, at, words, HorizontalAlignment.Left, -1, size, color);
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
