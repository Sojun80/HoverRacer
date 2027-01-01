using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// One place where skiers or snowmobiles jump over the road, over and over: a run-in, a snow ramp on one side and a
    /// landing on the other. Only for show, in every mode: nothing touches a car, and they pass far higher than one gets
    /// here. The ramps themselves are snow like any other, well off the road. Where they are: SnowMarks.Jumps.
    /// </summary>
    public partial class FlyOver : Node3D
    {
        public const float OffRoad = 10.5f;    // metres from the road's edge to the lip
        private const float Fall = 9.8f, Step = 0.1f; // m/s2, and metres of way to one entry of the tables

        private sealed class One { public float Late, Aside; public Color Coat; public GpuParticles3D Spray; public bool Flew; }

        private readonly List<One> _people = new List<One>();
        private CraftedMovers _drawn;
        private SnowTerrain _land;
        private Vector3 _middle, _way, _aside;
        private float _lip, _down, _lipHeight, _rise, _speed, _from, _to, _half, _time;
        private bool _sleds;
        private float[] _ground, _clock; // along the way from _from: how high the snow lies, and when a rider gets there

        /// <summary>The lip's line across, for its marks.</summary>
        private Vector3 At(float s, float v, float y) => new Vector3(_middle.X, 0.0f, _middle.Z) + _way * s + _aside * v + Vector3.Up * y;

        private float Land(float s, float v) { Vector3 p = At(s, v, 0.0f); return _land.Height(p.X, p.Z); }

        private float Flight(float s) { float d = s + _lip; return _lipHeight + _rise * d - Fall * d * d / (2.0f * _speed * _speed); }

        public static FlyOver Build(Node3D parent, TrackPath path, SnowTerrain land, SnowJump jump)
        {
            int i = path.Wrap(jump.Sample);
            var all = new FlyOver { Name = jump.Sleds ? "Snowmobiles" : "JumpingSkiers", _land = land, _sleds = jump.Sleds, _middle = path.Points[i] };
            all._way = CoastKit.Flat(path.Rights[i]) * -jump.Side;
            all._aside = new Vector3(-all._way.Z, 0.0f, all._way.X);
            all._lip = all._down = path.HalfWidth(i) + OffRoad;
            all._speed = jump.Sleds ? 23.5f : 20.5f;
            all._half = jump.Sleds ? 4.2f : 3.4f;
            all._from = -jump.RunIn;
            all._to = jump.RunOut;
            all._lipHeight = path.Points[i].Y + 5.4f;
            all._rise = Fall * all._lip / (all._speed * all._speed); // highest over the middle of the road
            all.Shape();
            all.Snow(parent);
            all.People(jump.Count, path.Wrap(i));
            parent.AddChild(all);
            return all;
        }

        // ---- The snow ---------------------------------------------------------------

        private const float Softly = 1.6f; // metres over which the ramp and the hill run into each other

        private static float Most(float a, float b, float soft)
        {
            float h = Mathf.Max(soft - Mathf.Abs(a - b), 0.0f) / soft;
            return Mathf.Max(a, b) + h * h * soft * 0.25f;
        }

        /// <summary>How high the snow lies under the way: the land, with the ramp up to the lip and the slope to land on.</summary>
        private float Height(float s)
        {
            float land = Land(s, 0.0f) + 0.25f;
            if (s <= -_lip)
            {
                // Curves up to the lip, steepest at the lip itself.
                float x = -_lip - s, length = 2.0f * (_lipHeight - Mathf.Min(land, _lipHeight - 1.0f)) / _rise + 4.0f;
                float ramp = _lipHeight - _rise * x + _rise * x * x / (2.0f * length);
                return x > length ? land : Most(land, ramp, Mathf.Min(Softly, x * 0.5f + 0.01f));
            }

            if (s < _down) return land;
            float top = Flight(_down) - 1.3f, slope = top - 0.34f * (s - _down);
            return Most(land, slope, Mathf.Min(Softly, (s - _down) * 0.5f + 0.01f));
        }

        private void Shape()
        {
            int n = Mathf.CeilToInt((_to - _from) / Step) + 1;
            _ground = new float[n];
            _clock = new float[n];
            float land = float.MaxValue;
            for (int k = 0; k < n; k++)
            {
                float s = _from + k * Step;
                _ground[k] = Height(s);
                if (land > 1e6f && s > _down && Flight(s) <= _ground[k]) land = s;
                // Gathers way down the run-in, keeps it through the air, and lets it run out.
                float pace = s < -_lip ? Mathf.Lerp(0.55f, 1.0f, Mathf.Clamp((s - _from) / (-_lip - _from) * 1.25f, 0.0f, 1.0f)) : s > land ? Mathf.Lerp(1.0f, 0.6f, Mathf.Clamp((s - land) / (_to - land), 0.0f, 1.0f)) : 1.0f;
                _clock[k] = k == 0 ? 0.0f : _clock[k - 1] + Step / (_speed * pace);
            }

            _touch = land;
        }

        private float _touch; // where they come down

        private void Snow(Node3D parent)
        {
            var st = CoastKit.Begin();
            var faces = new List<Vector3>();
            foreach (var (from, to, lip, sign) in new[] { (_from, -_lip, true, 1.0f), (_down, _to, false, -1.0f) })
            {
                int n = Mathf.CeilToInt((to - from) / 1.5f);
                var rows = new List<Vector3[]>();
                var high = new List<bool>();
                Vector3[] Row(float s, float y, float wide, float drop)
                {
                    // Flat across the top, and down to the land at each side.
                    var row = new Vector3[9];
                    for (int m = 0; m < 9; m++)
                    {
                        float v = (m - 4) / 3.0f * wide;
                        if (m is 0 or 8)
                        {
                            float side = m == 0 ? -1.0f : 1.0f, reach = wide + 0.8f + Mathf.Max(0.0f, y - Land(s, side * (wide + 2.0f))) * 0.95f;
                            row[m] = At(s, side * reach, Land(s, side * reach) - 0.45f);
                        }
                        else row[m] = At(s, v, Mathf.Max(y, Land(s, v) + 0.18f) - drop);
                    }

                    return row;
                }

                for (int k = 0; k <= n; k++)
                {
                    float s = Mathf.Lerp(from, to, k / (float)n), y = Height(s);
                    bool end = lip ? k == 0 : k == n;
                    rows.Add(Row(s, y, _half, end ? 0.6f : 0.0f));
                    high.Add(y > Land(s, 0.0f) + 0.55f);
                }

                // The front of the ramp, towards the road: steep, but no wall.
                float edge = lip ? to : from, tall = Height(edge) - Land(edge, 0.0f), foot = edge + sign * tall * 0.55f;
                var front = new Vector3[9];
                for (int m = 0; m < 9; m++)
                {
                    float v = (m - 4) / 4.0f * (_half + 0.8f + tall * 0.95f);
                    front[m] = At(foot, v, Land(foot, v) - 0.45f);
                }

                rows.Insert(lip ? rows.Count : 0, front);
                high.Insert(lip ? high.Count : 0, true);
                for (int k = 0; k + 1 < rows.Count; k++)
                {
                    for (int m = 0; m < 8; m++)
                    {
                        Vector3 a = rows[k][m], b = rows[k][m + 1], c = rows[k + 1][m + 1], d = rows[k + 1][m];
                        foreach (var (r, q) in new[] { (k, m), (k, m + 1), (k + 1, m + 1), (k, m), (k + 1, m + 1), (k + 1, m) })
                        {
                            bool flatFront = lip ? k == rows.Count - 2 : k == 0; // a clean edge at the lip
                            Vector3 along = flatFront ? rows[k + 1][q] - rows[k][q] : rows[Mathf.Min(r + 1, rows.Count - (lip ? 2 : 1))][q] - rows[Mathf.Max(r - 1, lip ? 0 : 1)][q];
                            Vector3 normal = along.Cross(rows[r][Mathf.Min(q + 1, 8)] - rows[r][Mathf.Max(q - 1, 0)]).Normalized();
                            st.SetNormal(normal.Y < 0.0f ? -normal : normal);
                            st.SetUV(new Vector2((q - 4) / 3.0f * _half, r * 1.5f));
                            st.AddVertex(rows[r][q]);
                        }

                        if (high[k] || high[k + 1]) SnowScenery.AddFace(faces, a, b, c, d);
                    }
                }
            }

            CoastKit.Show(parent, _sleds ? "SledRamps" : "SkiRamps", st, SnowScenery.GroomedMaterial(), true);
            SnowScenery.AddBody(parent, _sleds ? "SledRampBody" : "SkiRampBody", faces, TrackBuilder.RoadLayer, TrackBuilder.OffRoadGroup, 0.05f);

            // Blue lines across the snow, the way a real jump is marked: at the lip and a little before it.
            var paint = CoastKit.Begin();
            foreach (var (s, wide) in new[] { (-_lip - 0.55f, 0.45f), (-_lip - 3.6f, 0.30f), (_down + 0.35f, 0.35f) })
            {
                Vector3 P(float a, float v) => At(a, v, Height(a) + 0.06f);
                CoastKit.Quad(paint, P(s, -_half), P(s, _half), P(s + wide, _half), P(s + wide, -_half), new Color(0.10f, 0.42f, 0.90f));
            }

            CoastKit.Show(parent, _sleds ? "SledRampLines" : "SkiRampLines", paint, CoastKit.Paint());
        }

        /// <summary>Where a flag goes at each side of the lip and the landing.</summary>
        public IEnumerable<Transform3D> Flags()
        {
            foreach (float s in new[] { -_lip - 0.6f, -_lip - 9.0f, _down + 0.6f, _down + 9.0f })
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 p = At(s, side * (_half - 0.15f), Mathf.Max(Height(s), Land(s, side * _half)) - 0.1f);
                    yield return new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(_way.X, _way.Z)), p);
                }
            }
        }

        /// <summary>Nothing may stand here: on the way, its ramps, or under the flight.</summary>
        public bool InTheWay(Vector2 p)
        {
            var off = new Vector3(p.X - _middle.X, 0.0f, p.Y - _middle.Z);
            float s = off.Dot(_way), v = Mathf.Abs(off.Dot(_aside));
            return s > _from + 6.0f && s < _to - 6.0f && v < _half + (Mathf.Abs(s) < _lip + 14.0f ? 9.0f : 2.5f);
        }

        // ---- Who jumps --------------------------------------------------------------

        private void People(int count, int seed)
        {
            var random = new RandomNumberGenerator { Seed = (ulong)seed };
            var coats = new[] { new Color(1.0f, 0.45f, 0.10f), new Color(0.12f, 0.45f, 0.92f), new Color(0.95f, 0.18f, 0.15f), new Color(0.35f, 0.80f, 0.20f), new Color(0.80f, 0.25f, 0.75f), new Color(1.0f, 0.78f, 0.12f) };
            float round = _clock[^1];
            for (int k = 0; k < count; k++)
            {
                var one = new One { Late = (k + random.RandfRange(-0.22f, 0.22f)) * round / count, Aside = random.RandfRange(0.35f, 1.0f) * (k % 2 == 0 ? 1.0f : -1.0f) * (_half - 1.9f), Coat = new Color(coats[k % coats.Length], random.Randf()), Spray = Spray(_sleds) };
                AddChild(one.Spray);
                _people.Add(one);
            }

            var box = new Aabb(At(_from, 0.0f, _ground[0]), Vector3.Zero).Expand(At(_to, 0.0f, _ground[^1])).Expand(At(0.0f, 0.0f, Flight(0.0f))).Grow(8.0f);
            AddChild(_drawn = new CraftedMovers("Riders", _sleds ? WinterPeople.Snowmobile() : WinterPeople.Skier(), _sleds ? WinterPeople.Snowmobile(false) : WinterPeople.Skier(false), SnowProps.Crafted, count, _sleds ? 150.0f : 120.0f, 620.0f, box));
        }

        /// <summary>Snow thrown up behind: it stays where it was thrown.</summary>
        private static GpuParticles3D Spray(bool much)
        {
            var swell = new Curve();
            swell.AddPoint(new Vector2(0.0f, 0.35f));
            swell.AddPoint(new Vector2(1.0f, 1.0f));
            return new GpuParticles3D
            {
                Name = "Spray", Amount = much ? 26 : 12, Lifetime = 0.8f, LocalCoords = false, Emitting = false, CastShadow = CoastKit.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, DrawPass1 = SprayMesh, VisibilityRangeEnd = 300.0f,
                VisibilityAabb = new Aabb(Vector3.One * -25.0f, Vector3.One * 50.0f),
                ProcessMaterial = new ParticleProcessMaterial
                {
                    EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.3f, Direction = Vector3.Up, Spread = 50.0f, InitialVelocityMin = much ? 2.0f : 1.0f, InitialVelocityMax = much ? 5.5f : 3.0f,
                    Gravity = Vector3.Down * 5.0f, ScaleMin = much ? 0.7f : 0.4f, ScaleMax = much ? 1.4f : 0.8f, ScaleCurve = new CurveTexture { Curve = swell }, ColorRamp = new GradientTexture1D { Gradient = SprayFade },
                },
            };
        }

        private static Mesh _sprayMesh;
        private static Mesh SprayMesh => _sprayMesh ??= new QuadMesh { Size = Vector2.One * 1.5f, Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, AlbedoTexture = new GradientTexture2D { Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1.0f, 0.5f), Gradient = new Gradient { Offsets = new[] { 0.0f, 0.45f, 1.0f }, Colors = new[] { Colors.White, new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0) } } } } };
        private static Gradient SprayFade => new Gradient { Offsets = new[] { 0.0f, 0.4f, 1.0f }, Colors = new[] { new Color(0.95f, 0.97f, 1.0f, 0.7f), new Color(0.95f, 0.97f, 1.0f, 0.4f), new Color(0.95f, 0.97f, 1.0f, 0.0f) } };

        private float GroundAt(float s)
        {
            float f = Mathf.Clamp((s - _from) / Step, 0.0f, _ground.Length - 1.001f);
            int k = (int)f;
            return Mathf.Lerp(_ground[k], _ground[k + 1], f - k);
        }

        /// <summary>How high a rider is: on the snow, or in the air.</summary>
        private float HeightAt(float s) => s > -_lip && s < _touch ? Flight(s) : GroundAt(s);

        public override void _Process(double delta)
        {
            _time += (float)delta;
            _drawn.Begin();
            float round = _clock[^1];
            for (int n = 0; n < _people.Count; n++)
            {
                One one = _people[n];
                float gone = _time + one.Late + round, t = gone % round;
                int turn = (int)(gone / round), k = System.Array.BinarySearch(_clock, t);
                if (k < 0) k = Mathf.Clamp(~k - 1, 0, _clock.Length - 2);
                float s = _from + Step * (Mathf.Min(k, _clock.Length - 2) + Mathf.Clamp((t - _clock[k]) / Mathf.Max(_clock[Mathf.Min(k + 1, _clock.Length - 1)] - _clock[k], 1e-4f), 0.0f, 1.0f));
                bool flies = s > -_lip && s < _touch;
                // Little turns on the snow, straight over the jump.
                float calm = Mathf.Clamp((Mathf.Abs(s + _lip) - 12.0f) / 15.0f, 0.0f, 1.0f) * (s < -_lip || s > _touch ? 1.0f : 0.0f), wave = s * 0.13f + n * 2.1f;
                float aside = one.Aside + Mathf.Sin(wave) * 1.1f * calm, y = HeightAt(s);
                float climb = flies ? _rise - Fall * (s + _lip) / (_speed * _speed) : (GroundAt(s + 0.6f) - GroundAt(s - 0.6f)) / 1.2f;
                float through = Mathf.Clamp((s + _lip) / (_touch + _lip), 0.0f, 1.0f);
                if (_sleds && flies) climb = Mathf.Lerp(_rise, -0.22f, Mathf.SmoothStep(0.0f, 1.0f, through)) + 0.16f * Mathf.Sin(through * Mathf.Pi); // nose up, and down again to land on both ends
                Vector3 way = (_way + _aside * (Mathf.Cos(wave) * 0.14f * calm) + Vector3.Up * climb).Normalized();
                Vector3 across = Vector3.Up.Cross(way).Normalized();
                var basis = new Basis(across, way.Cross(across), way);
                if (!_sleds && flies)
                {
                    // Some just fly, some spin round once, some go over backwards.
                    float done = Mathf.SmoothStep(0.08f, 0.88f, through) * Mathf.Tau;
                    int trick = (n + turn) % 3;
                    if (trick == 1) basis = basis.Rotated(basis.Y, done);
                    if (trick == 2) basis = basis.Rotated(basis.X, -done);
                }
                else if (_sleds && flies) basis = basis.Rotated(basis.Z, Mathf.Sin(through * Mathf.Pi) * 0.22f * ((n + turn) % 2 == 0 ? 1.0f : -1.0f)); // a little lean in the air

                // A flip turns about the middle of the body, not about the skis.
                Vector3 at = At(s, aside, y), middle = Vector3.Up * 1.15f;
                if (!_sleds && flies) at += middle - basis * middle;
                float size = Mathf.Clamp(Mathf.Min(s - _from, _to - s) / 4.0f, 0.02f, 1.0f) * (_sleds ? 1.3f : 1.45f); // a bit large, to be seen at speed; comes and goes at the far ends, in the trees
                _drawn.Put(new Transform3D(basis.Scaled(Vector3.One * size), at), one.Coat);
                one.Spray.GlobalPosition = at - way * (_sleds ? 1.5f : 0.7f) + Vector3.Up * 0.2f;
                one.Spray.Emitting = !flies && size > 1.2f;
            }

            _drawn.End();
        }
    }
}
