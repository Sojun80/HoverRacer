using Godot;

namespace HoverRacer
{
    public static partial class SnowScenery
    {
        private const int BankSpans = 3, Substeps = 3, BankSteps = BankSpans * Substeps;

        // Keep the packed snow off the racing line, crossings and recovery ramps.
        // Each pile replaces part of the verge so that the hover rays see the same surface.
        private static Vector3[][] PlowSnow(TrackPath main, TrackPath road, int side, Vector3[][] rows, CoastKit figures)
        {
            var banks = new Vector3[rows.Length][];
            var rng = new RandomNumberGenerator { Seed = side < 0 ? 193u : 329u };
            int count = 0;
            for (int mid = side < 0 ? 24 : 43; mid < road.Segments - 16; mid += rng.RandiRange(22, 40))
            {
                int radius = rng.RandiRange(5, 7);
                if (!ClearForSnow(main, road, side, rows, mid, radius)) continue;

                float height = rng.RandfRange(1.45f, 1.95f);
                for (int i = mid - radius; i <= mid + radius; i++)
                {
                    banks[i] = BankRow(rows[i], (i - mid) / (float)radius, height, CoastKit.Flat(road.Tangents[i]));
                }

                // Set the spectators back from the crest, looking up the road.
                if (count++ % 3 != 0) continue;
                int at = mid - radius;
                Vector3 face = CoastKit.Flat(-road.Tangents[at] - road.Rights[at] * side * 0.75f);
                var basis = new Basis(Vector3.Up.Cross(face), Vector3.Up, face);
                float size = rng.RandfRange(0.85f, 1.1f);
                Snowmen.Spectator(figures, new Transform3D(basis.Scaled(Vector3.One * size), rows[at][2]), count + side);
            }
            return banks;
        }

        private static bool ClearForSnow(TrackPath main, TrackPath road, int side, Vector3[][] rows, int mid, int radius)
        {
            if (road == main && main.Snowfields.Snowmen != null)
            {
                foreach (var spot in main.Snowfields.Snowmen)
                {
                    if ((Mathf.Abs(spot.Sample - mid) - radius) * TrackPath.Step < spot.Spread * 0.5f + 4) return false;
                }
            }

            for (int i = mid - radius - 8; i <= mid + radius + 8; i++)
            {
                if (rows[i] == null || road.Gap[i] || road.HasTube(i) || Trimmed(road, i) ||
                    Wall(road, i, side) != 0 || road.BankBeside(i, side) != null || road.RampBehind(i, side)) return false;
                Vector3 span = rows[i][BankSpans] - rows[i][0];
                if (span.Length() < 7.8f || span.Length() > 9.0f || Mathf.Abs(span.Y) > 1.8f) return false;
            }
            return true;
        }

        // Subdivide just the inner eight metres. The squared falloff is flat at the
        // base in both directions, with the first and last rows on the original snow.
        private static Vector3[] BankRow(Vector3[] row, float along, float height, Vector3 forward)
        {
            var bank = new Vector3[row.Length + BankSteps - BankSpans];
            for (int n = 0; n < BankSteps; n++)
            {
                int k = n / Substeps;
                Vector3 p = row[k].Lerp(row[k + 1], n % Substeps / (float)Substeps);
                float across = 2.0f * n / BankSteps - 1.0f;
                float dome = Mathf.Max(0, 1 - across * across - along * along);
                // Sweep the crest slightly forward. This also keeps the interior triangle
                // seams from lining up with a whole cross-section of hover rays.
                bank[n] = p + (Vector3.Up * height + forward * 0.45f) * (dome * dome);
            }
            System.Array.Copy(row, BankSpans, bank, BankSteps, row.Length - BankSpans);
            return bank;
        }
    }
}
