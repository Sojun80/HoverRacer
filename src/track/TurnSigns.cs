using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Signs that say how hard a turn is, early enough to act on: one yellow arrow for an easy one, two orange
    /// arrows for a hard one, three red arrows and brake boards for a hairpin. The same arrows, larger the
    /// harder it is, stand round the outside of the turn. Any track file gets them with the line "signs".
    /// </summary>
    public static class TurnSigns
    {
        private static readonly Color[] Colors3 = { new Color(1.0f, 0.80f, 0.10f), new Color(1.0f, 0.42f, 0.04f), new Color(0.90f, 0.05f, 0.05f) };
        private static readonly Color Back = new Color(0.05f, 0.05f, 0.06f), White = new Color(1.0f, 0.97f, 0.90f);
        private static readonly float[] Ahead = { 90.0f, 120.0f, 150.0f }; // metres before the turn

        /// <summary>How hard a turn is: 1 easy, 2 hard (slide or lift), 3 brake.</summary>
        public static int Severity(TrackPath path, TrackCorner c)
        {
            if (c.Braking) return 3;
            if (path.HasTube((c.From + c.To) / 2)) return 1; // a bowl holds a car at any speed
            float turned = 0.0f;
            for (int i = c.From; i < c.To; i++) turned += CoastKit.Flat(path.Tangents[path.Wrap(i)]).AngleTo(CoastKit.Flat(path.Tangents[path.Wrap(i + 1)]));
            float radius = (c.To - c.From) * TrackPath.Step / Mathf.Max(turned, 0.01f);
            return radius < 70.0f && turned > 0.95f || radius < 100.0f && turned > 1.75f ? 2 : 1;
        }

        /// <summary>True if a spot is on a road, or less than `room` metres from its edge.</summary>
        public static bool Beside(TrackPath path, Vector3 p, float room)
        {
            for (int i = 0; i < path.Count; i++)
            {
                float x = path.Points[i].X - p.X, z = path.Points[i].Z - p.Z, reach = path.HalfWidth(i) + room;
                if (!path.Gap[i] && x * x + z * z < reach * reach && Mathf.Abs(path.Points[i].Y - p.Y) < 14.0f) return true;
            }

            return false;
        }

        private const float Clear = 1.3f; // metres from the road's edge to the nearest part of a sign: past a rail and its posts

        /// <summary>
        /// `ground` gives the height to stand a post on, or nothing where none may stand. `blocked` says whether a spot is
        /// on or right beside a road, or something else stands there. The spots the signs take are added to `stands`.
        /// </summary>
        public static void Build(Node3D parent, TrackPath path, Func<Vector3, float?> ground, Func<Vector3, bool> blocked, Material painted, Material lit, List<(Vector2 at, float room)> stands = null)
        {
            SurfaceTool steel = CoastKit.Begin(), glow = CoastKit.Begin();
            foreach (TrackCorner c in path.Corners)
            {
                int hard = Severity(path, c), outside = -c.Direction;
                Color color = Colors3[hard - 1];
                float size = 0.8f + 0.3f * hard;

                // One large board before the turn, on its outside, where you look for the way on.
                // Never beside the turn before it, where it would point the wrong way.
                int at = c.From - (int)(Ahead[hard - 1] / TrackPath.Step);
                foreach (TrackCorner other in path.Corners) if (other.To <= c.From && other.To + 3 > at) at = other.To + 3;
                if (c.From - at >= 8)
                {
                    foreach (int shift in new[] { 0, -5, 5, -10, 10 }) if (c.From - at - shift >= 8 && Board(at + shift, outside, size * (hard == 3 ? 1.4f : 1.6f), hard, c.Direction, color, true)) break;
                }

                // Round the outside: an arrow every so often, closer together the harder it is.
                int every = hard == 3 ? 6 : (hard == 2 ? 8 : 12);
                if (!path.HasTube((c.From + c.To) / 2))
                {
                    for (int i = c.From + 4; i <= c.To - 4; i += every) Board(i, outside, size, hard, c.Direction, color, false);
                }

                if (hard < 3) continue;
                foreach (int metres in new[] { 100, 50 })
                {
                    int i = path.Wrap(c.From - (int)(metres / TrackPath.Step));
                    Transform3D t = path.SpawnTransform(i, 0.0f);
                    float half = path.HalfWidth(i) + 1.6f;
                    foreach (float x in new[] { -half, half }) SnowScenery.AddBox(steel, t * CoastKit.Box(new Vector3(x, 3.5f, 0.0f), new Vector3(0.6f, 11.0f, 0.6f)), Back);
                    SnowScenery.AddBox(glow, t * CoastKit.Box(new Vector3(0.0f, 8.4f, 0.0f), new Vector3(half * 2.0f, 2.2f, 0.4f)), color);
                    parent.AddChild(new Label3D { Text = $"BRAKE   {metres}", FontSize = 128, PixelSize = 0.0135f, OutlineSize = 0, Shaded = false, DoubleSided = false, Modulate = White, Transform = t * new Transform3D(Basis.Identity, new Vector3(0.0f, 8.4f, 0.25f)) });
                }
            }

            CoastKit.Show(parent, "SignPosts", steel, painted, true);
            CoastKit.Show(parent, "TurnSigns", glow, lit);

            bool Board(int i, int side, float s, int arrows, int direction, Color color, bool tall)
            {
                i = path.Wrap(i);
                // Faces the cars coming: across the road before the turn, and turned in toward them round it.
                Vector3 ahead = CoastKit.Flat(path.Tangents[i]), right = CoastKit.Flat(path.Rights[i]);
                Vector3 face = tall ? -ahead : (-ahead * 0.8f - right * side * 0.6f).Normalized(), along = Vector3.Up.Cross(face) * direction, rise = Vector3.Up * s;
                if ((along * direction).Dot(right) < 0.0f) along = -along;
                float w = (0.75f + 0.85f * arrows) * s;
                Vector3 a = along.Normalized();

                // As close to the road as it can stand with all of its width outside the edge, and further out if something is there.
                float wall = Mathf.Max(side < 0 ? path.LeftWalls[i] : path.RightWalls[i], 0.0f), half = w + 0.2f;
                Vector3 edge = CoastKit.Beside(path, i, side * path.HalfWidth(i), 0.0f), foot = edge;
                float land = 0.0f;
                bool stood = false;
                for (float more = 0.0f; more <= 8.0f && !stood; more += 1.0f)
                {
                    foot = edge + right * side * ((tall ? 2.0f * Clear : Clear) + half * Mathf.Abs(a.Dot(right)) + more);
                    float? under = ground(foot);
                    if (under == null || blocked(foot) || blocked(foot - a * half) || blocked(foot + a * half) || blocked(foot - a * half * 0.5f) || blocked(foot + a * half * 0.5f)) continue;
                    land = under.Value;
                    stood = true;
                }

                if (!stood) return false;
                stands?.Add((new Vector2(foot.X, foot.Z), half * 0.75f));
                // Its lower edge stands clear of the ground, the edge of a banked road and any rail in front of it.
                float low = Mathf.Max(edge.Y + (wall > 0.0f ? wall + 0.3f : (tall ? 1.6f : 0.5f)), land + 0.5f);
                var on = new Vector3(foot.X, low + s * 1.15f, foot.Z);
                CoastKit.Quad(glow, on - a * (w + 0.2f) - rise * 1.15f, on - a * (w + 0.2f) + rise * 1.15f, on + a * (w + 0.2f) + rise * 1.15f, on + a * (w + 0.2f) - rise * 1.15f, White);
                Vector3 step = face * 0.04f;
                CoastKit.Quad(glow, on - step - a * (w + 0.2f) - rise * 1.15f, on - step - a * (w + 0.2f) + rise * 1.15f, on - step + a * (w + 0.2f) + rise * 1.15f, on - step + a * (w + 0.2f) - rise * 1.15f, Back);
                CoastKit.Quad(glow, on + step - a * w - rise, on + step - a * w + rise, on + step + a * w + rise, on + step + a * w - rise, Back);
                for (int n = 0; n < arrows; n++)
                {
                    Vector3 tip = on + step * 2.0f + a * s * ((n - (arrows - 1) * 0.5f) * 1.6f + 0.75f);
                    foreach (float v in new[] { 1.0f, -1.0f })
                    {
                        Vector3 back = tip - a * s * 0.75f + rise * v * 0.82f, thick = a * s * -0.75f;
                        CoastKit.Quad(glow, tip, back, back + thick, tip + thick, color);
                    }
                }

                foreach (float x in new[] { -0.7f, 0.7f })
                {
                    Vector3 p = on + a * w * x - face * 0.2f;
                    ScrapScenery.Beam(steel, new Vector3(p.X, land - 1.0f, p.Z), p, 0.25f * Mathf.Max(s * 0.7f, 1.0f), Back);
                }

                return true;
            }
        }
    }
}
