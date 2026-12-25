using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Two big see-through curved gauges either side of the car, like brackets:
    /// speed on the left, engine power on the right. Both fill from the bottom.
    /// Colour zones along each one let you read the range at a glance. On the
    /// speed gauge, pink marks the momentum built above your normal top speed
    /// and a white tick marks your current top speed. The cyan notch inside it is the
    /// speed that fills the energy bar, with a cyan band while it does. While the bar is full, bands of
    /// running colour beat inside both gauges. On the power gauge,
    /// orange past 100% is a boost firing, and the charge level of a drift
    /// shows in the jets' colours (orange, then pink). Size and see-through
    /// amount come from [hud] in craft.cfg.
    /// </summary>
    public partial class RaceGauges : Control
    {
        private const float MaxKmh = 400.0f;
        private const float MaxPower = 1.3f;
        public const float Span = 110.0f;        // degrees each arc covers
        public const float LeftStart = 125.0f;   // bottom of the left arc (Godot angles: 90 = down, 180 = left)
        private const float RightStart = 55.0f;  // bottom of the right arc

        private static readonly Color Slow = new Color(0.25f, 0.6f, 1.0f);
        private static readonly Color Mid = new Color(0.3f, 1.0f, 0.55f);
        private static readonly Color Fast = new Color(1.0f, 0.85f, 0.2f);
        private static readonly Color Momentum = new Color(1.0f, 0.3f, 0.9f);
        private static readonly Color PowerLow = new Color(0.3f, 0.95f, 1.0f);
        private static readonly Color PowerHigh = new Color(0.3f, 1.0f, 0.55f);
        private static readonly Color Boost = new Color(1.0f, 0.55f, 0.15f);
        private static readonly Color Charge1 = new Color(1.0f, 0.3f, 0.05f);
        private static readonly Color Charge2 = new Color(0.95f, 0.2f, 1.0f);
        private static readonly Color Text = new Color(0.95f, 0.97f, 1.0f);

        public HoverCraft Craft { get; set; }

        /// <summary>Radius multiplier (1 = 330 px at 1600 x 900).</summary>
        public float SizeScale { get; set; } = 1.0f;

        /// <summary>0 = invisible, 1 = solid.</summary>
        public float Opacity { get; set; } = 0.6f;

        /// <summary>Where the car sits on screen, as a share of the screen size.</summary>
        public Vector2 CarAt { get; set; } = new Vector2(0.5f, 0.62f);

        private static readonly Color Energy = new Color(0.3f, 0.95f, 1.0f);

        private float _power;
        private float _filling; // 0 to 1, fades the energy band in and out
        private readonly FullGlow _full = new FullGlow();

        /// <summary>The look of a full energy bar, shared with the bar itself.</summary>
        public FullGlow Full => _full;

        /// <summary>How far out the bands inside the gauges are. The energy bar carries on round the same circle.</summary>
        public float BandRadius => 303.0f * SizeScale;

        public override void _Process(double delta)
        {
            if (Craft != null)
            {
                float target = Craft.Controls.Throttle;
                if (Craft.IsBoosting)
                {
                    target = MaxPower;
                }

                _filling = Mathf.MoveToward(_filling, Craft.Energy.FillingFast ? 1.0f : 0.0f, (float)delta / 0.15f);
                _full.Update(Craft.Energy.Full, (float)delta);
                _power = Mathf.Lerp(_power, target, 1.0f - Mathf.Exp(-10.0f * (float)delta));
            }

            QueueRedraw();
        }

        public override void _Draw()
        {
            if (Craft == null)
            {
                return;
            }

            Font font = ThemeDB.FallbackFont;
            Vector2 c = Size * CarAt;
            float r = 330.0f * SizeScale;
            float w = 20.0f * SizeScale;
            float a = Mathf.Clamp(Opacity, 0.05f, 1.0f);

            // --- Speed, left. Zones: blue to 150, green to 250, yellow to your
            // normal top speed, pink above it (only reachable with momentum or boost).
            float speed = Craft.SpeedKmh;
            float baseTop = Craft.BaseTopSpeed * 3.6f;
            float top = Craft.CurrentTopSpeed * 3.6f;
            float z1 = Mathf.Min(150.0f, baseTop), z2 = Mathf.Min(250.0f, baseTop);
            (float from, float to, Color col)[] zones =
            {
                (0.0f, z1, Slow), (z1, z2, Mid), (z2, baseTop, Fast), (baseTop, MaxKmh, Momentum),
            };
            // A faint dark band under each gauge keeps it readable over bright
            // road glow (Midnight Skyway's green and pink edges).
            var backing = new Color(0.0f, 0.0f, 0.04f, a * 0.4f);
            ArcL(c, r, 0.0f, 1.0f, w + 8.0f * SizeScale, backing);
            ArcR(c, r, 0.0f, 1.0f, w + 8.0f * SizeScale, backing);
            foreach (var z in zones)
            {
                if (z.to <= z.from)
                {
                    continue;
                }

                // Dim track for the whole zone, bright fill up to the current speed.
                ArcL(c, r, z.from / MaxKmh, z.to / MaxKmh, w, new Color(z.col, a * 0.28f));
                float fillTo = Mathf.Min(speed, z.to);
                if (fillTo > z.from)
                {
                    ArcL(c, r, z.from / MaxKmh, fillTo / MaxKmh, w, new Color(z.col, a));
                }
            }

            for (int k = 50; k < MaxKmh; k += 50)
            {
                float t = k / MaxKmh;
                Vector2 d = DirL(t);
                bool major = k % 100 == 0;
                DrawLine(c + d * (r + w * 0.5f + 2.0f), c + d * (r + w * 0.5f + (major ? 14.0f : 8.0f)), new Color(Text, a), 2.0f, true);
                if (major)
                {
                    OutlinedText(font, c + d * (r + w * 0.5f + 34.0f) + new Vector2(-20.0f, 6.0f), $"{k}", 40.0f, 14, new Color(Text, a), HorizontalAlignment.Center);
                }
            }

            // Current top speed tick, and the momentum built above normal.
            Vector2 td = DirL(top / MaxKmh);
            DrawLine(c + td * (r - w * 0.8f), c + td * (r + w * 0.8f), new Color(Colors.White, Mathf.Min(1.0f, a + 0.3f)), 4.0f, true);

            // The speed that fills the energy bar: a notch inside the gauge, and a band while it does.
            float fillAt = Craft.Tuning.Energy.FastRefillTime > 0.0f ? Craft.FillSpeedKmh / MaxKmh : 2.0f;
            if (fillAt <= 1.0f)
            {
                float inner = r - w * 0.5f - 6.0f * SizeScale;
                Vector2 nd = DirL(fillAt), across = new Vector2(-nd.Y, nd.X) * (7.0f * SizeScale);
                DrawColoredPolygon(new[] { c + nd * inner, c + nd * (inner - 14.0f * SizeScale) + across, c + nd * (inner - 14.0f * SizeScale) - across }, new Color(Energy, Mathf.Min(1.0f, a + 0.3f)));
            }

            if (_filling > 0.0f)
            {
                ArcL(c, r - w - 6.0f * SizeScale, 0.0f, Mathf.Clamp(speed / MaxKmh, 0.05f, 1.0f), 6.0f * SizeScale, new Color(Energy, _filling * Mathf.Min(1.0f, a + 0.2f)));
            }

            // Readout beside the gauge's middle.
            // Sits below the 200 km/h label so the two never overlap.
            Vector2 sp = c + DirL(0.36f) * (r + w + 26.0f);
            OutlinedText(font, sp + new Vector2(-170.0f, 0.0f), $"{speed:0}", 150.0f, 44, Text, HorizontalAlignment.Right);
            OutlinedText(font, sp + new Vector2(-170.0f, 24.0f), "km/h", 150.0f, 16, Text, HorizontalAlignment.Right);
            string topText = top > baseTop + 0.5f ? $"top {top:0}  +{top - baseTop:0}" : $"top {top:0}";
            OutlinedText(font, sp + new Vector2(-170.0f, 46.0f), topText, 150.0f, 16, top > baseTop + 0.5f ? Momentum : Text, HorizontalAlignment.Right);
            if (_filling > 0.0f)
            {
                OutlinedText(font, sp + new Vector2(-170.0f, 68.0f), "ENERGY +", 150.0f, 16, new Color(Energy, _filling), HorizontalAlignment.Right);
            }

            // --- Power, right. Zones: cyan to 70%, green to 100%, orange past 100% (boost).
            float power = Mathf.Clamp(_power, 0.0f, MaxPower);
            (float from, float to, Color col)[] pzones = { (0.0f, 0.7f, PowerLow), (0.7f, 1.0f, PowerHigh), (1.0f, MaxPower, Boost) };
            foreach (var z in pzones)
            {
                ArcR(c, r, z.from / MaxPower, z.to / MaxPower, w, new Color(z.col, a * 0.28f));
                float fillTo = Mathf.Min(power, z.to);
                if (fillTo > z.from)
                {
                    ArcR(c, r, z.from / MaxPower, fillTo / MaxPower, w, new Color(z.col, a));
                }
            }

            Vector2 hd = DirR(1.0f / MaxPower);
            DrawLine(c + hd * (r - w * 0.8f), c + hd * (r + w * 0.8f), new Color(Text, a), 2.0f, true);

            // Drift charge: a band just inside the power gauge in the charge colour.
            int level = Craft.IsDrifting ? Craft.BoostChargeLevel : 0;
            if (level > 0)
            {
                ArcR(c, r - w - 6.0f * SizeScale, 0.0f, level == 2 ? 1.0f : 0.5f, 6.0f * SizeScale, new Color(level == 2 ? Charge2 : Charge1, Mathf.Min(1.0f, a + 0.2f)));
            }

            // A full energy bar: running colour inside both gauges, where the eye already is, until some
            // is spent. On the right it makes way for the drift charge.
            if (_full.Lit > 0.0f)
            {
                DrawFull(c, BandRadius, false);
                if (level == 0) DrawFull(c, BandRadius, true);
            }

            Vector2 pp = c + DirR(0.36f) * (r + w + 26.0f);
            bool boosting = Craft.IsBoosting;
            OutlinedText(font, pp + new Vector2(20.0f, 0.0f), $"{power * 100.0f:0}%", 150.0f, 30, boosting ? Boost : Text, HorizontalAlignment.Left);
            string label = boosting ? "BOOST" : (level == 2 ? "DRIFT 2" : (level == 1 ? "DRIFT 1" : "POWER"));
            Color labelColor = boosting ? Boost : (level == 2 ? Charge2 : (level == 1 ? Charge1 : Text));
            OutlinedText(font, pp + new Vector2(20.0f, 24.0f), label, 150.0f, 16, labelColor, HorizontalAlignment.Left);
        }

        private void DrawFull(Vector2 c, float r, bool right)
        {
            const int slices = 48;
            void Arc(float from, float to, float width, Color color)
            {
                if (right) ArcR(c, r, from, to, width * SizeScale, color);
                else ArcL(c, r, from, to, width * SizeScale, color);
            }

            Arc(0.0f, 1.0f, 20.0f, new Color(0.0f, 0.0f, 0.04f, 0.5f * _full.Lit));
            Arc(0.0f, 1.0f, 12.0f + 8.0f * _full.Pulse, new Color(_full.At(0.5f), 0.35f * _full.Lit));
            var points = new Vector2[slices + 1];
            var colors = new Color[slices + 1];
            for (int k = 0; k <= slices; k++)
            {
                float share = k / (float)slices;
                points[k] = c + r * (right ? DirR(share) : DirL(share));
                colors[k] = new Color(_full.At(share), _full.Lit);
            }

            DrawPolylineColors(points, colors, 9.0f * SizeScale, true);
        }

        private static Vector2 DirL(float t)
        {
            float ang = Mathf.DegToRad(LeftStart + Span * Mathf.Clamp(t, 0.0f, 1.0f));
            return new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
        }

        private static Vector2 DirR(float t)
        {
            float ang = Mathf.DegToRad(RightStart - Span * Mathf.Clamp(t, 0.0f, 1.0f));
            return new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
        }

        private void ArcL(Vector2 c, float r, float t0, float t1, float width, Color col)
        {
            float a0 = Mathf.DegToRad(LeftStart + Span * t0), a1 = Mathf.DegToRad(LeftStart + Span * t1);
            DrawArc(c, r, a0, a1, Mathf.Max(4, (int)(48 * (t1 - t0))), col, width, true);
        }

        private void ArcR(Vector2 c, float r, float t0, float t1, float width, Color col)
        {
            float a0 = Mathf.DegToRad(RightStart - Span * t0), a1 = Mathf.DegToRad(RightStart - Span * t1);
            DrawArc(c, r, a0, a1, Mathf.Max(4, (int)(48 * (t1 - t0))), col, width, true);
        }

        private void OutlinedText(Font font, Vector2 pos, string text, float width, int size, Color col, HorizontalAlignment align)
        {
            DrawStringOutline(font, pos, text, align, width, size, 6, new Color(0, 0, 0, 0.75f * col.A));
            DrawString(font, pos, text, align, width, size, col);
        }
    }
}
