using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Snowmen that waddle across the road at two spots on Icefall Pass: the village straight and the frozen lake. A car that
    /// hits one bursts it, loses a good part of its speed, and its driver gets snow on the screen (SnowOnScreen). A new one comes out of the
    /// snow when that one's next crossing starts. Nobody hits them in the cave, so the alternate route is the way round the lake's.
    /// The ones in knitted hats stand beside the road by the plow piles (SnowBanks) and do all the same, except walk.
    /// </summary>
    public partial class Snowmen : Obstacles
    {
        // How they walk. Change these to tune them. What a hit costs is snowman_cost and snowman_most in craft.cfg.
        private const float Pace = 3.3f;           // m/s
        private const float Wait = 1.0f;           // seconds at the roadside before turning back
        private const float Past = 6.0f;           // metres past the road's edge where they turn round
        private const float Wide = 0.95f, Tall = 3.6f; // how big they are to a car, before Size
        private const float SignBefore = 150.0f;   // metres before the spot where the warning signs stand
        private const float Rise = 1.0f;           // seconds a new one takes to come up out of the snow

        private const float Away = 12.0f;          // seconds until a new one comes up where one beside the road stood

        private const int Across = 24;             // places across the road where the ground is felt
        private static readonly Vector3 CarHalf = new Vector3(1.15f, 0.45f, 2.1f);
        private static readonly Color[] Scarves = { new Color(0.90f, 0.10f, 0.12f), new Color(0.10f, 0.40f, 0.92f), new Color(1.0f, 0.62f, 0.05f), new Color(0.10f, 0.62f, 0.32f), new Color(0.70f, 0.20f, 0.80f) };

        private sealed class One
        {
            public int Sample;
            public float Along;         // metres past that sample
            public float Side;          // half the length of its walk
            public float Late;          // seconds into its walk at the start
            public float Speed, Size, Step;
            public Vector3[] Line;      // its way over, along the ground
            public int Burst = -1;      // the crossing it was hit on

            // Only for one that stands beside the road:
            public Node3D Figure;
            public Transform3D Place;
            public double Hit = -1.0;   // when it was hit, or below zero
            public bool Settled;        // drawn as it stands, nothing to do
            public int Scarf;
        }

        private readonly TrackPath _path;
        private readonly List<One> _all = new List<One>();
        private readonly List<HoverCraft> _cars = new List<HoverCraft>();
        private readonly Dictionary<ulong, (float spent, double when)> _spent = new Dictionary<ulong, (float, double)>();
        private readonly SnowBurst[] _bursts = new SnowBurst[6];
        private MultiMesh _snow, _wool;
        private readonly int _walkers;             // the first ones of _all; the others stand beside the road
        private int _tick, _next;
        private bool _felt;

        public Snowmen() { } // for the engine

        /// <summary>`spots`: the sample they cross at, how many there are, and how many metres of road they are spread over. `beside`: where the others stand.</summary>
        public Snowmen(TrackPath path, List<Transform3D> beside, params (int Sample, int Count, float Spread)[] spots)
        {
            Name = "Snowmen";
            _path = path;
            var random = new RandomNumberGenerator { Seed = 2026 };
            foreach (var (sample, count, spread) in spots)
            {
                float side = path.HalfWidth(sample) + Past;
                for (int n = 0; n < count; n++)
                {
                    float speed = Pace * random.RandfRange(0.85f, 1.2f);
                    _all.Add(new One
                    {
                        Sample = sample, Along = ((n + 0.5f) / count - 0.5f) * spread, Side = side, Speed = speed, Size = random.RandfRange(1.30f, 1.55f), Step = random.RandfRange(8.5f, 10.5f),
                        Late = (n * 0.382f % 1.0f) * 2.0f * (side * 2.0f / speed + Wait), // spread out over the width, whatever their number
                    });
                }

                AddSigns(sample);
            }

            _walkers = _all.Count;
            foreach (One one in _all) one.Scarf = _all.IndexOf(one) % Scarves.Length;
            StandBeside(beside);
        }

        public override void _Ready()
        {
            _snow = Draw("Snow", Body(), true);
            _wool = Draw("Wool", Wool(), false);
            for (int n = 0; n < _walkers; n++) _wool.SetInstanceColor(n, Scarves[_all[n].Scarf]);
            for (int n = 0; n < _bursts.Length; n++) AddChild(_bursts[n] = new SnowBurst());
            for (int n = 0; n < _walkers; n++) Hide(n);
            base._Ready();
        }

        private MultiMesh Draw(string name, Mesh mesh, bool shadow)
        {
            var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = _walkers };
            for (int n = 0; n < _walkers; n++) multi.SetInstanceColor(n, Colors.White);
            Aabb box = new Aabb(_path.Points[_all[0].Sample], Vector3.Zero);
            for (int n = 0; n < _walkers; n++) box = box.Expand(_path.Points[_all[n].Sample]);
            AddChild(new MultiMeshInstance3D
            {
                Name = name, Multimesh = multi, MaterialOverride = CoastKit.Paint(), CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : CoastKit.Off,
                CustomAabb = box.Grow(60.0f), PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
            });
            return multi;
        }

        public override void PutBack()
        {
            base.PutBack();
            foreach (One one in _all)
            {
                one.Burst = -1;
                one.Hit = -1.0;
                one.Settled = false;
            }

            _spent.Clear();
        }

        // ---- Walking ------------------------------------------------------------

        /// <summary>Where one is at time t: how far over (-1 to 1), which way it is going, which crossing this is, and seconds into it.</summary>
        private static (float over, float way, int crossing, float since) Walk(One one, double t)
        {
            float length = one.Side * 2.0f / one.Speed + Wait;
            double total = t + one.Late;
            int crossing = (int)System.Math.Floor(total / length);
            float since = (float)(total - crossing * (double)length), way = (crossing & 1) == 0 ? 1.0f : -1.0f;
            return (way * Mathf.Min(since * one.Speed / one.Side - 1.0f, 1.0f), way, crossing, since);
        }

        /// <summary>Its foot on the ground at time t, standing up straight.</summary>
        private Transform3D Stand(One one, double t, out bool there)
        {
            if (one.Figure != null)
            {
                double gone = one.Hit < 0.0 ? Away + Rise : t - one.Hit;
                there = gone >= Away;
                return one.Place.Translated(Vector3.Down * (1.0f - Mathf.SmoothStep(0.0f, 1.0f, (float)(gone - Away) / Rise)) * Tall * one.Size);
            }

            var (over, way, crossing, since) = Walk(one, t);
            there = one.Line != null && one.Burst != crossing;
            if (!there) return Transform3D.Identity;
            float f = (over + 1.0f) * 0.5f * Across;
            int k = Mathf.Clamp((int)f, 0, Across - 1);
            Vector3 at = one.Line[k].Lerp(one.Line[k + 1], f - k), to = CoastKit.Flat(one.Line[Across] - one.Line[0]) * way;
            float up = one.Burst == crossing - 1 && one.Burst >= 0 ? Mathf.SmoothStep(0.0f, 1.0f, since / Rise) : 1.0f; // a new one
            return new Transform3D(new Basis(Vector3.Up.Cross(to), Vector3.Up, to).Scaled(Vector3.One * one.Size), at + Vector3.Down * (1.0f - up) * Tall * one.Size);
        }

        public override void _Process(double delta)
        {
            if (!On) return;
            double t = Now + Engine.GetPhysicsInterpolationFraction() / Engine.PhysicsTicksPerSecond;
            for (int n = _walkers; n < _all.Count; n++)
            {
                One one = _all[n];
                if (one.Settled) continue;
                Transform3D stand = Stand(one, t, out bool there);
                one.Figure.Visible = there;
                one.Figure.Transform = stand;
                one.Settled = one.Hit < 0.0 || t - one.Hit > Away + Rise;
            }

            for (int n = 0; n < _walkers; n++)
            {
                One one = _all[n];
                Transform3D stand = Stand(one, t, out bool there);
                if (!there) { Hide(n); continue; }
                // A waddle: it rocks from side to side, lifts a little with each step and turns its shoulders.
                float step = Mathf.Sin((float)t * one.Step + n), other = Mathf.Cos((float)t * one.Step + n);
                stand = stand * new Transform3D(new Basis(Vector3.Up, other * 0.16f) * new Basis(Vector3.Back, step * 0.17f), Vector3.Up * Mathf.Abs(step) * 0.14f);
                _snow.SetInstanceTransform(n, stand);
                _wool.SetInstanceTransform(n, stand);
            }
        }

        private void Hide(int n)
        {
            var away = new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), _path.Points[_all[n].Sample]);
            _snow.SetInstanceTransform(n, away);
            _wool.SetInstanceTransform(n, away);
        }

        /// <summary>The way over as it can be driven on: road, edge and the snow beside it.</summary>
        private void Feel(One one)
        {
            Transform3D at = _path.SpawnTransform(one.Sample + Mathf.RoundToInt(one.Along / TrackPath.Step), 0.0f);
            Vector3 right = CoastKit.Flat(at.Basis.X);
            var line = new Vector3[Across + 1];
            for (int k = 0; k <= Across; k++)
            {
                Vector3 p = at.Origin + right * (one.Side * (2.0f * k / Across - 1.0f));
                SolidRay ground = SolidRay.Cast(this, p + Vector3.Up * 6.0f, p + Vector3.Down * 12.0f, TrackBuilder.RoadLayer);
                line[k] = ground.Hit ? ground.Position : p;
            }

            one.Line = line;
        }

        // ---- Hits ---------------------------------------------------------------

        protected override void Tick(float delta)
        {
            if (++_tick < 4) return; // the ground can't be felt before this
            if (!_felt) for (int n = 0; n < _walkers; n++) Feel(_all[n]);
            _felt = true;
            if (_tick % 30 == 4)
            {
                _cars.Clear();
                foreach (Node node in GetTree().GetNodesInGroup(LooseItems.Cars)) if (node is HoverCraft car) _cars.Add(car);
            }

            double now = Now;
            foreach (One one in _all)
            {
                Transform3D stand = Stand(one, now, out bool there);
                if (!there) continue;
                foreach (HoverCraft car in _cars)
                {
                    if (!IsInstanceValid(car) || !car.IsInsideTree() || !car.Visible || car.IsSeeThrough || !Touches(stand, one.Size, car.GlobalTransform)) continue;
                    if (one.Figure == null) one.Burst = Walk(one, now).crossing;
                    one.Hit = now;
                    one.Settled = false;
                    Vector3 speed = car.LinearVelocity;
                    _bursts[_next].Go(stand, speed, Scarves[one.Scarf], one.Figure != null);
                    _next = (_next + 1) % _bursts.Length;
                    Charge(car, now);
                    Hit(car);
                    break;
                }
            }
        }

        private static bool Touches(Transform3D stand, float size, Transform3D car)
        {
            if (stand.Origin.DistanceSquaredTo(car.Origin) > 100.0f) return false;
            foreach (float up in new[] { 0.9f, 1.9f })
            {
                Vector3 local = car.Basis.Transposed() * (stand.Origin + Vector3.Up * up * size - car.Origin);
                if ((local - local.Clamp(-CarHalf, CarHalf)).LengthSquared() < Wide * Wide * size * size * (up > 1.0f ? 0.6f : 1.0f)) return true;
            }

            return false;
        }

        private void Charge(HoverCraft car, double now)
        {
            if (car.IsPuppet) return; // its own PC takes its speed
            ulong id = car.GetInstanceId();
            var (spent, when) = _spent.GetValueOrDefault(id);
            if (now - when > 1.0 || now < when) spent = 0.0f;
            float cost = Mathf.Max(0.0f, Mathf.Min(car.Tuning.SnowmanCost, car.Tuning.SnowmanMost - spent));
            _spent[id] = (spent + cost, now);
            if (cost > 0.0f) car.Shove(-car.LinearVelocity * cost);
        }

        // ---- What they look like --------------------------------------------------

        private const float SeenFrom = 400.0f; // metres at which the ones beside the road begin to be drawn

        private void StandBeside(List<Transform3D> places)
        {
            var (snow, knit) = Roadside();
            var paint = CoastKit.Paint();
            var wool = new StandardMaterial3D[Scarves.Length];
            for (int k = 0; k < wool.Length; k++)
            {
                wool[k] = CoastKit.Paint();
                wool[k].AlbedoColor *= Scarves[k];
            }

            foreach (Transform3D place in places)
            {
                var one = new One { Place = place, Size = place.Basis.Y.Length(), Figure = new Node3D { Name = "RoadsideSnowman" + (_all.Count - _walkers), Transform = place }, Scarf = _all.Count % Scarves.Length };
                foreach (var (mesh, material) in new[] { (snow, paint), (knit, wool[one.Scarf]) })
                {
                    var part = new MeshInstance3D { Mesh = mesh, MaterialOverride = material, VisibilityRangeEnd = SeenFrom, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
                    one.Figure.AddChild(part);
                    SceneryNotes.Add(part, "RoadsideSnowman", null, new[] { SceneryNotes.Number("src/track/snow/SnowBanks.cs", "PlowSnow") });
                }

                AddChild(one.Figure);
                _all.Add(one);
            }
        }

        // The ones beside the road wear knitted caps so they are easy to tell
        // apart from the top hats that cross the road.
        private static (Mesh snow, Mesh knit) Roadside()
        {
            var snow = new SmoothShape();
            var knit = new SmoothShape();
            Color white = Colors.White, coal = new Color(0.07f, 0.08f, 0.13f), twig = new Color(0.34f, 0.19f, 0.12f);
            snow.Ball(new Vector3(0, 0.66f, 0), new Vector3(2.05f, 1.86f, 2.05f), 32, 18, white);
            snow.Ball(new Vector3(0, 1.76f, 0), new Vector3(1.54f, 1.47f, 1.54f), 28, 16, white);
            snow.Ball(new Vector3(0, 2.71f, 0), Vector3.One * 1.26f, 32, 18, white);
            for (int i = -1; i <= 1; i++)
            {
                snow.Ball(new Vector3(0, 1.72f + i * 0.27f, i == 0 ? 0.77f : 0.71f), Vector3.One * 0.16f, 10, 6, coal);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 eye = new Vector3(side * 0.225f, 2.81f, 0.58f);
                snow.Ball(eye, Vector3.One * 0.175f, 14, 8, coal);
                snow.Ball(eye + new Vector3(-0.022f, 0.03f, 0.077f), Vector3.One * 0.05f, 8, 5, white);
                snow.Ball(new Vector3(side * 0.36f, 2.66f, 0.51f), new Vector3(0.18f, 0.10f, 0.07f), 12, 6, new Color(1, 0.56f, 0.50f));
                Vector3 hand = new Vector3(side * 1.41f, 2.37f + 0.15f * side, 0.1f);
                snow.Tube(new Vector3(side * 0.6f, 1.84f, 0), hand, 0.085f, 0.058f, 10, twig);
                knit.Ball(hand, new Vector3(0.34f, 0.43f, 0.32f), 14, 8, white);
                knit.Ball(hand + new Vector3(-0.15f * side, 0, 0.07f), Vector3.One * 0.18f, 10, 6, white);
            }
            for (int i = -2; i <= 2; i++)
            {
                snow.Ball(new Vector3(i * 0.105f, 2.485f + i * i * 0.019f, 0.59f - i * i * 0.004f), Vector3.One * 0.076f, 8, 5, coal);
            }
            snow.Tube(new Vector3(0, 2.68f, 0.56f), new Vector3(0, 2.71f, 1.08f), 0.124f, 0.018f, 16, new Color(1, 0.43f, 0.04f), true);

            // A rolled scarf with a curved end lying against the belly.
            knit.Ball(new Vector3(0, 2.24f, 0), new Vector3(1.46f, 0.44f, 1.46f), 28, 12, white);
            knit.Body(new[] { (1.36f, 0.095f, 0.04f, 0.58f), (1.41f, 0.16f, 0.085f, 0.61f),
                (1.76f, 0.17f, 0.09f, 0.70f), (2.07f, 0.16f, 0.09f, 0.64f), (2.28f, 0.16f, 0.08f, 0.56f) },
                14, white, new Vector3(0.36f, 0, 0));

            var tilt = new Transform3D(new Basis(Vector3.Back, -0.16f), Vector3.Up * 3.08f);
            knit.At = snow.At = tilt;
            knit.Ball(Vector3.Zero, new Vector3(1.24f, 1.21f, 1.24f), 28, 12, white, 0, 1);
            knit.Body(new[] { (-0.11f, 0.56f, 0.56f, 0f), (-0.07f, 0.65f, 0.65f, 0f),
                (0.04f, 0.66f, 0.66f, 0f), (0.12f, 0.64f, 0.64f, 0f), (0.15f, 0.59f, 0.59f, 0f) }, 32, white);
            snow.Tube(Vector3.Up * 0.014f, Vector3.Up * 0.066f, 0.665f, 0.665f, 32, white);
            snow.Ball(Vector3.Up * 0.71f, Vector3.One * 0.41f, 18, 12, white);
            return (snow.Done(), knit.Done());
        }

        /// <summary>Three balls of snow, coal, a carrot and two sticks, facing +z.</summary>
        private static Mesh Body()
        {
            var s = new Shape();
            Color coal = new Color(0.07f, 0.07f, 0.09f), wood = new Color(0.33f, 0.21f, 0.12f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Ball(new Vector3(side * 0.17f, 2.80f, 0.43f), Vector3.One * 0.14f, 6, 4, coal);
                Vector3 shoulder = new Vector3(side * 0.62f, 2.02f, 0.05f), hand = new Vector3(side * 1.36f, 2.52f, 0.22f);
                s.Bar(shoulder, hand, 0.10f, wood);
                s.Bar(hand, hand + new Vector3(side * 0.26f, 0.10f, 0.02f), 0.07f, wood);
                s.Bar(hand, hand + new Vector3(side * 0.05f, 0.28f, 0.05f), 0.07f, wood);
            }

            for (int k = 0; k < 3; k++) s.Ball(new Vector3(0, 1.62f + k * 0.26f, 0.68f - Mathf.Abs(k - 1) * 0.03f), Vector3.One * 0.14f, 6, 4, coal);
            for (int k = -2; k <= 2; k++) s.Ball(new Vector3(k * 0.085f, 2.50f + k * k * 0.018f, 0.45f), Vector3.One * 0.075f, 5, 3, coal);
            s.Tube(new Vector3(0, 2.66f, 0.42f), new Vector3(0, 2.62f, 1.02f), 0.10f, 0.015f, 7, new Color(1.0f, 0.45f, 0.06f));
            s.Tube(new Vector3(0, 3.02f, 0), new Vector3(0, 3.08f, 0), 0.62f, 0.62f, 14, coal, true);
            s.Tube(new Vector3(0, 3.06f, 0), new Vector3(0, 3.60f, 0), 0.37f, 0.41f, 12, coal, true);

            // The snow itself is smooth and round, so not from the kit.
            var round = new SphereMesh { Radius = 0.5f, Height = 1.0f, RadialSegments = 24, Rings = 12 };
            var balls = new SurfaceTool();
            balls.Begin(Mesh.PrimitiveType.Triangles);
            foreach (var (up, wide, tall) in new[] { (0.82f, 2.0f, 1.76f), (1.88f, 1.42f, 1.26f), (2.68f, 0.98f, 0.98f) })
            {
                balls.AppendFrom(round, 0, new Transform3D(Basis.FromScale(new Vector3(wide, tall, wide)), Vector3.Up * up));
            }

            return balls.Commit(s.Done());
        }

        /// <summary>The scarf and the hat's band, white so each one's own colour shows.</summary>
        private static Mesh Wool()
        {
            var s = new Shape();
            s.Tube(new Vector3(0, 2.18f, 0), new Vector3(0, 2.42f, 0), 0.60f, 0.54f, 14, Colors.White, true);
            s.Box(new Vector3(0.30f, 1.86f, 0.70f), new Vector3(0.26f, 0.78f, 0.10f), Colors.White);
            s.Box(new Vector3(0.52f, 1.96f, 0.60f), new Vector3(0.24f, 0.58f, 0.10f), Colors.White);
            s.Tube(new Vector3(0, 3.08f, 0), new Vector3(0, 3.21f, 0), 0.40f, 0.41f, 12, Colors.White);
            return s.Done();
        }

        /// <summary>A yellow warning sign with a snowman on it, on both sides of the road well before a spot.</summary>
        private void AddSigns(int sample)
        {
            int i = _path.Wrap(sample - Mathf.RoundToInt(SignBefore / TrackPath.Step));
            var s = CoastKit.Begin();
            Color yellow = new Color(1.0f, 0.80f, 0.05f), black = new Color(0.05f, 0.05f, 0.06f);
            for (int side = -1; side <= 1; side += 2)
            {
                Transform3D t = _path.SpawnTransform(i, 0.0f) * new Transform3D(Basis.Identity, new Vector3(side * (_path.HalfWidth(i) + 3.2f), 0.0f, 0.0f));
                Vector3 P(float x, float y, float z) => t * new Vector3(x, y, z);
                SnowScenery.AddBox(s, t * CoastKit.Box(new Vector3(0, 0.6f, -0.12f), new Vector3(0.22f, 5.0f, 0.22f)), new Color(0.55f, 0.58f, 0.62f));
                void Diamond(float r, float z, Color c) => CoastKit.Quad(s, P(-r, 4.2f, z), P(0, 4.2f + r, z), P(r, 4.2f, z), P(0, 4.2f - r, z), c);
                Diamond(2.05f, 0.0f, black);
                Diamond(1.85f, 0.03f, yellow);
                void Disc(float y, float r, float z, Color c)
                {
                    for (int k = 0; k < 14; k++)
                    {
                        float a = k * Mathf.Tau / 14.0f, b = (k + 1) * Mathf.Tau / 14.0f;
                        CoastKit.Triangle(s, P(0, y, z), P(Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, z), P(Mathf.Cos(b) * r, y + Mathf.Sin(b) * r, z), c, c, c);
                    }
                }

                Disc(3.55f, 0.56f, 0.06f, black);
                Disc(4.27f, 0.42f, 0.06f, black);
                Disc(4.83f, 0.30f, 0.06f, black);
                CoastKit.Quad(s, P(-0.38f, 5.02f, 0.06f), P(-0.38f, 5.10f, 0.06f), P(0.38f, 5.10f, 0.06f), P(0.38f, 5.02f, 0.06f), black);
                CoastKit.Quad(s, P(-0.22f, 5.08f, 0.06f), P(-0.22f, 5.40f, 0.06f), P(0.22f, 5.40f, 0.06f), P(0.22f, 5.08f, 0.06f), black);
            }

            CoastKit.Show(this, "SnowmanSigns", s, CoastKit.Glow());
        }
    }

    /// <summary>A snowman flying apart: a puff of loose snow, lumps, and its hat going its own way.</summary>
    public partial class SnowBurst : Node3D
    {
        private CpuParticles3D _puff, _lumps;
        private MeshInstance3D _hat;
        private Mesh _topHat, _cap;
        private StandardMaterial3D _felt, _wool;
        private Vector3 _hatSpeed, _hatSpin;
        private float _age = 99.0f;

        public override void _Ready()
        {
            var soft = new GradientTexture2D { Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1.0f, 0.5f), Gradient = new Gradient { Offsets = new[] { 0.0f, 0.45f, 1.0f }, Colors = new[] { Colors.White, new Color(1, 1, 1, 0.55f), new Color(1, 1, 1, 0) } } };
            var fade = new Gradient { Offsets = new[] { 0.0f, 0.35f, 1.0f }, Colors = new[] { new Color(0.96f, 0.98f, 1.0f, 0.85f), new Color(0.96f, 0.98f, 1.0f, 0.55f), new Color(0.96f, 0.98f, 1.0f, 0.0f) } };
            var swell = new Curve();
            swell.AddPoint(new Vector2(0.0f, 0.4f));
            swell.AddPoint(new Vector2(1.0f, 1.0f));
            _puff = Make(26, 1.1f, new QuadMesh { Size = Vector2.One * 2.6f, Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, AlbedoTexture = soft } });
            _puff.ColorRamp = fade;
            _puff.ScaleAmountCurve = swell;
            _puff.Gravity = Vector3.Down * 3.0f;
            _puff.InitialVelocityMin = 2.0f;
            _puff.InitialVelocityMax = 8.0f;
            _lumps = Make(30, 1.5f, new SphereMesh { Radius = 0.17f, Height = 0.34f, RadialSegments = 7, Rings = 4, Material = new StandardMaterial3D { AlbedoColor = new Color(0.96f, 0.98f, 1.0f) } });
            _lumps.Gravity = Vector3.Down * 16.0f;
            _lumps.InitialVelocityMin = 5.0f;
            _lumps.InitialVelocityMax = 13.0f;
            _lumps.ScaleAmountMin = 0.5f;
            _lumps.ScaleAmountMax = 1.7f;
            var s = new Shape();
            var coal = new Color(0.07f, 0.07f, 0.09f);
            s.Tube(new Vector3(0, -0.28f, 0), new Vector3(0, -0.22f, 0), 0.62f, 0.62f, 12, coal, true);
            s.Tube(new Vector3(0, -0.24f, 0), new Vector3(0, 0.30f, 0), 0.37f, 0.41f, 12, coal, true);
            _topHat = s.Done();
            _felt = CoastKit.Paint();
            _wool = CoastKit.Paint();
            var knit = new SmoothShape();
            knit.Ball(Vector3.Zero, new Vector3(1.24f, 1.21f, 1.24f), 18, 8, Colors.White, 0, 1);
            knit.Tube(new Vector3(0, -0.11f, 0), new Vector3(0, 0.15f, 0), 0.64f, 0.62f, 18, Colors.White, true);
            knit.Ball(Vector3.Up * 0.71f, Vector3.One * 0.41f, 10, 6, Colors.White);
            _cap = knit.Done();
            _hat = new MeshInstance3D { Name = "Hat", Mesh = _topHat, MaterialOverride = _felt, CastShadow = CoastKit.Off, TopLevel = true, Visible = false, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
            AddChild(_hat);
        }

        private CpuParticles3D Make(int amount, float life, Mesh mesh)
        {
            var p = new CpuParticles3D
            {
                Amount = amount, Lifetime = life, OneShot = true, Explosiveness = 1.0f, Emitting = false, LocalCoords = false, Mesh = mesh, CastShadow = CoastKit.Off,
                EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.9f, Spread = 75.0f, Direction = Vector3.Up,
            };
            AddChild(p);
            return p;
        }

        /// <param name="knitted">It wore a knitted cap in the colour of its scarf, not a top hat.</param>
        public void Go(Transform3D stand, Vector3 speed, Color scarf, bool knitted)
        {
            _wool.AlbedoColor = scarf;
            _hat.Mesh = knitted ? _cap : _topHat;
            _hat.MaterialOverride = knitted ? _wool : _felt;
            GlobalPosition = stand.Origin + Vector3.Up * 2.0f;
            ResetPhysicsInterpolation();
            // Thrown on ahead of the car, and up.
            Vector3 on = speed * 0.32f;
            foreach (CpuParticles3D p in new[] { _puff, _lumps })
            {
                p.Direction = (on + Vector3.Up * 7.0f).Normalized();
                float push = on.Length() * (p == _puff ? 0.5f : 1.0f);
                p.InitialVelocityMax = (p == _puff ? 8.0f : 13.0f) + push;
                p.InitialVelocityMin = (p == _puff ? 2.0f : 5.0f) + push * 0.3f;
                p.Restart();
                p.Emitting = true;
            }

            _hat.GlobalTransform = new Transform3D(stand.Basis, stand.Origin + stand.Basis.Y * 3.3f);
            _hatSpeed = speed * 0.45f + Vector3.Up * 11.0f;
            _hatSpin = new Vector3(5.0f, 3.0f, 7.0f);
            _hat.Visible = true;
            _age = 0.0f;
        }

        public override void _Process(double delta)
        {
            if (!_hat.Visible) return;
            float dt = (float)delta;
            _age += dt;
            _hatSpeed += Vector3.Down * 18.0f * dt;
            _hat.GlobalTransform = new Transform3D(Basis.FromEuler(_hatSpin * dt) * _hat.GlobalBasis, _hat.GlobalPosition + _hatSpeed * dt);
            if (_age > 1.8f) _hat.Visible = false;
        }
    }
}
