using Godot;
using System;
using MeshPart = HoverRacer.CraftModel.MeshPart;

namespace HoverRacer
{
    /// <summary>
    /// Building blocks for car hulls, wings, fins, jet pods and exhausts.
    /// Parts on the right-hand side are mirrored by drawing them again with MeshPart.Side = -1.
    /// </summary>
    internal static class HullKit
    {
        /// <summary>
        /// A skin over rings of points, front ring first. Seen from behind, each ring runs clockwise
        /// from the top. Open rings (closed = false) are right-hand halves, from top centre to bottom centre.
        /// </summary>
        public static void Skin(MeshPart part, Vector3[][] rings, bool closed, Func<int, int, Color> color, bool front = true, bool back = true)
        {
            int count = rings[0].Length;
            for (int i = 0; i + 1 < rings.Length; i++)
            {
                for (int k = 0; k < (closed ? count : count - 1); k++)
                {
                    int m = (k + 1) % count;
                    Vector3 a = rings[i][k], b = rings[i][m], c = rings[i + 1][m], d = rings[i + 1][k];
                    Vector3 outward = (c - a).Cross(b - a) + (d - a).Cross(c - a);
                    part.Quad(a, b, c, d, outward, color(i, k));
                }
            }

            if (front) Cap(part, rings[0], Vector3.Forward, color(0, 0).Darkened(0.35f));
            if (back) Cap(part, rings[^1], Vector3.Back, color(rings.Length - 2, 0).Darkened(0.45f));
        }

        public static void Cap(MeshPart part, Vector3[] ring, Vector3 outward, Color color)
        {
            for (int k = 1; k + 1 < ring.Length; k++) part.Tri(ring[0], ring[k], ring[k + 1], outward, color);
        }

        /// <summary>Right-hand half of a body's cross section: top centre, shoulder, waist, belly, bottom centre.</summary>
        public static Vector3[] Half(float z, float top, float shoulderX, float shoulderY, float waistX, float waistY, float bellyX, float bellyY)
        {
            return new[] { new Vector3(0, top, z), new Vector3(shoulderX, shoulderY, z), new Vector3(waistX, waistY, z), new Vector3(bellyX, bellyY, z), new Vector3(0, bellyY, z) };
        }

        /// <summary>A round (or many-sided) ring.</summary>
        public static Vector3[] Ring(float x, float y, float z, float rx, float ry, int sides, float turn = 0.5f)
        {
            var ring = new Vector3[sides];
            for (int k = 0; k < sides; k++)
            {
                float a = Mathf.Tau * (k + turn) / sides;
                ring[k] = new Vector3(x + Mathf.Sin(a) * rx, y + Mathf.Cos(a) * ry, z);
            }

            return ring;
        }

        /// <summary>A rectangle with cut corners.</summary>
        public static Vector3[] Box(float x, float y, float z, float halfWidth, float halfHeight, float cut)
        {
            float w = halfWidth, h = halfHeight;
            return new[]
            {
                new Vector3(x - w + cut, y + h, z), new Vector3(x + w - cut, y + h, z), new Vector3(x + w, y + h - cut, z), new Vector3(x + w, y - h + cut, z),
                new Vector3(x + w - cut, y - h, z), new Vector3(x - w + cut, y - h, z), new Vector3(x - w, y - h + cut, z), new Vector3(x - w, y + h - cut, z),
            };
        }

        /// <summary>
        /// A flat wing or fin: a convex outline with a thickness. Edges listed in glow
        /// (edge i runs from point i to the next) get a glowing rim, drawn on both faces too.
        /// </summary>
        public static void Plate(MeshPart paint, MeshPart lines, Vector3[] outline, float thickness, Color faceUp, Color faceDown, Color rim, float lineWidth, params int[] glow)
        {
            int n = outline.Length;
            Vector3 normal = Vector3.Zero, middle = Vector3.Zero;
            for (int k = 0; k < n; k++)
            {
                normal += (outline[k] - outline[0]).Cross(outline[(k + 1) % n] - outline[0]);
                middle += outline[k] / n;
            }

            normal = normal.Normalized();
            if (normal.Y < -0.001f || (Mathf.Abs(normal.Y) <= 0.001f && normal.X < 0.0f)) normal = -normal;
            Vector3 half = normal * thickness * 0.5f, raise = normal * 0.004f;
            for (int k = 1; k + 1 < n; k++)
            {
                paint.Tri(outline[0] + half, outline[k] + half, outline[k + 1] + half, normal, faceUp);
                paint.Tri(outline[0] - half, outline[k] - half, outline[k + 1] - half, -normal, faceDown);
            }

            for (int k = 0; k < n; k++)
            {
                Vector3 a = outline[k], b = outline[(k + 1) % n];
                Vector3 outward = (b - a).Cross(normal).Normalized();
                if (outward.Dot((a + b) * 0.5f - middle) < 0.0f) outward = -outward;
                bool lit = Array.IndexOf(glow, k) >= 0;
                (lit ? lines : paint).Quad(a + half, b + half, b - half, a - half, outward, lit ? Colors.White : rim);
                if (lit)
                {
                    Vector3 along = (b - a).Normalized();
                    Vector3 ai = a - outward * lineWidth, bi = b - outward * lineWidth;
                    lines.Quad(a + half + raise, b + half + raise, bi + half + raise, ai + half + raise, normal, Colors.White);
                    lines.Quad(a - half - raise, b - half - raise, bi - half - raise, ai - half - raise, -normal, Colors.White);
                }
            }
        }

