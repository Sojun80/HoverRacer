using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Shape's finer brother: rounded, smooth-shaded parts and walls with real openings, for scenery seen from
    /// close by. Every point knows how far along and across its piece it is in metres, so CraftedLook can draw
    /// wood grain, masonry or quilting on it. The colour's alpha says what it is made of, one of the kinds below.
    /// Which way round a face is given doesn't matter: it is turned to match its normal.
    /// </summary>
    public class SmoothShape
    {
        // What a surface is made of. The Tint kinds take each copy's own colour.
        public const int Paint = 0, Wood = 1, Plaster = 2, Stone = 3, Snow = 4, Cloth = 5, Metal = 6, Window = 7, Lamp = 8, TintCloth = 9, Trousers = 10, Hat = 11, Skin = 12, Ice = 13, TintPaint = 14, Banner = 15;

        private readonly SurfaceTool _st = new SurfaceTool();
        /// <summary>Where the next pieces go.</summary>
        public Transform3D At = Transform3D.Identity;
        /// <summary>Two free numbers for every point: which limb it belongs to on a person, the size of a window, how far out on a flag.</summary>
        public Vector2 Extra;

        public SmoothShape() { _st.Begin(Mesh.PrimitiveType.Triangles); }

        public static Color Of(Color color, int kind) => new Color(color, kind / 15.0f);
        public static Color Of(float r, float g, float b, int kind) => new Color(r, g, b, kind / 15.0f);

        public ArrayMesh Done() { _st.Index(); return _st.Commit(); }

        // ---- Points and faces ------------------------------------------------

        private void Corner(Vector3 p, Vector3 n, Vector2 uv, Color color)
        {
            _st.SetNormal(n);
            _st.SetColor(color);
            _st.SetUV(uv);
            _st.SetUV2(Extra);
            _st.AddVertex(p);
        }

        /// <summary>A triangle with its own normal at each corner.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Vector2 ua, Vector2 ub, Vector2 uc, Color color)
        {
            a = At * a; b = At * b; c = At * c;
            na = (At.Basis * na).Normalized(); nb = (At.Basis * nb).Normalized(); nc = (At.Basis * nc).Normalized();
            Vector3 n = (c - a).Cross(b - a);
            if (n.LengthSquared() < 1e-12f) return;
            if (n.Dot(na + nb + nc) < 0.0f) { (b, c) = (c, b); (nb, nc) = (nc, nb); (ub, uc) = (uc, ub); }
            Corner(a, na, ua, color); Corner(b, nb, ub, color); Corner(c, nc, uc, color);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Color color)
        {
            Vector3 u = (b - a).Normalized(), v = n.Cross(u);
            Vector2 Uv(Vector3 p) => new Vector2((p - a).Dot(u), (p - a).Dot(v));
            Tri(a, b, c, n, n, n, Uv(a), Uv(b), Uv(c), color);
        }

        /// <summary>A flat face seen from `outward`, its grain running from a to b.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color color)
        {
            Vector3 n = (c - a).Cross(b - d).Normalized();
            if (n.Dot(outward) < 0.0f) n = -n;
            float w = a.DistanceTo(b), h = a.DistanceTo(d);
            var ua = new Vector2(0, 0); var ub = new Vector2(w, 0); var uc = new Vector2(w, h); var ud = new Vector2(0, h);
            Tri(a, b, c, n, n, n, ua, ub, uc, color);
            Tri(a, c, d, n, n, n, ua, uc, ud, color);
        }

        /// <summary>A piece of a flag or banner: Extra tells the shader how far each corner is from the pole at x = `pole`.</summary>
        public void Flutter(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Color color, float pole)
        {
            if ((c - a).Cross(b - a).Dot(n) < 0.0f) (b, c) = (c, b);
            Vector2 was = Extra;
            foreach (Vector3 p in new[] { a, b, c })
            {
                Extra = new Vector2(p.X - pole, 0);
                Corner(At * p, (At.Basis * n).Normalized(), new Vector2(p.X, p.Y), color);
            }

            Extra = was;
        }

        // ---- Boxes ----------------------------------------------------------------

        /// <summary>A beam or a board: its grain runs the long way. A bevel takes the edge off, which catches the light.</summary>
        public void Box(Vector3 c, Vector3 size, Color color, float bevel = 0.0f)
        {
            Vector3 h = size * 0.5f, i = h - Vector3.One * bevel;
            bool laid = Mathf.RoundToInt(color.A * 15.0f) == Stone; // courses of stone always lie flat
            int grain = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
            if (laid && grain == 1) grain = size.X >= size.Z ? 0 : 2;
            Vector3 Axis(int k) => k == 0 ? Vector3.Right : k == 1 ? Vector3.Up : Vector3.Back;
            for (int k = 0; k < 3; k++)
            {
                int u = (k + 1) % 3, v = (k + 2) % 3;
                if (laid ? u == 1 : v == grain) (u, v) = (v, u);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 n = Axis(k) * s, m = c + n * h[k], du = Axis(u) * i[u], dv = Axis(v) * i[v];
                    Quad(m - du - dv, m + du - dv, m + du + dv, m - du + dv, n, color);
                    if (bevel <= 0.0f || k == grain) continue;
                    // The two long edges beside this face, each made once.
                    int e = 3 - k - grain;
                    if (e < k) continue;
                    for (int t = -1; t <= 1; t += 2)
                    {
                        Vector3 along = Axis(grain) * i[grain], a = c + n * h[k] + Axis(e) * t * i[e], b = c + n * i[k] + Axis(e) * t * h[e];
                        Quad(a - along, a + along, b + along, b - along, n + Axis(e) * t, color);
                    }
                }
            }
        }

        /// <summary>A square bar from a to b.</summary>
        public void Bar(Vector3 a, Vector3 b, float wide, float deep, Color color)
        {
            Vector3 z = (b - a).Normalized(), x = z.Cross(Mathf.Abs(z.Y) > 0.95f ? Vector3.Back : Vector3.Up).Normalized(), y = z.Cross(x);
            Transform3D was = At;
            At = was * new Transform3D(new Basis(x, y, z), (a + b) * 0.5f);
            Box(Vector3.Zero, new Vector3(wide, deep, a.DistanceTo(b)), color);
            At = was;
        }

        // ---- Round things ---------------------------------------------------------

        /// <summary>A round bar with smooth sides. From and to pick part of the way round, in turns, starting sideways and going up. Caps close its ends, or only the first.</summary>
        public void Tube(Vector3 a, Vector3 b, float r0, float r1, int sides, Color color, bool caps = false, Color? end = null, float from = 0.0f, float to = 1.0f, bool both = true)
        {
            Vector3 z = (b - a).Normalized(), x = z.Cross(Mathf.Abs(z.Y) > 0.95f ? Vector3.Back : Vector3.Up).Normalized(), y = x.Cross(z);
            float length = a.DistanceTo(b), lean = (r0 - r1) / Mathf.Max(length, 0.001f);
            for (int k = 0; k < sides; k++)
            {
                float t0 = Mathf.Lerp(from, to, k / (float)sides) * Mathf.Tau, t1 = Mathf.Lerp(from, to, (k + 1) / (float)sides) * Mathf.Tau;
                Vector3 d0 = x * Mathf.Cos(t0) + y * Mathf.Sin(t0), d1 = x * Mathf.Cos(t1) + y * Mathf.Sin(t1), n0 = d0 + z * lean, n1 = d1 + z * lean;
                float v0 = t0 * r0, v1 = t1 * r0;
                Tri(a + d0 * r0, b + d0 * r1, b + d1 * r1, n0, n0, n1, new Vector2(0, v0), new Vector2(length, v0), new Vector2(length, v1), color);
                Tri(a + d0 * r0, b + d1 * r1, a + d1 * r0, n0, n1, n1, new Vector2(0, v0), new Vector2(length, v1), new Vector2(0, v1), color);
                if (!caps) continue;
                Color c = end ?? color;
                Tri(a, a + d0 * r0, a + d1 * r0, -z, c);
                if (both) Tri(b, b + d0 * r1, b + d1 * r1, z, c);
            }
        }

        /// <summary>A skin over a grid of points, smooth all over. `around`: the last column meets the first.</summary>
        public void Grid(Func<int, int, Vector3> at, int wide, int tall, Color color, bool around = false, Func<Vector3, Vector3> outward = null)
        {
            int columns = around ? wide : wide + 1;
            var p = new Vector3[columns, tall + 1];
            for (int i = 0; i < columns; i++) for (int k = 0; k <= tall; k++) p[i, k] = at(i, k);
            Vector3 G(int i, int k) => p[around ? Mathf.PosMod(i, wide) : Mathf.Clamp(i, 0, wide), Mathf.Clamp(k, 0, tall)];
            Vector3 middle = Vector3.Zero;
            foreach (Vector3 q in p) middle += q / p.Length;
            Vector3 N(int i, int k)
            {
                Vector3 n = (G(i + 1, k) - G(i - 1, k)).Cross(G(i, k + 1) - G(i, k - 1));
                if (n.LengthSquared() < 1e-12f) n = G(i, k) - G(i, k == 0 ? 1 : k - 1); // a pole, where a whole row meets
                n = n.Normalized();
                return n.Dot(outward != null ? outward(G(i, k)) : G(i, k) - middle) < 0.0f ? -n : n;
            }

            var u = new float[wide + 1, tall + 1];
            var v = new float[wide + 1, tall + 1];
            for (int i = 0; i <= wide; i++)
            {
                for (int k = 0; k <= tall; k++)
                {
                    u[i, k] = i == 0 ? 0.0f : u[i - 1, k] + G(i, k).DistanceTo(G(i - 1, k));
                    v[i, k] = k == 0 ? 0.0f : v[i, k - 1] + G(i, k).DistanceTo(G(i, k - 1));
                }
            }

            Vector2 Uv(int i, int k) => new Vector2(u[i, k], v[i, k]);
            for (int i = 0; i < wide; i++)
            {
                for (int k = 0; k < tall; k++)
                {
                    Tri(G(i, k), G(i + 1, k), G(i + 1, k + 1), N(i, k), N(i + 1, k), N(i + 1, k + 1), Uv(i, k), Uv(i + 1, k), Uv(i + 1, k + 1), color);
                    Tri(G(i, k), G(i + 1, k + 1), G(i, k + 1), N(i, k), N(i + 1, k + 1), N(i, k + 1), Uv(i, k), Uv(i + 1, k + 1), Uv(i, k + 1), color);
                }
            }
        }

        /// <summary>A body through rings, round `foot`: how high, half width, half depth, and how far forward each is. Closed at both ends.</summary>
        public void Body((float y, float wide, float deep, float z)[] rings, int sides, Color color, Vector3 foot = default)
        {
            Grid((i, k) =>
            {
                float t = Mathf.Tau * i / sides;
                return foot + new Vector3(Mathf.Cos(t) * rings[k].wide, rings[k].y, Mathf.Sin(t) * rings[k].deep + rings[k].z);
            }, sides, rings.Length - 1, color, true, p =>
            {
                // Away from the middle of the ring at this height.
                float y = p.Y - foot.Y, z = rings[0].z;
                foreach (var r in rings) if (r.y <= y + 0.001f) z = r.z;
                return new Vector3(p.X - foot.X, 0.0f, p.Z - foot.Z - z);
            });
            for (int end = 0; end < 2; end++)
            {
                var r = rings[end == 0 ? 0 : ^1];
                Vector3 P(int i) { float t = Mathf.Tau * i / sides; return foot + new Vector3(Mathf.Cos(t) * r.wide, r.y, Mathf.Sin(t) * r.deep + r.z); }
                for (int i = 0; i < sides; i++) Tri(foot + new Vector3(0, r.y, r.z), P(i), P(i + 1), end == 0 ? Vector3.Down : Vector3.Up, color);
            }
        }

        /// <summary>A turned thing on the y axis, like a table leg: radius and height, from the foot up.</summary>
        public void Turned((float r, float y)[] line, int sides, Color color, Vector3 at = default)
        {
            Vector3 P(int i, int k) { float t = Mathf.Tau * i / sides; return at + new Vector3(Mathf.Cos(t) * line[k].r, line[k].y, Mathf.Sin(t) * line[k].r); }
            float round = 0.0f;
            for (int k = 0; k < line.Length - 1; k++)
            {
                float dr = line[k + 1].r - line[k].r, dy = line[k + 1].y - line[k].y, long_ = Mathf.Sqrt(dr * dr + dy * dy);
                for (int i = 0; i < sides; i++)
                {
                    Vector3 N(int m) { float t = Mathf.Tau * m / sides; return new Vector3(Mathf.Cos(t) * dy, -dr, Mathf.Sin(t) * dy); }
                    float u0 = i * Mathf.Tau * line[k].r / sides, u1 = (i + 1) * Mathf.Tau * line[k].r / sides;
                    Tri(P(i, k), P(i, k + 1), P(i + 1, k + 1), N(i), N(i), N(i + 1), new Vector2(round, u0), new Vector2(round + long_, u0), new Vector2(round + long_, u1), color);
                    Tri(P(i, k), P(i + 1, k + 1), P(i + 1, k), N(i), N(i + 1), N(i + 1), new Vector2(round, u0), new Vector2(round + long_, u1), new Vector2(round, u1), color);
                }

                round += long_;
            }
        }

        /// <summary>A ball, or the part of one between two heights (-1 to 1), stretched to any size.</summary>
        public void Ball(Vector3 c, Vector3 size, int around, int up, Color color, float from = -1.0f, float to = 1.0f, Func<Vector3, float> lump = null)
        {
            Grid((i, k) =>
            {
                float v = Mathf.Lerp(Mathf.Asin(from), Mathf.Asin(to), k / (float)up), t = Mathf.Tau * i / around;
                var d = new Vector3(Mathf.Cos(v) * Mathf.Cos(t), Mathf.Sin(v), Mathf.Cos(v) * Mathf.Sin(t));
                return c + d * size * 0.5f * (lump != null ? lump(d) : 1.0f);
            }, around, up, color, true, p => p - c);
        }

        // ---- Walls ------------------------------------------------------------------

        /// <summary>A hole in a wall: its middle and its foot, how wide and how high.</summary>
        public readonly record struct Hole(float X, float Y, float Wide, float High);

        /// <summary>
        /// A flat wall in x and y, facing +z at z = 0, with holes in it and the cut sides of each hole `thick` deep.
        /// Its grain runs along x.
        /// </summary>
        public void Wall(float x0, float x1, float y0, float y1, IReadOnlyList<Hole> holes, float thick, Color color, Color? cut = null)
        {
            var ys = new SortedSet<float> { y0, y1 };
            foreach (Hole h in holes)
            {
                ys.Add(Mathf.Clamp(h.Y, y0, y1));
                ys.Add(Mathf.Clamp(h.Y + h.High, y0, y1));
            }

            float low = y0;
            foreach (float high in ys)
            {
                if (high - low < 0.001f) continue;
                float at = x0, middle = (low + high) * 0.5f;
                var across = new List<Hole>();
                foreach (Hole h in holes) if (middle > h.Y && middle < h.Y + h.High) across.Add(h);
                across.Sort((a, b) => a.X.CompareTo(b.X));
                foreach (Hole h in across) { Piece(at, h.X - h.Wide * 0.5f, low, high); at = h.X + h.Wide * 0.5f; }
                Piece(at, x1, low, high);
                low = high;
            }

            void Piece(float a, float b, float c, float d)
            {
                if (b - a < 0.001f) return;
                Vector3 n = Vector3.Back;
                Vector2 Uv(float x, float y) => new Vector2(x, y);
                Tri(new Vector3(a, c, 0), new Vector3(b, c, 0), new Vector3(b, d, 0), n, n, n, Uv(a, c), Uv(b, c), Uv(b, d), color);
                Tri(new Vector3(a, c, 0), new Vector3(b, d, 0), new Vector3(a, d, 0), n, n, n, Uv(a, c), Uv(b, d), Uv(a, d), color);
            }

            foreach (Hole h in holes)
            {
                float a = h.X - h.Wide * 0.5f, b = h.X + h.Wide * 0.5f, c = h.Y, d = h.Y + h.High;
                Color side = cut ?? color;
                Quad(new Vector3(a, c, 0), new Vector3(a, d, 0), new Vector3(a, d, -thick), new Vector3(a, c, -thick), Vector3.Right, side);
                Quad(new Vector3(b, c, 0), new Vector3(b, d, 0), new Vector3(b, d, -thick), new Vector3(b, c, -thick), Vector3.Left, side);
                Quad(new Vector3(a, c, 0), new Vector3(b, c, 0), new Vector3(b, c, -thick), new Vector3(a, c, -thick), Vector3.Up, side);
                Quad(new Vector3(a, d, 0), new Vector3(b, d, 0), new Vector3(b, d, -thick), new Vector3(a, d, -thick), Vector3.Down, side);
            }
        }

        /// <summary>A pane that looks into a room, facing +z: its middle foot, size, and which of many rooms (0 to 1). `lit` 0 is an empty, dark one.</summary>
        public void Pane(float x, float y, float z, float wide, float high, float room, float lit = 1.0f)
        {
            Vector2 was = Extra;
            Extra = new Vector2(wide, high);
            Color c = Of(room, lit, 0.0f, Window);
            Vector3 P(float sx, float sy) => new Vector3(x + sx * wide * 0.5f, y + sy * high, z);
            Vector3 n = Vector3.Back;
            Tri(P(-1, 0), P(1, 0), P(1, 1), n, n, n, new Vector2(0, 0), new Vector2(wide, 0), new Vector2(wide, high), c);
            Tri(P(-1, 0), P(1, 1), P(-1, 1), n, n, n, new Vector2(0, 0), new Vector2(wide, high), new Vector2(0, high), c);
            Extra = was;
        }
    }
}
