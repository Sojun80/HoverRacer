using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace HoverRacer
{
    /// <summary>
    /// A closed track centreline, built from straights and arcs on the ground
    /// and then given height (ramps, jumps), banking and gaps by distance along
    /// the path. Change a track's shape by editing its segment list in
    /// TrackDefinitions.cs.
    /// </summary>
    public partial class TrackPath
    {
        public const float Step = 2.0f; // metres between samples

        public string Name;
        /// <summary>The C# file and method that laid it out.</summary>
        public string MadeBy = "";
        public float Width = 22.0f;
        public float WallHeight = 1.6f;
        public readonly List<Vector3> Points = new List<Vector3>();
        public readonly List<Vector3> Tangents = new List<Vector3>();
        public readonly List<Vector3> Ups = new List<Vector3>();
        public readonly List<Vector3> Rights = new List<Vector3>();
        public readonly List<bool> Gap = new List<bool>();
        public readonly List<float> WallHeights = new List<float>();
        public readonly List<float> LeftWalls = new List<float>();   // wall height on each side; 0 = open edge
        public readonly List<float> RightWalls = new List<float>();
        public readonly List<TrackCorner> Corners = new List<TrackCorner>();
        public readonly List<int> BrakeBoards = new List<int>(); // sample index of each braking corner's turn-in
        /// <summary>Night city look: neon road, energy barriers and the skyline from CityScenery.</summary>
        public bool NightCity;
        /// <summary>Sunny island look: painted kerbs, sea, beach and harbour town from CoastScenery.</summary>
        public bool Coast;
        /// <summary>Winter mountain look: ploughed road, snow you can drive on, pines and ice from SnowScenery.</summary>
        public bool Snow;
        /// <summary>Where the parts of a Snow track are, for its scenery.</summary>
        public SnowMarks Snowfields = new SnowMarks();
        /// <summary>Redwood forest look: leaf-strewn road, forest floor you can drive on and giant trees from ForestScenery.</summary>
        public bool Forest;
        /// <summary>Where the parts of a Forest track are, for its scenery.</summary>
        public ForestMarks Woods = new ForestMarks();
        /// <summary>A raised road: a car that falls off it is put back on it, wherever it lands. False lets it drive on from there.</summary>
        public bool FallPutsBack;
        /// <summary>What stands along each stretch of a Coast track.</summary>
        public readonly List<CoastPlace> Places = new List<CoastPlace>();
        /// <summary>Boulders standing in the corner cuts of a Coast track.</summary>
        public readonly List<CoastBoulder> Boulders = new List<CoastBoulder>();
        /// <summary>Height of the sea, on tracks that have one. A craft that drops into it is put back at once.</summary>
        public float WaterLevel = float.NegativeInfinity;
        public int[] Checkpoints = new int[0]; // sample indices, in order; index 0 is the start line

        /// <summary>Road width at each sample. The same all round unless the builder was given Width keyframes.</summary>
        public readonly List<float> Widths = new List<float>();
        /// <summary>Wall height that means "no edge here at all": the road runs straight into another one (a fork or a join).</summary>
        public const float Merged = -1.0f;

        /// <summary>Omit the fork dividers and outside wall connectors on open elevated streets.</summary>
        public bool OpenJunctions;
        /// <summary>No walls and no wedge where the routes meet again: the ground between them runs level with both, so a car there just drives on.</summary>
        public bool OpenMeet;

        /// <summary>True for a road with two ends (an alternate route) instead of a closed loop.</summary>
        public bool Open;
        /// <summary>The alternate route, or null. It leaves this road at BranchFrom and is back on it at BranchTo.</summary>
        public TrackPath Branch;
        public int BranchFrom, BranchTo;   // samples on this path level with the branch's two ends
        public int SplitMain, SplitBranch; // where the two roads have fully parted...
        public int MeetMain, MeetBranch;   // ...and where they touch again
        public (int Main, int Branch) OuterSplit, OuterMeet; // where the solid outer wall changes from one road to the other
        /// <summary>Left edge of the road, as metres from the centre line. Differs from half the width only where a branch is trimmed against the main road.</summary>
        public readonly List<float> LeftEdge = new List<float>();
        /// <summary>Buildings and other set pieces tied to a stretch of this road (night city only).</summary>
        public readonly List<CityFeature> Features = new List<CityFeature>();
        public readonly List<TrackApron> Aprons = new List<TrackApron>();
        /// <summary>Jumps where the road stops at a lip and carries on lower down, beyond a hole.</summary>
        public readonly List<TrackLedge> Ledges = new List<TrackLedge>();
        /// <summary>
        /// Off-road allowed: the ground beside the road is drivable (slower and looser),
        /// barriers stand only where you'd fall or hit something, and corner cuts count
        /// as long as every checkpoint is passed.
        /// </summary>
        public bool OffRoad;
        /// <summary>Set while the scenery is built: true where a car can't be left to find its own way back, like behind a fence. Null: nowhere.</summary>
        public System.Func<Vector3, bool> OutOfPlay;
        /// <summary>Set while the scenery is built: true outside the line that a car may go to, fixed on the map. Null: LapTimer.OffRoadLimit from the road.</summary>
        public System.Func<Vector3, bool> OutOfBounds;
        /// <summary>Set while the scenery is built: true down in a crevasse. A player may look around there and drive out; an AI car is put back.</summary>
        public System.Func<Vector3, bool> Crevasse;
        /// <summary>Set while the scenery is built: true where a player may wander about for as long as they like.</summary>
        public System.Func<Vector3, bool> Wander;
        // On an off-road track, the help barriers it keeps (early tracks keep both;
        // harder ones can drop them): the outside of braking corners, and the lead-in
        // to each tunnel mouth.
        public bool WallSharpTurns = true;
        /// <summary>Stretches with no wall where the ground is banked up level with the road's edge, so a car that ran wide can steer back on.</summary>
        public readonly List<SideBank> SideBanks = new List<SideBank>();
        /// <summary>Ramps up the back of a wall, so a car caught outside can jump back on.</summary>
        public readonly List<WallRamp> WallRamps = new List<WallRamp>();
        public bool RampBehind(int i, int side) => WallRamps.Exists(r => r.Side == side && i >= r.From && i <= r.To);
        /// <summary>Checkpoints that have to be passed close to the road: in the middle of a bend, to stop a cut right across it.</summary>
        public readonly List<int> TightGates = new List<int>();
        /// <summary>Arrows on the road before the fork, and a tall solid divider in it (ForkSigns.cs).</summary>
        public bool ForkSigns;

        /// <summary>Which way the road bends at a sample: 1 right, -1 left.</summary>
        public int BendAt(int i) => Tangents[Wrap(i - 4)].Cross(Tangents[Wrap(i + 4)]).Y < 0.0f ? 1 : -1;

        /// <summary>The bank beside this sample, or null.</summary>
        public SideBank? BankBeside(int i, int side)
        {
            foreach (SideBank b in SideBanks) if (b.Side == side && i >= b.From && i <= b.To) return b;
            return null;
        }
        public bool WallTunnelEntries = true;
        /// <summary>Puddles and drifted sand lying on the road.</summary>
        public readonly List<RoadPatch> Patches = new List<RoadPatch>();
        public readonly List<float> Banks = new List<float>(); // radians

        public int Count => Points.Count;
        /// <summary>How many pieces of road there are between samples.</summary>
        public int Segments => Open ? Points.Count - 1 : Points.Count;
        public float HalfWidth(int i) { return Widths[Wrap(i)] * 0.5f; }
        public float Length => Points.Count * Step;

        public Vector3 Point(int i) { return Points[Wrap(i)]; }
        public int Wrap(int i)
        {
            int n = Points.Count;
            return Open ? Mathf.Clamp(i, 0, n - 1) : ((i % n) + n) % n;
        }

        /// <summary>Which sample of this road is level with sample k of the alternate route, for lap progress.</summary>
        public int BranchToMain(int k)
        {
            return Wrap(BranchFrom + Mathf.RoundToInt((float)k / (Branch.Count - 1) * (BranchTo - BranchFrom)));
        }

        /// <summary>The sample of the alternate route that is level with sample i of this road.</summary>
        public int MainToBranch(int i)
        {
            return Mathf.Clamp(Mathf.RoundToInt((float)(i - BranchFrom) / (BranchTo - BranchFrom) * (Branch.Count - 1)), 0, Branch.Count - 1);
        }

        public bool HasBranchAt(int i) { return Branch != null && i > BranchFrom && i < BranchTo; }

        /// <summary>Raises the whole track, the alternate route included.</summary>
        public void Lift(float metres)
        {
            for (int i = 0; i < Count; i++)
            {
                Points[i] += Vector3.Up * metres;
            }

            WaterLevel += metres;
            LiftYards(metres);

            Branch?.Lift(metres);
        }

        /// <summary>Works out the direction, up and right vectors from the points and banking.</summary>
        public void UpdateFrames()
        {
            Tangents.Clear();
            Ups.Clear();
            Rights.Clear();
            for (int j = 0; j < Count; j++)
            {
                int ahead = j + 1, behind = j - 1;
                foreach (TrackLedge ledge in Ledges)
                {
                    // The road's direction never looks across the drop: the lip points where the
                    // climb points, and the landing where the landing points.
                    if (j >= ledge.Lip && j < ledge.Land) (ahead, behind) = (ledge.Lip, ledge.Lip - 1);
                    if (j == ledge.Land) behind = j;
                }

                Vector3 t = (Point(ahead) - Point(behind)).Normalized();
                Vector3 up = (Vector3.Up - t * t.Dot(Vector3.Up)).Normalized();
                up = up.Rotated(t, -Banks[j]).Normalized();
                Tangents.Add(t);
                Ups.Add(up);
                Rights.Add(t.Cross(up).Normalized());
            }
        }

        /// <summary>
        /// Joins an alternate route to this road. Near both ends the branch must
        /// overlap this road on its right-hand side; it is laid flush with this
        /// road there, trimmed so the two surfaces meet edge to edge, and the
        /// walls between them are left out until the roads have parted.
        /// </summary>
        public void AttachBranch(TrackPath branch)
        {
            Branch = branch;
            branch.WaterLevel = WaterLevel;
            BranchFrom = Nearest(branch.Points[0]);
            BranchTo = Nearest(branch.Points[branch.Count - 1]);

            // This road's right edge as seen from each branch sample.
            var edge = new float[branch.Count];
            var at = new int[branch.Count];
            branch.UpdateFrames();
            for (int k = 0; k < branch.Count; k++)
            {
                edge[k] = RightEdgeFrom(branch.Points[k], branch.Rights[k], out at[k]);
            }

            SplitBranch = 0;
            while (SplitBranch < branch.Count / 2 && edge[SplitBranch] > -branch.HalfWidth(SplitBranch)) SplitBranch++;
            MeetBranch = branch.Count - 1;
            while (MeetBranch > branch.Count / 2 && edge[MeetBranch] > -branch.HalfWidth(MeetBranch)) MeetBranch--;
            SplitMain = at[SplitBranch - 1] + 1;
            MeetMain = at[MeetBranch + 1] - 1;

            // Flush with this road until the split, then ease to the branch's own height.
            const int ease = 24;
            for (int k = 0; k < branch.Count; k++)
            {
                float own = k <= branch.Count / 2 ? (k - SplitBranch - 2) / (float)ease : (MeetBranch - 2 - k) / (float)ease;
                own = Mathf.Clamp(own, 0.0f, 1.0f);
                if (own >= 1.0f)
                {
                    continue;
                }

                Vector3 p = branch.Points[k];
                float flush = HeightAt(p);
                own = own * own * (3.0f - 2.0f * own);
                branch.Points[k] = new Vector3(p.X, Mathf.Lerp(flush, p.Y, own), p.Z);
            }

            branch.UpdateFrames();
            for (int k = 0; k < branch.Count; k++)
            {
                if (k < SplitBranch || k > MeetBranch)
                {
                    branch.LeftWalls[k] = Merged;
                    branch.LeftEdge[k] = Mathf.Clamp(-edge[k], -branch.HalfWidth(k), branch.HalfWidth(k));
                }
            }

            // On the outside, this road's right wall hands over to the branch's where
            // the branch pokes out past it, and takes over again at the far end. The
            // drawn walls overlap by a few metres; the solid ones are joined end to
            // end (see TrackBuilder), because a bare wall end catches a sliding craft.
            const float clear = 0.12f;
            int first = 0, last = branch.Count - 1;
            while (edge[first] > branch.HalfWidth(first) - clear) first++;
            while (edge[last] > branch.HalfWidth(last) - clear) last--;
            int behind = last;
            while (behind < branch.Count - 1 && edge[behind] < branch.HalfWidth(behind) + clear) behind++;
            OuterSplit = (at[first] - 1, first + 1);
            OuterMeet = (at[behind], last);
            for (int k = 0; k < first; k++) branch.RightWalls[k] = Merged;
            for (int k = behind + 3; k < branch.Count; k++) branch.RightWalls[k] = Merged;
            for (int i = at[first] + 2; i < SplitMain; i++) RightWalls[Wrap(i)] = Merged;
            for (int i = MeetMain + 1; i < at[behind]; i++) RightWalls[Wrap(i)] = Merged;
        }

        /// <summary>
        /// The point between the two routes where they part (or meet again): a
        /// tip 5 m out on the shared road, and where each route's wall begins.
        /// The walls that close it form a wedge, so a craft that hits it is
        /// turned down one side instead of stopping dead.
        /// </summary>
        public (Vector3 tip, Vector3 main, Vector3 branch, Vector3 up, float height) Nose(bool split)
        {
            int m = split ? SplitMain : MeetMain, k = split ? SplitBranch : MeetBranch;
            Vector3 a = Points[m] + Rights[m] * HalfWidth(m), b = Branch.Points[k] - Branch.Rights[k] * Branch.HalfWidth(k);
            Vector3 tip = (a + b) * 0.5f + Tangents[m] * (split ? -5.0f : 5.0f);
            tip.Y = HeightAt(tip); // on the road, even where it is still banked
            return (tip, a, b, Ups[m], Mathf.Min(RightWalls[m], Branch.LeftWalls[k]));
        }

        /// <summary>Height of this road's surface, carried on sideways as far as needed, under or over p.</summary>
        private float HeightAt(Vector3 p)
        {
            int m = Nearest(p);
            return Points[m].Y - ((p.X - Points[m].X) * Ups[m].X + (p.Z - Points[m].Z) * Ups[m].Z) / Ups[m].Y;
        }

        private int Nearest(Vector3 p)
        {
            int best = 0;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                float d = new Vector2(Points[i].X - p.X, Points[i].Z - p.Z).LengthSquared();
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }

            return best;
        }

        /// <summary>Distance along `right` from p to this road's right edge, or a big negative number if that line misses it.</summary>
        private float RightEdgeFrom(Vector3 p, Vector3 right, out int index)
        {
            var o = new Vector2(p.X, p.Z);
            var dir = new Vector2(right.X, right.Z).Normalized();
            float best = -1000.0f;
            index = -1;
            for (int i = BranchFrom - 10; i <= BranchTo + 10; i++)
            {
                Vector3 a3 = Point(i) + Rights[Wrap(i)] * HalfWidth(i), b3 = Point(i + 1) + Rights[Wrap(i + 1)] * HalfWidth(i + 1);
                Vector2 a = new Vector2(a3.X, a3.Z) - o, e = new Vector2(b3.X, b3.Z) - o - a;
                float cross = dir.X * e.Y - dir.Y * e.X;
                if (Mathf.Abs(cross) < 1e-6f)
                {
                    continue;
                }

                float along = (a.X * e.Y - a.Y * e.X) / cross;
                float f = (a.X * dir.Y - a.Y * dir.X) / cross;
                if (f >= 0.0f && f <= 1.0f && Mathf.Abs(along) < 40.0f && Mathf.Abs(along) < Mathf.Abs(best))
                {
                    best = along;
                    index = i;
                }
            }

            return best;
        }

        /// <summary>Transform for placing a craft on the road at sample i, facing along the track.</summary>
        public Transform3D SpawnTransform(int i, float height = 1.6f)
        {
            i = Wrap(i);
            Vector3 up = Ups[i];
            Vector3 forward = Tangents[i];
            Basis basis = new Basis(Rights[i], up, -forward).Orthonormalized();
            return new Transform3D(basis, Points[i] + up * height);
        }
    }

    /// <summary>A signposted corner, by sample index. Direction is +1 for a right turn, -1 for left.</summary>
    public struct TrackCorner
    {
        public bool Arrows; // boards with >> standing back from the outside, for a bend with no wall to hang them on
        public int From;
        public int To;
        public int Direction;
        public bool Braking;
    }

    /// <summary>What a stretch of road does to the city round it.</summary>
    public enum CityFeatureKind
    {
        Passage, // the road runs through the inside of a building
        Canyon,  // buildings stand close on both sides
        Rooftop, // the road is laid across the roofs of the buildings under it
        Tower,   // the road winds round a tall round tower
        FoodCourt, // a hairpin with a terrace of food stalls inside it and restaurants round it
    }

    /// <summary>A set piece on samples From to To of a path. Setback is metres from the road edge to the building.</summary>
    public class CityFeature
    {
        public CityFeatureKind Kind;
        public string Name = "";
        public int From, To;
        public float Setback = 3.0f;
        public float Ceiling = 12.0f;      // passages: metres from road to ceiling
        public float Above = 60.0f;        // building height above the road
        public float Side = 24.0f;         // passages: building either side of the hall
        public bool Shops;                 // lit shop fronts at road level
        public int Style;                  // passages: 0 = shopping arcade, 1 = parking garage
    }

    /// <summary>A patch of water (slippery) or sand (drag) lying on part of the road.</summary>
    public struct RoadPatch
    {
        public int From, To;      // samples
        public float Centre;      // metres right of the centre line
        public float Width;       // metres across
        public bool Water;        // water if true, sand if false
        public bool Ice;          // slick ice instead; a Width of 0 covers the whole road
    }

    /// <summary>A strip of flat roof beside an open edge that you can slide onto and drive back from.</summary>
    public struct TrackApron
    {
        public int From, To, Side; // Side: -1 = left, +1 = right
        public float Width, Drop;  // metres wide, and how far it sits below the road
    }

    /// <summary>
    /// A jump: the road ends at sample Lip and starts again, lower, at sample Land,
    /// with nothing in between (Gap is true there: a planned hole). Come up short
    /// and you fall, and are put back at RunUp, far enough back to make it from a
    /// standing start.
    /// </summary>
    public struct TrackLedge
    {
        public int Lip, Land;
        public int FlightEnd; // the last sample a flying craft could still be over
        public int RunUp;
        public int ClearSpeed; // km/h at the lip that makes it across
    }

    /// <summary>Builds a TrackPath. Heading 0 points along -Z (straight ahead of the camera).</summary>
    public partial class TrackPathBuilder
    {
        private readonly List<Vector2> _flat = new List<Vector2>(); // (x, z)
        private Vector2 _pos;
        private float _heading; // radians; positive = turned right
        private readonly List<(float s, float h)> _heights = new List<(float, float)>();
        private readonly List<(float s, float deg)> _banks = new List<(float, float)>();
        private readonly List<(float s0, float s1)> _gaps = new List<(float, float)>();
        private readonly List<(float s0, float s1, float h)> _fences = new List<(float, float, float)>();
        private readonly List<(float s0, float s1, int side, float h)> _sideWalls = new List<(float, float, int, float)>();

        /// <summary>
        /// Eases height and banking in and out between keyframes instead of
        /// joining them with straight lines. A height change of dh over L metres
        /// then has a crest radius of L * L / (6 * dh); keep that above about
        /// 500 m and the craft stays on the road at any speed it can reach.
        /// </summary>
        public bool SmoothKeys;

        /// <summary>Banking tilts the road about its centre line instead of lifting the outside edge.</summary>
        public bool BankAboutCentre;

        /// <summary>The path has two ends (an alternate route) instead of closing into a loop.</summary>
        public bool Open;

        private readonly List<(float s, float h, float curve)> _grades = new List<(float, float, float)>();
        private readonly List<(float s, float w)> _widths = new List<(float, float)>();

        private readonly List<(float s0, float s1, float flight, float runUp, int speed)> _ledges = new List<(float, float, float, float, int)>();

        private float _carry; // distance carried over between segments so samples stay evenly spaced

        public TrackPathBuilder(Vector2 start, float headingDeg)
        {
            _pos = start;
            _heading = Mathf.DegToRad(headingDeg);
            _flat.Add(_pos);
        }

        public float Distance => (_flat.Count - 1) * TrackPath.Step + _carry;

        public Vector2 Position => _pos;

        /// <summary>Where the path is at distance s, `offset` metres to the right of its centre line, and which way it points there.</summary>
        public (Vector2 position, float headingDeg) Pose(float s, float offset)
        {
            int i = Mathf.Clamp(Mathf.RoundToInt(s / TrackPath.Step), 1, _flat.Count - 2);
            Vector2 along = (_flat[i + 1] - _flat[i - 1]).Normalized();
            return (_flat[i] + new Vector2(-along.Y, along.X) * offset, Mathf.RadToDeg(Mathf.Atan2(along.X, -along.Y)));
        }

        /// <summary>
        /// Finds the two straight lengths that bring a path to `target`, given a
        /// function that builds it and returns where it ends. The two straights
        /// must point in different directions.
        /// </summary>
        public static Vector2 SolveLengths(System.Func<float, float, Vector2> end, Vector2 target)
        {
            Vector2 e = end(100.0f, 100.0f);
            Vector2 da = (end(200.0f, 100.0f) - e) / 100.0f, db = (end(100.0f, 200.0f) - e) / 100.0f;
            Vector2 d = target - e;
            float det = da.X * db.Y - da.Y * db.X;
            return new Vector2(100.0f + (d.X * db.Y - d.Y * db.X) / det, 100.0f + (da.X * d.Y - da.Y * d.X) / det);
        }

        public TrackPathBuilder Straight(float length)
        {
            return Advance(length, 0.0f);
        }

        /// <summary>Arc; degrees positive = right turn, negative = left turn.</summary>
        public TrackPathBuilder Arc(float radius, float degrees)
        {
            float length = radius * Mathf.DegToRad(Mathf.Abs(degrees));
            float curvature = Mathf.Sign(degrees) / radius;
            return Advance(length, curvature);
        }

        private TrackPathBuilder Advance(float length, float curvature)
        {
            // Integrate in small steps and drop a sample every Step metres.
            const float ds = 0.25f;
            float travelled = 0.0f;
            while (travelled < length - 1e-4f)
            {
                float d = Mathf.Min(ds, length - travelled);
                _heading += curvature * d * 0.5f;
                _pos += new Vector2(Mathf.Sin(_heading), -Mathf.Cos(_heading)) * d;
                _heading += curvature * d * 0.5f;
                travelled += d;
                _carry += d;
                if (_carry >= TrackPath.Step - 1e-4f)
                {
                    _carry -= TrackPath.Step;
                    _flat.Add(_pos);
                }
            }

            return this;
        }

        /// <summary>Height keyframe at distance s (linear between keyframes, 0 outside them).</summary>
        public TrackPathBuilder Height(float s, float h) { _heights.Add((s, h)); return this; }

        /// <summary>
        /// Road-engineer style height point: straight slopes run between these
        /// points, and `curve` metres of road centred on each one bend from one
        /// slope to the next. The bend's radius is curve / (change of slope); a
        /// craft at v m/s leaves the road on a crest tighter than v * v / gravity
        /// (about 315 m at 320 km/h). Use these or Height, not both.
        /// </summary>
        public TrackPathBuilder Grade(float s, float h, float curve) { _grades.Add((s, h, curve)); return this; }

        /// <summary>Road width keyframe, eased between keyframes. Without any, the road keeps the width given to Build.</summary>
        public TrackPathBuilder RoadWidth(float s, float w) { _widths.Add((s, w)); return this; }

        /// <summary>Banking keyframe in degrees: positive lowers the left edge (for left turns).</summary>
        public TrackPathBuilder Bank(float s, float deg) { _banks.Add((s, deg)); return this; }

        /// <summary>No road between s0 and s1 (a jump gap).</summary>
        public TrackPathBuilder GapBetween(float s0, float s1) { _gaps.Add((s0, s1)); return this; }

        /// <summary>
        /// A jump off a lip at s0 onto lower road that starts at s1. Give each of the two a
        /// Grade point with no curve; heights are not smoothed across the drop. Keep both
        /// on whole samples. `flight` is how far past the lip a fast craft can still be in the air,
        /// `runUp` where a craft that fell in is put back, and `clearSpeed` the km/h needed at the lip.
        /// </summary>
        public TrackPathBuilder Ledge(float s0, float s1, float flight, float runUp, int clearSpeed)
        {
            _ledges.Add((s0, s1, flight, runUp, clearSpeed));
            return GapBetween(s0 + 0.5f, s1 - 0.5f);
        }

        /// <summary>Taller walls (catch fences) between s0 and s1, e.g. where a jump can land you.</summary>
        public TrackPathBuilder Fence(float s0, float s1, float height) { _fences.Add((s0, s1, height)); return this; }

        /// <summary>Wall height on one side only (-1 = left, +1 = right) between s0 and s1. 0 leaves the edge open.</summary>
        public TrackPathBuilder SideWall(float s0, float s1, int side, float height) { _sideWalls.Add((s0, s1, side, height)); return this; }

        public TrackPath Build(string name, float width, float startDistance, int checkpointCount, [CallerMemberName] string by = "", [CallerFilePath] string file = "")
        {
            var path = new TrackPath { Name = name, Width = width, MadeBy = SceneryNotes.Words(file, by) };
            // The last sample lands on (or next to) the first one for a closed loop.
            int n = _flat.Count;
            path.Open = Open;
            if (!Open && n > 1 && _flat[n - 1].DistanceTo(_flat[0]) < TrackPath.Step * 0.75f)
            {
                n--;
            }

            float total = n * TrackPath.Step;
            var heights = new float[n];
            for (int i = 0; i < n; i++)
            {
                heights[i] = _grades.Count > 0
                    ? SampleGrades(i * TrackPath.Step, total)
                    : Sample(_heights, SmoothKeys, i * TrackPath.Step, total, 0.0f);
            }

            // Smooth the slopes over about 16 m so ramp bottoms and crests aren't
            // sharp creases the hover has to absorb at speed.
            var smooth = new float[n];
            for (int i = 0; i < n; i++)
            {
                int reach = 4;
                foreach (var l in _ledges)
                {
                    // Not across a jump's drop, and evenly either side so the lip keeps its slope.
                    int lip = Mathf.RoundToInt(l.s0 / TrackPath.Step), land = Mathf.RoundToInt(l.s1 / TrackPath.Step);
                    reach = Mathf.Min(reach, i <= lip ? lip - i : Mathf.Max(i - land, 0));
                }

                float sum = 0.0f;
                for (int k = -reach; k <= reach; k++)
                {
                    sum += heights[Open ? Mathf.Clamp(i + k, 0, n - 1) : ((i + k) % n + n) % n];
                }

                smooth[i] = sum / (2 * reach + 1);
            }

            int startIndex = Mathf.RoundToInt(startDistance / TrackPath.Step) % n;
            for (int j = 0; j < n; j++)
            {
                int i = (j + startIndex) % n;
                float s = i * TrackPath.Step;
                path.Points.Add(new Vector3(_flat[i].X, smooth[i], _flat[i].Y));
                bool gap = false;
                foreach (var g in _gaps)
                {
                    if (InRange(s, g.s0, g.s1, total))
                    {
                        gap = true;
                    }
                }

                path.Gap.Add(gap);
                float wall = path.WallHeight;
                foreach (var f in _fences)
                {
                    if (InRange(s, f.s0, f.s1, total))
                    {
                        wall = Mathf.Max(wall, f.h);
                    }
                }

                path.WallHeights.Add(wall);
                float left = wall, right = wall;
                foreach (var w in _sideWalls)
                {
                    if (InRange(s, w.s0, w.s1, total))
                    {
                        if (w.side < 0) left = w.h; else right = w.h;
                    }
                }

                path.LeftWalls.Add(left);
                path.RightWalls.Add(right);
                float w0 = _widths.Count > 0 ? Sample(_widths, true, s, total, width) : width;
                path.Widths.Add(w0);
                path.LeftEdge.Add(w0 * 0.5f);
            }

            AddTubes(path, startIndex, n);

            // Banking: raise the outside edge so the inside edge never dips below the base height.
            var banks = new float[n];
            for (int j = 0; j < n; j++)
            {
                int i = (j + startIndex) % n;
                banks[j] = Mathf.DegToRad(Sample(_banks, SmoothKeys, i * TrackPath.Step, total, 0.0f));
                if (BankAboutCentre)
                {
                    continue;
                }

                path.Points[j] += Vector3.Up * (width * 0.5f * Mathf.Abs(Mathf.Sin(banks[j])));
            }

            path.Banks.AddRange(banks);
            foreach (var l in _ledges)
            {
                int From(float s) => ((Mathf.RoundToInt(s / TrackPath.Step) - startIndex) % n + n) % n;
                path.Ledges.Add(new TrackLedge { Lip = From(l.s0), Land = From(l.s1), FlightEnd = From(l.s0 + l.flight), RunUp = From(l.runUp), ClearSpeed = l.speed });
            }

            path.UpdateFrames();

            var cps = new List<int>();
            for (int c = 0; c < checkpointCount; c++)
            {
                cps.Add(c * n / checkpointCount);
            }

            path.Checkpoints = cps.ToArray();
            return path;
        }

        private static bool InRange(float s, float s0, float s1, float total)
        {
            if (s0 >= 0.0f && s1 >= total && s1 < total + 20.0f)
            {
                return s >= s0; // runs to the very end; a few metres over must not wrap to the start
            }

            s0 = ((s0 % total) + total) % total;
            s1 = ((s1 % total) + total) % total;
            return s0 <= s1 ? (s >= s0 && s <= s1) : (s >= s0 || s <= s1);
        }

        private float SampleGrades(float s, float total)
        {
            int n = _grades.Count;
            float height = 0.0f;
            bool found = false;
            for (int k = 0; k < (Open ? n - 1 : n); k++)
            {
                var a = _grades[k];
                var b = _grades[(k + 1) % n];
                float end = k + 1 < n ? b.s : b.s + total;
                float at = s < a.s && k + 1 == n ? s + total : s;
                if (!found && at >= a.s && at <= end)
                {
                    height = Mathf.Lerp(a.h, b.h, (at - a.s) / Mathf.Max(end - a.s, 0.01f));
                    found = true;
                }
            }

            if (!found)
            {
                return s < _grades[0].s ? _grades[0].h : _grades[n - 1].h; // past the ends of an open path
            }

            // Round off each corner between two slopes with a parabola.
            for (int k = 0; k < n; k++)
            {
                if (Open && (k == 0 || k == n - 1))
                {
                    continue;
                }

                var before = _grades[(k - 1 + n) % n];
                var here = _grades[k];
                var after = _grades[(k + 1) % n];
                float back = here.s - before.s + (k == 0 ? total : 0.0f), ahead = after.s - here.s + (k == n - 1 ? total : 0.0f);
                float change = (after.h - here.h) / ahead - (here.h - before.h) / back;
                float d = Mathf.Abs(s - here.s);
                if (!Open)
                {
                    d = Mathf.Min(d, total - d);
                }

                float reach = here.curve * 0.5f - d;
                if (reach > 0.0f)
                {
                    height += change / (2.0f * here.curve) * reach * reach;
                }
            }

            return height;
        }

        private static float Sample(List<(float s, float v)> keys, bool smooth, float s, float total, float fallback)
        {
            if (keys.Count == 0)
            {
                return fallback;
            }

            // Keys may use negative distances (before the path's origin); compare on the loop.
            for (int k = 0; k < keys.Count - 1; k++)
            {
                float a = keys[k].s, b = keys[k + 1].s;
                float sa = s;
                if (a < 0.0f && s > total + a)
                {
                    sa = s - total;
                }

                if (sa >= a && sa <= b)
                {
                    float f = (b - a) > 1e-4f ? (sa - a) / (b - a) : 0.0f;
                    if (smooth)
                    {
                        f = f * f * (3.0f - 2.0f * f);
                    }

                    return Mathf.Lerp(keys[k].v, keys[k + 1].v, f);
                }
            }

            return fallback;
        }
    }
}
