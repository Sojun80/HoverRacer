using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The energy bar: how much boost is left, on a curve under the car that joins the bottoms of the two
    /// gauges. It fills from left to right, with a white edge at the level and a notch at every quarter, so
    /// one glance says how full it is. It glows while boosting, runs arrows along itself while your speed is
    /// filling it, and flashes red when there's too little left to boost. A full bar runs with colour and
    /// beats until some is spent, because energy that comes in then is lost; the colours carry on up inside
    /// both gauges. The white line near the left end is the least that starts a boost.
    /// </summary>
    public partial class EnergyBar : Control
    {
        private static readonly Color Back = new Color(0.02f, 0.03f, 0.08f, 0.72f);
        private static readonly Color Fill = new Color(0.1f, 0.8f, 0.95f);
        private static readonly Color Boosting = new Color(0.45f, 0.75f, 1.0f);
        private static readonly Color Empty = new Color(1.0f, 0.25f, 0.2f);
        private const float FlashTime = 0.6f;
        private const float Thick = 18.0f, FullThick = 22.0f; // pixels
        private const float FromBottom = 30.0f;               // room kept under the lowest point, for the word ENERGY
        private const int Steps = 48;                         // points along the curve
        private const int Arrows = 14;

        public HoverCraft Craft { get; set; }

        /// <summary>The gauges it hangs between. Their size and place decide its own.</summary>
        public RaceGauges Gauges { get; set; }

        private float _flash;
        private float _fast; // 0 to 1, fades the arrows in and out
        private float _run;
        private int _refusals;

        // The curve on this frame: a slice of the circle the gauges' inner bands are on, flattened where the
        // screen is too low for all of it.
        private Vector2 _centre;
        private float _radius, _end, _flat, _lift, _scale;

        public override void _Process(double delta)
        {
            if (Craft == null)
            {
                return;
            }

            EnergyTank energy = Craft.Energy;
            _flash = Mathf.Max(0.0f, _flash - (float)delta);
            _fast = Mathf.MoveToward(_fast, energy.FillingFast ? 1.0f : 0.0f, (float)delta / 0.15f);
            _run = (_run + (float)delta * 3.5f) % 1.0f;
            if (energy.Refusals != _refusals)
            {
                _refusals = energy.Refusals;
                _flash = FlashTime;
            }

            QueueRedraw();
        }

        public override void _Draw()
        {
            if (Craft == null || Gauges == null)
            {
                return;
            }

            FindCurve();
            FullGlow full = Gauges.Full;
            float lit = full.Lit, level = Craft.Energy.Level;
            bool boosting = Craft.Energy.Boosting;
            float red = _flash > 0.0f ? 0.5f + 0.5f * Mathf.Sin(_flash / FlashTime * Mathf.Tau * 3.0f) : 0.0f;
            Color fill = (boosting ? Boosting : Fill).Lerp(Empty, red);
            float thick = Mathf.Lerp(Thick, FullThick, lit) * _scale;

            // A dark bed with a thin rim, so the empty part reads too, over any road.
            if (lit > 0.0f)
            {
                Curve(0.0f, 1.0f, thick + (10.0f + 10.0f * full.Pulse) * _scale, new Color(full.At(0.0f), 0.35f * lit));
            }

            float strong = Mathf.Max(Mathf.Max(red, _fast), boosting ? 1.0f : lit);
            Curve(0.0f, 1.0f, thick + 5.0f * _scale, new Color(fill.Lerp(Colors.White, lit), 0.45f + 0.5f * strong));
            Curve(0.0f, 1.0f, thick + 1.0f * _scale, new Color(Back, 1.0f));
            if (red > 0.0f)
            {
                Curve(0.0f, 1.0f, thick, new Color(Empty, 0.6f * red));
            }

            if (level > 0.0f)
            {
                Curve(0.0f, level, thick - 2.0f * _scale, fill);
            }

            if (lit > 0.0f)
            {
                FullCurve(full, thick - 2.0f * _scale, lit);
            }

            DrawArrows();
            for (int quarter = 1; quarter < 4; quarter++)
            {
                // Dark on the filled part, pale on the empty part.
                float at = quarter * 0.25f;
                Notch(at, thick, 2.5f, at < level ? new Color(Back, 0.85f * (1.0f - lit)) : new Color(0.6f, 0.75f, 0.9f, 0.7f));
            }

            float least = Craft.Tuning.Energy.MinStart;
            Notch(least, thick + 8.0f * _scale, 2.5f, new Color(1.0f, 1.0f, 1.0f, 0.9f * (1.0f - lit)));
            if (level > 0.0f && level < 1.0f)
            {
                Notch(level, thick + 2.0f * _scale, 5.0f, new Color(Colors.White, 1.0f - lit));
            }

            Font font = ThemeDB.FallbackFont;
            string word = lit > 0.5f ? "ENERGY FULL" : "ENERGY";
            int size = Mathf.RoundToInt((lit > 0.5f ? 16 : 13) * Mathf.Min(_scale, 1.2f));
            Color ink = new Color(0.85f, 0.92f, 1.0f).Lerp(Empty, red).Lerp(Colors.White, lit);
            Vector2 below = Point(0.5f) + new Vector2(-100.0f, 0.5f * thick + 5.0f + font.GetAscent(size));
            DrawStringOutline(font, below, word, HorizontalAlignment.Center, 200.0f, size, 5, new Color(0.0f, 0.0f, 0.0f, 0.85f));
            DrawString(font, below, word, HorizontalAlignment.Center, 200.0f, size, ink);
        }

        private void FindCurve()
        {
            _scale = Gauges.SizeScale;
            _centre = Size * Gauges.CarAt;
            _radius = Gauges.BandRadius;
            _end = Mathf.DegToRad(RaceGauges.LeftStart);
            float ends = _radius * Mathf.Sin(_end), drop = _radius - ends;
            float room = Size.Y - FromBottom - 0.5f * FullThick * _scale - _centre.Y - ends;
            _flat = Mathf.Clamp(room / drop, 0.3f, 1.0f);
            _lift = Mathf.Min(0.0f, room - _flat * drop); // gauges so big that their ends leave the screen
        }

        /// <summary>A place on the curve: 0 is the left end, 1 the right.</summary>
        private Vector2 Point(float share)
        {
            float angle = Mathf.Lerp(_end, Mathf.Pi - _end, share), ends = _radius * Mathf.Sin(_end);
            return _centre + new Vector2(_radius * Mathf.Cos(angle), ends + (_radius * Mathf.Sin(angle) - ends) * _flat + _lift);
        }

        private Vector2 Along(float share) => (Point(share + 0.005f) - Point(share - 0.005f)).Normalized();

        private void Curve(float from, float to, float width, Color color)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt(Steps * (to - from)) + 1);
            var points = new Vector2[n];
            for (int k = 0; k < n; k++) points[k] = Point(Mathf.Lerp(from, to, k / (n - 1.0f)));
            DrawPolyline(points, color, width, true);
        }

        /// <summary>The running colours of a full bar: they start in the middle and flow out to both ends, where the gauges' bands take them up.</summary>
        private void FullCurve(FullGlow full, float width, float lit)
        {
            var points = new Vector2[Steps + 1];
            var colors = new Color[Steps + 1];
            float half = 0.5f * (180.0f - 2.0f * (180.0f - RaceGauges.LeftStart)) / RaceGauges.Span; // half the curve, in lengths of a gauge's band
            for (int k = 0; k <= Steps; k++)
            {
                float share = k / (float)Steps;
                points[k] = Point(share);
                colors[k] = new Color(full.At((Mathf.Abs(share - 0.5f) * 2.0f - 1.0f) * half), lit);
            }

            DrawPolylineColors(points, colors, width, true);
        }

        /// <summary>A short line straight across the bar.</summary>
        private void Notch(float share, float length, float width, Color color)
        {
            if (color.A <= 0.0f) return;
            Vector2 along = Along(share), across = new Vector2(-along.Y, along.X) * (0.5f * length);
            DrawLine(Point(share) - across, Point(share) + across, color, width * _scale, true);
        }

        /// <summary>White arrows running along the bar.</summary>
        private void DrawArrows()
        {
            if (_fast <= 0.0f)
            {
                return;
            }

            float half = (0.5f * Thick - 3.0f) * _scale;
            for (int k = 0; k < Arrows; k++)
            {
                float share = (k + _run) / Arrows;
                Vector2 along = Along(share), across = new Vector2(-along.Y, along.X), at = Point(share);
                float fade = Mathf.Clamp(Mathf.Min(share, 1.0f - share) * 12.0f, 0.0f, 1.0f);
                DrawPolyline(new[] { at - along * half - across * half, at, at - along * half + across * half }, new Color(1.0f, 1.0f, 1.0f, 0.85f * _fast * fade), 2.0f * _scale, true);
            }
        }
    }
}
