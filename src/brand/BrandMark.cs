using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// What an engine maker looks like: its colors, its mark and its name in its own lettering. All of it is
    /// drawn as flat shapes in code, so it stays sharp at any size, on a sign, a machine or in a menu.
    /// The makers themselves, and how their engines sound, are in EngineBrand.
    /// </summary>
    public sealed class BrandMark
    {
        /// <summary>The loud old racing name: a spinning turbine and heavy slanted letters.</summary>
        public static readonly BrandMark Varrow = new BrandMark("Varrow", "VARROW", new Color(0.25f, 0.07f, 0.42f), new Color(1.0f, 0.94f, 0.84f), new Color(0.98f, 0.30f, 0.62f), true, 0.24f, 0.10f, Turbine);
        /// <summary>The quiet engineers: a wave in two halves and thin small letters.</summary>
        public static readonly BrandMark Ilumeen = new BrandMark("Ilumeen", "ilumeen", new Color(0.90f, 0.95f, 0.95f), new Color(0.03f, 0.22f, 0.28f), new Color(0.05f, 0.66f, 0.64f), false, 0.0f, 0.10f, Wave);
        /// <summary>Out of the mines: a winding drum in a six-sided frame, and letters like cast iron.</summary>
        public static readonly BrandMark Drumlok = new BrandMark("Drumlok", "DRUMLOK", new Color(0.12f, 0.13f, 0.15f), new Color(0.90f, 0.82f, 0.66f), new Color(0.80f, 0.38f, 0.16f), true, 0.0f, 0.14f, Drum);

        public static readonly BrandMark[] All = { Varrow, Ilumeen, Drumlok };

        public static BrandMark Find(string name) => Array.Find(All, b => b.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        public readonly string Name;
        /// <summary>The color behind the logo, of the letters, and the second color in the mark.</summary>
        public readonly Color Ground, Ink, Accent;

        private readonly string _word;
        private readonly bool _byHand;
        private readonly float _slant, _spacing;
        private readonly Action<List<(Vector2, bool)>> _draw;
        private List<(Vector2 at, bool accent)> _mark, _all;
        private float _wide;

        private BrandMark(string name, string word, Color ground, Color ink, Color accent, bool byHand, float slant, float spacing, Action<List<(Vector2, bool)>> draw)
        {
            (Name, _word, Ground, Ink, Accent, _byHand, _slant, _spacing, _draw) = (name, word, ground, ink, accent, byHand, slant, spacing, draw);
        }

        /// <summary>How wide the whole logo is when its mark is 1 high.</summary>
        public float Wide { get { Make(); return _wide; } }

        /// <summary>The logo as triangles, 1 high and round its own middle, y up. `accent` ones are in the second color.</summary>
        public IReadOnlyList<(Vector2 at, bool accent)> Shape(bool markOnly = false) { Make(); return markOnly ? _mark : _all; }

        /// <summary>Paints the logo on a flat surface: `right` and `up` as you read it, both one metre long.</summary>
        public void Paint(SurfaceTool st, Vector3 middle, Vector3 right, Vector3 up, float high, bool markOnly = false, Color? ink = null)
        {
            IReadOnlyList<(Vector2 at, bool accent)> shape = Shape(markOnly);
            Color main = ink ?? Ink;
            Vector3 P(int i) => middle + right * shape[i].at.X * high + up * shape[i].at.Y * high;
            for (int i = 0; i < shape.Count; i += 3)
            {
                Color c = shape[i].accent ? Accent : main;
                Vector2 a = shape[i].at, b = shape[i + 1].at, d = shape[i + 2].at;
                bool turn = (b - a).Cross(d - a) > 0.0f; // every piece has to face the reader
                CoastKit.Triangle(st, P(i), P(turn ? i + 2 : i + 1), P(turn ? i + 1 : i + 2), c, c, c);
            }
        }

        private void Make()
        {
            if (_all != null) return;
            _mark = new List<(Vector2, bool)>();
            _draw(_mark);
            var faces = new List<Vector2>();
            if (_byHand) BrandLetters.Write(faces, _word, _slant, _spacing);
            else
            {
                var font = new FontVariation { BaseFont = ThemeDB.FallbackFont };
                font.SetSpacing(TextServer.SpacingType.Glyph, (int)(_spacing * 64.0f));
                foreach (Vector3 p in new TextMesh { Text = _word, Font = font, FontSize = 64, PixelSize = 1.0f / 64.0f, Depth = 0.0f, CurveStep = 1.5f }.GetFaces()) faces.Add(new Vector2(p.X, p.Y));
            }

            Vector2 lo = new Vector2(1e9f, 1e9f), hi = -lo;
            foreach (Vector2 p in faces) { lo = lo.Min(p); hi = hi.Max(p); }
            float letters = 0.68f, scale = letters / Mathf.Max(hi.Y - lo.Y, 0.01f), gap = 0.28f, word = (hi.X - lo.X) * scale;
            _wide = 1.0f + gap + word;
            _all = new List<(Vector2, bool)>();
            foreach (var (at, accent) in _mark) _all.Add((at + new Vector2(0.5f - _wide * 0.5f, 0.0f), accent));
            foreach (Vector2 p in faces) _all.Add(((p - lo) * scale + new Vector2(1.0f + gap - _wide * 0.5f, -letters * 0.5f), false));
        }

        // ---- The three marks, 1 high --------------------------------------------

        private static Vector2 Round(float turn, float radius) => new Vector2(Mathf.Cos(turn * Mathf.Tau), Mathf.Sin(turn * Mathf.Tau)) * radius;

        private static void Quad(List<(Vector2, bool)> to, Vector2 a, Vector2 b, Vector2 c, Vector2 d, bool accent)
        {
            foreach (Vector2 p in new[] { a, b, c, a, c, d }) to.Add((p, accent));
        }

        private static void Turbine(List<(Vector2, bool)> to)
        {
            const int blades = 7, steps = 6;
            for (int n = 0; n < blades; n++)
            {
                for (int k = 0; k < steps; k++)
                {
                    // Each blade sweeps back as it goes out, and widens.
                    Vector2 P(int s, float edge) { float f = s / (float)steps; return Round((n + edge * (0.30f + 0.32f * f)) / blades + 0.16f * f * f, Mathf.Lerp(0.17f, 0.5f, f)); }
                    Quad(to, P(k, 0.0f), P(k + 1, 0.0f), P(k + 1, 1.0f), P(k, 1.0f), false);
                }
            }

            for (int k = 0; k < 16; k++) { to.Add((Vector2.Zero, true)); to.Add((Round(k / 16.0f, 0.12f), true)); to.Add((Round((k + 1) / 16.0f, 0.12f), true)); }
        }

        private static void Wave(List<(Vector2, bool)> to)
        {
            for (int half = 0; half < 2; half++)
            {
                var shift = new Vector2(half == 0 ? -0.10f : 0.10f, 0.0f);
                for (int k = 0; k < 16; k++)
                {
                    float a = (half + k / 16.0f) * 0.5f, b = (half + (k + 1) / 16.0f) * 0.5f;
                    Quad(to, Round(a, 0.29f) + shift, Round(a, 0.40f) + shift, Round(b, 0.40f) + shift, Round(b, 0.29f) + shift, half == 1);
                }
            }
        }

        private static void Drum(List<(Vector2, bool)> to)
        {
            for (int k = 0; k < 6; k++)
            {
                float a = (k + 0.5f) / 6.0f, b = (k + 1.5f) / 6.0f;
                Quad(to, Round(a, 0.38f), Round(a, 0.53f), Round(b, 0.53f), Round(b, 0.38f), false);
            }

            foreach (float y in new[] { -0.15f, 0.0f, 0.15f })
            {
                float x = y == 0.0f ? 0.25f : 0.18f;
                Quad(to, new Vector2(-x, y - 0.052f), new Vector2(-x, y + 0.052f), new Vector2(x, y + 0.052f), new Vector2(x, y - 0.052f), true);
            }
        }
    }

    /// <summary>A maker's logo in a menu, on a plate in its own color.</summary>
    public partial class BrandLogo : Control
    {
        private BrandMark _brand;

        public BrandLogo() { MouseFilter = MouseFilterEnum.Ignore; }

        public void Show(BrandMark brand) { _brand = brand; QueueRedraw(); }

        public override void _Draw()
        {
            if (_brand == null) return;
            float high = Size.Y * 0.62f, wide = _brand.Wide * high + Size.Y * 0.7f;
            DrawRect(new Rect2(0.0f, 0.0f, wide, Size.Y), _brand.Ground);
            IReadOnlyList<(Vector2 at, bool accent)> shape = _brand.Shape();
            var middle = new Vector2(wide * 0.5f, Size.Y * 0.5f);
            for (int i = 0; i + 2 < shape.Count; i += 3)
            {
                Vector2 P(int k) => middle + new Vector2(shape[k].at.X, -shape[k].at.Y) * high;
                Color c = shape[i].accent ? _brand.Accent : _brand.Ink;
                DrawPrimitive(new[] { P(i), P(i + 1), P(i + 2) }, new[] { c, c, c }, null);
            }
        }
    }
}
