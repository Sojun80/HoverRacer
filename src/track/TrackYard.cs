using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>What the ground does beside a stretch of road: a flat yard to drive on, or a cliff right at the edge.</summary>
    public struct GroundShape
    {
        public int From, To, Side;  // samples; Side: -1 = left, +1 = right, 0 = both
        public bool Cliff;
        public float Wide;          // a yard: metres of flat ground. A cliff: metres from the road's edge to the drop
        public float Floor;         // a cliff: how high the ground below it lies
    }

    /// <summary>
    /// A paved short cut from one place on the road to another further on, over the ground on one side.
    /// It is as quick to drive as the road. Where it runs follows from the road, so it moves along with it.
    /// </summary>
    public class TrackCut
    {
        public int From, To, Side;
        public float Width, Hump;   // Hump: metres the middle is raised, as a ramp to fly off
        public Vector3[] Points, Rights;

        /// <summary>Leaves the edge of the road along it, and comes back the same way, in one smooth curve.</summary>
        public void Lay(TrackPath road)
        {
            float inset = Width * 0.5f - 2.0f; // starts on the road, so there is no gap to it
            Vector3 Edge(int i) => road.Point(i) + road.Rights[road.Wrap(i)] * Side * ((road.HasTube(i) ? road.Tubes[road.Wrap(i)].HalfWidth(Side) : road.HalfWidth(i)) - inset);
            Vector3 a = Edge(From), b = Edge(To);
            float far = new Vector2(b.X - a.X, b.Z - a.Z).Length();
            // How long the curve holds its first direction: as in one even arc through the angle the two ends differ by.
            float turn = Mathf.Clamp(CoastKit.Flat(road.Tangents[road.Wrap(From)]).AngleTo(CoastKit.Flat(road.Tangents[road.Wrap(To)])), 0.2f, 2.9f);
            float handle = far * 0.667f * Mathf.Tan(turn * 0.25f) / Mathf.Sin(turn * 0.5f);
            Vector3 c = a + road.Tangents[road.Wrap(From)] * handle, d = b - road.Tangents[road.Wrap(To)] * handle;
            int n = Mathf.Max(Mathf.RoundToInt(far / TrackPath.Step), 8);
            Points = new Vector3[n + 1];
            Rights = new Vector3[n + 1];
            for (int k = 0; k <= n; k++)
            {
                float t = k / (float)n, u = 1.0f - t, lift = Mathf.Sin(Mathf.Pi * t);
                Points[k] = a * u * u * u + c * 3.0f * u * u * t + d * 3.0f * u * t * t + b * t * t * t;
                Points[k].Y += Hump * lift * lift - 0.04f;
            }

            for (int k = 0; k <= n; k++) Rights[k] = CoastKit.Flat(Points[Mathf.Min(k + 1, n)] - Points[Mathf.Max(k - 1, 0)]).Cross(Vector3.Up);
        }
    }

    /// <summary>A large machine beside, over or round the road, by name. See ScrapMachines.</summary>
    public struct TrackMachine
    {
        public string Name;
        public int From, To, Side;
        public float Out;           // metres from the road's edge
    }

    public partial class TrackPath
    {
        /// <summary>The scrap city look of Rustfall: ground of slag and rust, steel bowls and heavy machines, from ScrapScenery.</summary>
        public bool Scrap;
        /// <summary>Signs before each turn that say how hard it is: see TurnSigns.</summary>
        public bool Signs;
        public readonly List<GroundShape> Grounds = new List<GroundShape>();
        public readonly List<TrackCut> Cuts = new List<TrackCut>();
        public readonly List<TrackMachine> Machines = new List<TrackMachine>();
        /// <summary>Stretches that stand clear of the ground, which takes no notice of them.</summary>
        public readonly List<(int From, int To)> Bridges = new List<(int, int)>();

        public bool OnBridge(int i)
        {
            i = Wrap(i);
            foreach ((int from, int to) in Bridges) if (i >= from && i <= to) return true;
            return false;
        }

        private void LiftYards(float metres)
        {
            for (int k = 0; k < Grounds.Count; k++)
            {
                GroundShape g = Grounds[k];
                g.Floor += metres;
                Grounds[k] = g;
            }
        }
    }
}
