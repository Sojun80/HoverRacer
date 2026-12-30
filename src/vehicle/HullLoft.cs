using System;
using Godot;
using MeshPart = HoverRacer.CraftModel.MeshPart;

namespace HoverRacer
{
    /// <summary>
    /// A body loft. Section numbers and edge numbers are also surface coordinates,
    /// so a stripe or canopy frame can follow the paint at any tessellation.
    /// </summary>
    internal sealed class HullLoft
    {
        private readonly Vector3[][] _rows;
        private readonly bool _closed;
        private readonly int _edges;
        private readonly int _steps;
        private readonly float _round;

        private HullLoft(MeshPart part, Vector3[][] rows, bool closed, float round)
        {
            _rows = rows;
            _closed = closed;
            _edges = rows[0].Length - (closed ? 0 : 1);
            _steps = part.Detail * 2;
            _round = round;
        }

        // Teardrop glazing. The first and last sections sink into the deck.
        public static void Bubble(MeshPart glass, float x, float z, float y, float length, float width,
            float rise, Color tint, float rake = 0)
        {
            Vector3[] Section(float t, float w, float h, float drop)
            {
                return HullKit.Ring(x, y + rake * t - drop, z + length * t, width * w, rise * h, 10, 0);
            }
            Vector3[][] sections =
            {
                Section(-1, 0.18f, 0.23f, 0.075f),
                Section(-0.64f, 0.73f, 0.70f, 0.025f),
                Section(0.04f, 1.04f, 1.045f, 0),
                Section(0.56f, 0.93f, 0.90f, 0.008f),
                Section(1, 0.36f, 0.25f, 0.074f)
            };
            var shell = Body(glass, sections, true, (i, k) =>
                k is 0 or 9 ? tint : tint.Darkened(k is 1 or 8 ? 0.22f : 0.43f), 0.5f);
            if (glass.Detail < 2) return;
            for (int row = 1; row <= 3; row += 2)
            {
                if (row == 1 && glass.Detail < 3) continue;
                for (int k = -2 * shell._steps; k < 2 * shell._steps; k++)
                {
                    float f = (float)k / shell._steps;
                    float angle = Mathf.Tau * f / 10;
                    Vector3 facing = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0);
                    float edge = f < 0 ? 10 + f : f;
                    HullDetail.Rail(glass, shell.At(row, edge), shell.At(row, edge + 1f / shell._steps),
                        facing, row == 1 ? 0.012f : 0.018f);
                }
            }
        }

        public static HullLoft Body(MeshPart part, Vector3[][] rows, bool closed,
            Func<int, int, Color> color, float round = 0.4f)
        {
            if (part.Detail == 0)
            {
                HullKit.Skin(part, rows, closed, color);
                return null;
            }

            var loft = new HullLoft(part, rows, closed, round);
            loft.Draw(part, color);
            return loft;
        }

        // Limit cubic tangents at each station. Flat runs stay flat where the
        // jets and vents sit, and a taper cannot overshoot the widest section.
        private static float Slope(float a, float b)
        {
            return a * b <= 0 ? 0 : 2 * a * b / (a + b);
        }

        private static Vector3 Tangent(Vector3 a, Vector3 b)
        {
            return new Vector3(Slope(a.X, b.X), Slope(a.Y, b.Y), 1);
        }

        private Vector3 Station(int i, int k, float t)
        {
            if (_closed) k = (k + _edges) % _edges;
            else if (k < 0 || k > _edges)
            {
                // Continue smoothly across the centre seam of a mirrored half.
                int edge = k < 0 ? 0 : _edges;
                Vector3 reflected = Station(i, 2 * edge - k, t);
                reflected.X = -reflected.X;
                return reflected;
            }

            Vector3 a = _rows[i][k], b = _rows[i + 1][k];
            float span = b.Z - a.Z;
            Vector3 slope = (b - a) / span;
            Vector3 before = i == 0 ? slope : (a - _rows[i - 1][k]) / (a.Z - _rows[i - 1][k].Z);
            Vector3 after = i + 2 == _rows.Length ? slope : (_rows[i + 2][k] - b) / (_rows[i + 2][k].Z - b.Z);
            float u = 1 - t;
            return a.Lerp(b, t * t * (3 - 2 * t)) +
                span * t * u * (u * Tangent(before, slope) - t * Tangent(slope, after));
        }

        public Vector3 At(float row, float edge)
        {
            int i = Math.Min((int)row, _rows.Length - 2);
            int k = Math.Min((int)edge, _edges - 1);
            float t = row - i, f = edge - k;
            Vector3 a = Station(i, k, t), b = Station(i, k + 1, t);
            Vector3 point = a.Lerp(b, f);
            // A quadratic fillet straddles each corner, retaining the flat centre
            // of the panel. The adjacent edges share both position and tangent.
            if (f < _round)
            {
                float d = _round - f;
                point += (Station(i, k - 1, t) + b - 2 * a) * (d * d / (4 * _round));
            }
            else if (f > 1 - _round)
            {
                float d = f + _round - 1;
                point += (a + Station(i, k + 2, t) - 2 * b) * (d * d / (4 * _round));
            }
            return point;
        }

        private void Draw(MeshPart part, Func<int, int, Color> color)
        {
            int height = (_rows.Length - 1) * _steps;
            int width = _edges * _steps;
            var points = new Vector3[height + 1, width + 1];
            var normals = new Vector3[height + 1, width + 1];
            for (int i = 0; i <= height; i++)
            {
                for (int k = 0; k <= width; k++)
                {
                    points[i, k] = At((float)i / _steps, (float)k / _steps);
                }
            }
            for (int i = 0; i <= height; i++)
            {
                for (int k = 0; k <= width; k++)
                {
                    Vector3 along = points[Math.Min(height, i + 1), k] - points[Math.Max(0, i - 1), k];
                    Vector3 across = points[i, k == width ? 1 : k + 1] - points[i, k == 0 ? width - 1 : k - 1];
                    if (!_closed && (k == 0 || k == width)) across = k == 0 ? Vector3.Right : Vector3.Left;
                    normals[i, k] = along.Cross(across).Normalized();
                }
            }
            for (int i = 0; i < height; i++)
            {
                for (int k = 0; k < width; k++)
                {
                    part.SmoothQuad(points[i, k], points[i, k + 1], points[i + 1, k + 1], points[i + 1, k],
                        normals[i, k], normals[i, k + 1], normals[i + 1, k + 1], normals[i + 1, k],
                        color(i / _steps, k / _steps));
                }
            }

            // Flat end plates have a sharp break in the normals.
            void End(int i, Vector3 facing, Color tint)
            {
                Vector3 centre = (points[i, 0] + points[i, _closed ? width / 2 : width]) * 0.5f;
                for (int k = 0; k < width; k++)
                {
                    part.Tri(centre, points[i, k], points[i, k + 1], facing, tint);
                }
            }
            End(0, Vector3.Forward, color(0, 0).Darkened(0.35f));
            End(height, Vector3.Back, color(_rows.Length - 2, 0).Darkened(0.45f));
        }

        public void Trim(MeshPart part, float start, float end, float edge, Vector3 facing, float width)
        {
            int n = Mathf.CeilToInt((end - start) * _steps);
            Vector3 a = At(start, edge);
            for (int i = 1; i <= n; i++)
            {
                Vector3 b = At(Mathf.Lerp(start, end, (float)i / n), edge);
                HullKit.Line(part, a, b, facing, width);
                a = b;
            }
        }
    }
}
