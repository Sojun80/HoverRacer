using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    public static partial class SnowScenery
    {
        private const int BankSpans = 3, Substeps = 6, BankSteps = BankSpans * Substeps, Along = 3;

        private sealed class Bank
        {
            internal int Start;
            internal Vector3[,] Points;
            internal float[,] Packed;
        }

        // Keep the packed snow off the racing line, crossings and recovery ramps.
        // Each pile replaces part of the verge so that the hover rays see the same surface.
        private static Dictionary<int, Bank> PlowSnow(TrackPath main, TrackPath road, int side, Vector3[][] rows, CoastKit figures)
        {
            var banks = new Dictionary<int, Bank>();
            var rng = new RandomNumberGenerator { Seed = side < 0 ? 193u : 329u };
            int count = 0;
            for (int mid = side < 0 ? 24 : 43; mid < road.Segments - 16; mid += rng.RandiRange(22, 40))
            {
                int radius = rng.RandiRange(5, 7);
                if (!ClearForSnow(main, road, side, rows, mid, radius)) continue;

                float height = rng.RandfRange(1.45f, 1.95f);
                Bank bank = ShapeBank(rows, mid, radius, height, CoastKit.Flat(road.Tangents[mid]));
                if (NearJump(main, road, mid)) continue; // after the dice, so every other pile stays where it was
                for (int i = mid - radius; i < mid + radius; i++) banks.Add(i, bank);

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

        private static bool NearJump(TrackPath main, TrackPath road, int mid)
        {
            foreach (SnowJump jump in main.Snowfields.Jumps) if (road == main && Mathf.Abs(jump.Sample - mid) < 24) return true;
            return false;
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

        // Taper each roll down to the original verge with a level tangent at its foot.
        private static float Roll(float x, float z)
        {
            float t = Mathf.Max(0, 1 - x * x - z * z);
            return t * t;
        }

        private static Bank ShapeBank(Vector3[][] rows, int mid, int radius, float height, Vector3 forward)
        {
            int length = 2 * radius * Along;
            var bank = new Bank
            {
                Start = mid - radius,
                Points = new Vector3[length + 1, BankSteps + 1],
                Packed = new float[length + 1, BankSteps + 1]
            };

            // Offset the smaller rolls along the shoulder so the plowed edge varies from pile to pile.
            float lean = Mathf.Sin(mid * 1.31f);
            for (int k = 0; k <= length; k++)
            {
                int i = bank.Start + k / Along;
                float z = 2.0f * k / length - 1;
                Vector3 Base(int m) => rows[i][m].Lerp(rows[i + 1][m], k % Along / (float)Along);
                for (int n = 0; n <= BankSteps; n++)
                {
                    int m = n / Substeps;
                    Vector3 p = Base(m).Lerp(Base(m + 1), n % Substeps / (float)Substeps);
                    float x = 2.0f * n / BankSteps - 1;
                    float crown = Roll(x + lean * 0.22f * z * (1 - x * x), z);
                    float depth = crown * (1.30f - 0.30f * crown)
                        + 0.32f * Roll((x - 0.59f) / 0.41f, (z - lean * 0.43f) / 0.49f)
                        + 0.20f * Roll((x + 0.66f) / 0.34f, (z + lean * 0.46f) / 0.37f);
                    bank.Points[k, n] = p + (Vector3.Up * height + forward * 0.45f) * depth;
                    bank.Packed[k, n] = Mathf.SmoothStep(0, 0.35f, height * depth);
                }
            }
            return bank;
        }

        private static void AddBankStrip(SurfaceTool st, List<Vector3> faces, Bank bank, int i, SnowTerrain land)
        {
            Vector3[,] p = bank.Points;
            int start = (i - bank.Start) * Along;
            void Vertex(int k, int n)
            {
                Vector3 across = p[k, Mathf.Min(n + 1, BankSteps)] - p[k, Mathf.Max(n - 1, 0)];
                Vector3 along = p[Mathf.Min(k + 1, p.GetLength(0) - 1), n] - p[Mathf.Max(k - 1, 0), n];
                Vector3 up = across.Cross(along).Normalized();
                Vector3 point = p[k, n];
                float packed = bank.Packed[k, n];
                st.SetNormal(up.Y < 0 ? -up : up);
                st.SetColor(new Color(land.OnLake(point.X, point.Z) * (1 - packed), packed, 0));
                st.AddVertex(point);
                faces.Add(point);
            }

            // Join each end to the original three spans, keeping the shared edge
            // identical on both meshes even at the far end of the lake.
            void Join(int edge, int inside)
            {
                for (int first = 0; first < BankSteps; first += Substeps)
                {
                    int mid = first + Substeps / 2, end = first + Substeps;
                    Vertex(edge, first);
                    Vertex(edge, end);
                    Vertex(inside, mid);
                    for (int n = first; n < end; n++)
                    {
                        Vertex(edge, n < mid ? first : end);
                        Vertex(inside, n + 1);
                        Vertex(inside, n);
                    }
                }
            }

            for (int k = start; k < start + Along; k++)
            {
                if (k == 0)
                {
                    Join(k, k + 1);
                    continue;
                }
                if (k + 1 == p.GetLength(0) - 1)
                {
                    Join(k + 1, k);
                    continue;
                }
                for (int n = 0; n < BankSteps; n++)
                {
                    Vertex(k, n);
                    Vertex(k, n + 1);
                    Vertex(k + 1, n + 1);
                    Vertex(k, n);
                    Vertex(k + 1, n + 1);
                    Vertex(k + 1, n);
                }
            }
        }
    }
}
