using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// A ramp of packed snow up the back of a wall, so a car caught outside can drive up it and jump back on the road.
    /// Seen from the road the wall is still a wall, just as high. Add them to TrackPath.WallRamps.
    /// </summary>
    public struct WallRamp
    {
        public int From, To; // samples: the whole length of the wall
        public int Side;     // -1 left, 1 right
    }

    /// <summary>Builds the ramps of a Snow track: what you see and what the car drives on.</summary>
    public static class WallRamps
    {
        public const float Room = 22.0f;           // metres from the wall kept clear of trees and rocks
        private const float Over = 0.06f;          // the crest stands this much over the wall, so nothing catches on it
        private const float Crest = 1.0f;          // level on top before it slopes away
        private const float Slope = 0.34f;         // about 19 degrees: a slow car gets up it in the snow
        private const float Sunk = 0.5f;           // the foot goes this far under the snow
        private const int Ends = 8;                // samples past each end of the wall
        private const int Across = 12, Top = 2;    // points from the wall outwards, and the one where the slope starts
        private static readonly float[] Near = { 0.0f, 0.5f, Crest, 1.8f, 3.0f }; // where the first ones are, metres
        private static readonly Color Blue = new Color(0.10f, 0.42f, 0.82f), White = new Color(0.93f, 0.95f, 1.0f);

        public static void Add(Node3D parent, TrackPath path, SnowTerrain land, Material snow, float wall)
        {
            if (path.WallRamps.Count == 0) return;
            SurfaceTool st = CoastKit.Begin(), paint = CoastKit.Begin();
            var faces = new List<Vector3>();
            foreach (WallRamp ramp in path.WallRamps)
            {
                int n = ramp.To - ramp.From + 1 + 2 * Ends;
                var rows = new Vector3[n][];
                for (int k = 0; k < n; k++) rows[k] = Row(path, land, ramp, k - Ends, wall + Over);
                for (int k = 0; k + 1 < n; k++)
                {
                    for (int m = 0; m < Across; m++)
                    {
                        SnowScenery.AddFace(faces, rows[k][m], rows[k][m + 1], rows[k + 1][m + 1], rows[k + 1][m]);
                        foreach (var (a, b) in new[] { (k, m), (k, m + 1), (k + 1, m + 1), (k, m), (k + 1, m + 1), (k + 1, m) }) Point(st, rows, a, b);
                    }

                    if (k < Ends || k + 1 >= n - Ends) continue;
                    // The snow behind the glass, as the road sees it.
                    Vector3 down = Vector3.Down * (wall - 0.9f), face = CoastKit.Flat(path.Rights[path.Wrap(ramp.From + k - Ends)]) * -ramp.Side;
                    foreach (Vector3 p in new[] { rows[k][0], rows[k + 1][0], rows[k + 1][0] + down, rows[k][0], rows[k + 1][0] + down, rows[k][0] + down })
                    {
                        st.SetNormal((face + Vector3.Up * 2.0f).Normalized()); // lit like snow, not like a cliff
                        st.SetColor(Colors.Black);
                        st.AddVertex(p);
                    }
                }

                // Arrows up the slope, and a stripe along the top: this is the way back.
                for (int k = Ends; k + 1 < n - Ends; k++)
                {
                    Strip(paint, rows[k], rows[k + 1], 0.0f, 0.06f, k / 2 % 2 == 0 ? Blue : White);
                    if ((k - Ends) % 7 == 3) for (int c = 0; c < 3; c++) Chevron(paint, rows, k, 0.20f + c * 0.15f);
                }
            }

            CoastKit.Show(parent, "WallRamp", st, snow, true);
            CoastKit.Show(parent, "WallRampArrows", paint, CoastKit.Paint());
            SnowScenery.AddBody(parent, "WallRampBody", faces, TrackBuilder.RoadLayer, TrackBuilder.TrackGroup, 0.05f);
        }

        /// <summary>
        /// Points from the top of the wall down to the snow, at one sample. Past the wall's ends the ramp runs out as a
        /// rounded heap, so you can also drive up it from there, and it leans away from the road's edge.
        /// </summary>
        private static Vector3[] Row(TrackPath path, SnowTerrain land, WallRamp ramp, int k, float tall)
        {
            int i = path.Wrap(ramp.From + k), last = ramp.To - ramp.From;
            float past = Mathf.Max(Mathf.Max(-k, k - last), 0) * TrackPath.Step;
            Vector3 top = CoastKit.Beside(path, i, ramp.Side * (path.HalfWidth(i) + 0.05f), tall), outward = CoastKit.Flat(path.Rights[i]) * ramp.Side;
            float edge = CoastKit.Beside(path, i, ramp.Side * path.HalfWidth(i), 0.0f).Y - 0.3f;
            float Ground(float d) { Vector3 q = top + outward * d; return land.Height(q.X, q.Z); }
            float reach = Mathf.Clamp(Crest + (top.Y - Ground(13.0f)) / Slope, 7.0f, Room - 4.0f);
            float slope = (top.Y - Ground(reach) + Sunk) / (reach - Crest);
            var row = new Vector3[Across + 1];
            for (int m = 0; m <= Across; m++)
            {
                float d = m < Near.Length ? Near[m] : Mathf.Lerp(Near[^1], reach, (m - Near.Length + 1) / (float)(Across - Near.Length + 1));
                float y = top.Y - slope * new Vector2(past, Mathf.Max(d - Crest, 0.0f)).Length();
                if (past > 0.0f) y = Mathf.Max(Mathf.Min(y, edge + d * 1.1f), Ground(d) - Sunk);
                row[m] = new Vector3(top.X + outward.X * d, y, top.Z + outward.Z * d);
            }

            return row;
        }

        private static void Point(SurfaceTool st, Vector3[][] rows, int k, int m)
        {
            Vector3 along = rows[Mathf.Min(k + 1, rows.Length - 1)][m] - rows[Mathf.Max(k - 1, 0)][m];
            Vector3 n = along.Cross(rows[k][Mathf.Min(m + 1, Across)] - rows[k][Mathf.Max(m - 1, 0)]).Normalized();
            st.SetNormal(n.Y < 0.0f ? -n : n);
            st.SetColor(Colors.Black);
            st.AddVertex(rows[k][m]);
        }

        /// <summary>A place on the slope: f from the crest (0) to the foot (1), just clear of the snow.</summary>
        private static Vector3 On(Vector3[] row, float f) => row[Top].Lerp(row[Across], f) + Vector3.Up * 0.07f;

        private static void Strip(SurfaceTool paint, Vector3[] a, Vector3[] b, float from, float to, Color color) => CoastKit.Quad(paint, On(a, from), On(b, from), On(b, to), On(a, to), color);

        /// <summary>A V lying on the slope with its point towards the road.</summary>
        private static void Chevron(SurfaceTool paint, Vector3[][] rows, int k, float f)
        {
            const float thick = 0.07f, back = 0.09f;
            foreach (int way in new[] { -1, 1 })
            {
                Vector3[] mid = rows[k], end = rows[k + way];
                CoastKit.Quad(paint, On(mid, f), On(end, f + back), On(end, f + back + thick), On(mid, f + thick), Blue);
            }
        }
    }
}