        /// <summary>A thin glowing line from a to b, facing a direction.</summary>
        public static void Line(MeshPart lines, Vector3 a, Vector3 b, Vector3 facing, float width)
        {
            Vector3 across = (b - a).Cross(facing).Normalized() * width * 0.5f;
            Vector3 raise = facing.Normalized() * 0.006f;
            lines.Quad(a - across + raise, b - across + raise, b + across + raise, a + across + raise, facing, Colors.White);
        }

        /// <summary>The collar round one of the four corner jets, reaching down into the body.</summary>
        public static void JetPod(MeshPart paint, int jet, Vector3 at, float radius, float depth,
            Color side, Color rim, Color inside, Basis? wing = null)
        {
            int n = paint.Sides(10);
            var t = new Transform3D(wing ?? CraftModel.JetBasis(jet), at);
            for (int i = 0; i < n; i++)
            {
                Vector3 d0 = Flat(i, n), d1 = Flat(i + 1, n), lip = new Vector3(0, 0.03f, 0), mid = d0 + d1;
                Vector3 r0 = t * (d0 * radius * 1.24f), r1 = t * (d1 * radius * 1.24f);
                Vector3 foot0 = r0 * new Vector3(1, 0, 1) + d0 * radius * 0.25f + Vector3.Up * (at.Y - depth), foot1 = r1 * new Vector3(1, 0, 1) + d1 * radius * 0.25f + Vector3.Up * (at.Y - depth);
                if (wing.HasValue)
                {
                    foot0 = t * (d0 * radius * 1.41f - Vector3.Up * depth);
                    foot1 = t * (d1 * radius * 1.41f - Vector3.Up * depth);
                }
                paint.Quad(r0, r1, foot1, foot0, mid + Vector3.Up * 0.3f, side);
                paint.Quad(r0, r1, t * (d1 * radius * 1.1f + lip), t * (d0 * radius * 1.1f + lip), t.Basis * (mid + Vector3.Up), rim);
                paint.Quad(t * (d0 * radius * 1.1f + lip), t * (d1 * radius * 1.1f + lip), t * (d1 * radius), t * (d0 * radius), t.Basis * (Vector3.Up - mid * 0.3f), inside);
                paint.Tri(t * new Vector3(0, -0.01f, 0), t * (d0 * radius + new Vector3(0, -0.01f, 0)), t * (d1 * radius + new Vector3(0, -0.01f, 0)), t.Basis.Y, inside); // a floor, so no light shows through
            }
        }

        /// <summary>An exhaust: a tube flaring to a bright rim, dark inside. length is how far it runs forward.</summary>
        public static void Exhaust(MeshPart paint, CarNozzle nozzle, float length, int sides, Color skin, Color rim, Color inside, float plug = 0.0f)
        {
            sides = paint.Sides(sides);
            Vector3 c = nozzle.Centre;
            float rx = nozzle.Radius * nozzle.Stretch.X, ry = nozzle.Radius * nozzle.Stretch.Y;
            Vector3[] At(float z, float s) => Ring(c.X, c.Y, c.Z + z, rx * s, ry * s, sides);
            Skin(paint, new[] { At(-length, 0.9f), At(-length * 0.3f, 1.16f), At(0.0f, 1.04f) }, true, (i, k) => i == 0 ? skin : skin.Darkened(0.35f), true, false);
            Vector3[] outer = At(0.0f, 1.04f), inner = At(0.0f, 0.84f), deep = At(-0.12f, 0.78f);
            for (int k = 0; k < sides; k++)
            {
                int m = (k + 1) % sides;
                paint.Quad(outer[k], outer[m], inner[m], inner[k], Vector3.Back, rim);
                paint.Quad(inner[k], inner[m], deep[m], deep[k], c - (inner[k] + inner[m]) * 0.5f, inside);
            }

            Cap(paint, deep, Vector3.Back, inside); // behind the glow, so no light shows through
            if (plug <= 0.0f) return;
            // A steel cone in the middle, so a big exhaust reads as a ring of fire and not a white disc.
            Vector3[] foot = At(-0.07f, 0.84f * plug), mid2 = At(0.02f, 0.62f * plug);
            for (int k = 0; k < sides; k++)
            {
                int m = (k + 1) % sides;
                Vector3 outward = (foot[k] + foot[m]) * 0.5f - c;
                paint.Quad(foot[k], foot[m], mid2[m], mid2[k], outward + Vector3.Back * 0.1f, skin.Darkened(0.35f));
                paint.Tri(mid2[k], mid2[m], c + new Vector3(0, 0, 0.16f), outward + Vector3.Back * 0.3f, skin.Darkened(0.15f));
            }
        }

        private static Vector3 Flat(int i, int n)
        {
            float a = Mathf.Tau * i / n;
            return new Vector3(Mathf.Cos(a), 0.0f, Mathf.Sin(a));
        }
    }
}
