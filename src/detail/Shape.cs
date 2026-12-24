using Godot;
using System;

namespace HoverRacer
{
    /// <summary>
    /// Builds a small flat-shaded mesh out of boxes, tubes, balls and lofted
    /// hulls. Each vertex colour's alpha says what the surface is made of; the
    /// scenery's shaders read it.
    /// </summary>
    public class Shape
    {
        // What a surface is made of. The Tint kinds take each copy's own colour.
        public const float Matte = 1.0f, MatteTint = 0.9f, Gloss = 0.8f, GlossTint = 0.7f, Cloth = 0.5f, Glass = 0.4f, Light = 0.2f, LightTint = 0.1f;

        private readonly SurfaceTool _st = new SurfaceTool();
        public Transform3D At = Transform3D.Identity;

        public Shape() { _st.Begin(Mesh.PrimitiveType.Triangles); }

        public static Color Of(Color color, float kind) { return new Color(color, kind); }

        public ArrayMesh Done() { _st.Index(); return _st.Commit(); }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            a = At * a; b = At * b; c = At * c;
            Vector3 n = (c - a).Cross(b - a);
            if (n.LengthSquared() < 1e-12f) return;
            n = n.Normalized();
            foreach (Vector3 p in new[] { a, b, c })
            {
                _st.SetNormal(n);
                _st.SetColor(color);
                _st.AddVertex(p);
            }
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color) { Tri(a, b, c, color); Tri(a, c, d, color); }

        public void Box(float x, float y, float z, float wide, float high, float deep, Color color) { Box(new Vector3(x, y, z), new Vector3(wide, high, deep), color); }

        /// <summary>A box round a centre.</summary>
        public void Box(Vector3 c, Vector3 size, Color color) { Frustum(c - Vector3.Up * size.Y * 0.5f, size.X, size.Z, size.X, size.Z, size.Y, Vector3.Zero, color); }

        /// <summary>A box whose top may be smaller than its foot and shifted sideways.</summary>
        public void Frustum(Vector3 foot, float wide0, float deep0, float wide1, float deep1, float high, Vector3 shift, Color color, bool ends = true)
        {
            Vector3 P(float sx, float sz, bool top) => foot + new Vector3(sx * (top ? wide1 : wide0) * 0.5f, top ? high : 0.0f, sz * (top ? deep1 : deep0) * 0.5f) + (top ? shift : Vector3.Zero);
            Vector3 a = P(-1, -1, false), b = P(1, -1, false), c = P(1, 1, false), d = P(-1, 1, false);
            Vector3 e = P(-1, -1, true), f = P(1, -1, true), g = P(1, 1, true), h = P(-1, 1, true);
            Quad(b, a, e, f, color);
            Quad(d, c, g, h, color);
            Quad(a, d, h, e, color);
            Quad(c, b, f, g, color);
            if (!ends) return;
            Quad(e, h, g, f, color);
            Quad(a, b, c, d, color);
        }

        /// <summary>A round bar from a to b; its two ends may differ in thickness.</summary>
        public void Tube(Vector3 a, Vector3 b, float r0, float r1, int sides, Color color, bool caps = false)
        {
            Vector3 z = (b - a).Normalized(), x = z.Cross(Mathf.Abs(z.Y) > 0.95f ? Vector3.Right : Vector3.Up).Normalized(), y = z.Cross(x);
            for (int k = 0; k < sides; k++)
            {
                float t0 = Mathf.Tau * k / sides, t1 = Mathf.Tau * (k + 1) / sides;
                Vector3 d0 = x * Mathf.Cos(t0) + y * Mathf.Sin(t0), d1 = x * Mathf.Cos(t1) + y * Mathf.Sin(t1);
                Quad(a + d0 * r0, b + d0 * r1, b + d1 * r1, a + d1 * r0, color);
                if (!caps) continue;
                Tri(a, a + d0 * r0, a + d1 * r0, color);
                Tri(b, b + d1 * r1, b + d0 * r1, color);
            }
        }

        public void Bar(Vector3 a, Vector3 b, float thick, Color color) { Tube(a, b, thick * 0.6f, thick * 0.6f, 4, color); }

        /// <summary>A ball, or the part of one between two heights (-1 to 1), stretched to any size.</summary>
        public void Ball(Vector3 c, Vector3 size, int around, int up, Color color, float from = -1.0f, float to = 1.0f, Func<Vector3, float> lump = null)
        {
            Vector3 P(int i, int k)
            {
                float v = Mathf.Lerp(Mathf.Asin(from), Mathf.Asin(to), k / (float)up), u = Mathf.Tau * (i % around) / around + (k % 2) * 0.4f;
                var d = new Vector3(Mathf.Cos(v) * Mathf.Cos(u), Mathf.Sin(v), Mathf.Cos(v) * Mathf.Sin(u));
                return c + d * size * 0.5f * (lump != null ? lump(d) : 1.0f);
            }

            for (int k = 0; k < up; k++)
            {
                for (int i = 0; i < around; i++)
                {
                    Quad(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), color);
                }
            }
        }

        /// <summary>A railing along the points: a top bar, a middle wire and posts.</summary>
        public void Rail(Vector3[] line, float high, float thick, Color color, int posts = 1, bool wire = true)
        {
            Vector3 up = Vector3.Up * high;
            for (int k = 0; k < line.Length - 1; k++)
            {
                Bar(line[k] + up, line[k + 1] + up, thick, color);
                if (wire) Bar(line[k] + up * 0.5f, line[k + 1] + up * 0.5f, thick * 0.6f, color);
                for (int n = 0; n < posts; n++)
                {
                    Vector3 p = line[k].Lerp(line[k + 1], n / (float)posts);
                    Bar(p, p + up, thick, color);
                }
            }

            Bar(line[line.Length - 1], line[line.Length - 1] + up, thick, color);
        }
    }
}
