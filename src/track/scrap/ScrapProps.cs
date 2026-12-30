using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The scrap itself: stacks of crushed cars, containers, pipes, tyres and wrecks on the ground beside the road,
    /// lamps and chimneys behind them, and drowned towers out in the flood. Always in the same places. None stands on a road or a short
    /// cut. Of those a car can reach, tyres and wrecks give way (LooseItems) and the rest is solid.
    /// </summary>
    public sealed class ScrapProps
    {
        private static readonly Color Rust = ScrapScenery.Rust, Steel = ScrapScenery.Steel, Dark = ScrapScenery.Dark, Yellow = ScrapScenery.Yellow, Teal = ScrapScenery.Teal;

        private readonly Node3D _city;
        private readonly TrackPath _path;
        private readonly ScrapTerrain _land;
        private readonly List<(Vector2 at, float room)> _taken, _signs;
        private readonly LooseItems _loose;
        private LooseKind _tyre, _wreck;
        private readonly ForestCrowd _crowd = new ForestCrowd { Name = "Scrap", Square = 150.0f };
        private readonly List<Vector3> _solid = new List<Vector3>();
        private readonly RandomNumberGenerator _random = new RandomNumberGenerator { Seed = 77 };

        public ScrapProps(Node3D city, TrackPath path, ScrapTerrain land, List<(Vector2 at, float room)> taken, List<(Vector2 at, float room)> signs)
        {
            _city = city;
            _path = path;
            _land = land;
            _taken = taken;
            _signs = signs;
            _loose = new LooseItems(OnRoad, Lowest);
        }

        public void Place(Material paint, Material lit)
        {
            for (int k = 0; k < 3; k++) _crowd.Small("Car stack " + (k + 1), Stack(k), paint, 0.0f, 2.0f, 900.0f, false);
            for (int k = 0; k < 2; k++) _crowd.Small("Containers " + (k + 1), Containers(k), paint, 0.0f, 2.0f, 1200.0f, false);
            _crowd.Small("Pipes", Pipes(), paint, 0.0f, 2.0f, 700.0f, false);
            _tyre = new LooseKind
            {
                Name = "Tyres", Mesh = Tyre(), Material = paint, Half = TyreHigh * 0.5f, Shape = Round(TyreRadius, TyreHigh * 0.5f, 12), Middles = new[] { Vector3.Zero }, Radius = 0.75f,
                Mass = 30.0f, Cost = 0.025f, Throw = 1.12f, Lift = 0.13f, Aside = 0.22f, Range = 420.0f,
            };
            _wreck = new LooseKind
            {
                Name = "Wreck", Mesh = Wreck(), Material = paint, Half = 0.55f, Shape = new BoxShape3D { Size = new Vector3(2.0f, 1.1f, 4.6f) }, Middles = new[] { new Vector3(0.0f, 0.0f, -1.6f), Vector3.Zero, new Vector3(0.0f, 0.0f, 1.6f) }, Radius = 1.05f,
                Mass = 400.0f, Cost = 0.10f, Throw = 1.0f, Lift = 0.06f, Aside = 0.35f, Range = 480.0f,
            };
            _crowd.Small("Scraps", Scraps(), paint, 0.125f, 2.0f, 170.0f, true);
            _crowd.Small("Chimney", Chimney(false), paint, 0.0f, 2.0f, 4000.0f, false);
            _crowd.Small("Chimney lamps", Chimney(true), lit, 0.0f, 2.0f, 4000.0f, false);
            _crowd.Small("Drowned tower", Tower(false), paint, 0.0f, 2.0f, 4000.0f, false);
            _crowd.Small("Tower windows", Tower(true), lit, 0.0f, 2.0f, 4000.0f, false);
            _crowd.Small("Lamp mast", Mast(false), paint, 0.0f, 2.0f, 700.0f, false);
            _crowd.Small("Lamps", Mast(true), lit, 0.0f, 2.0f, 1200.0f, false);

            BesideRoad();
            FarOff();
            _crowd.Commit();
            _city.AddChild(_crowd);
            _loose.Commit(SceneryNotes.Number("src/track/scrap/ScrapProps.cs", nameof(BesideRoad)));
            _city.AddChild(_loose);
            SnowScenery.AddBody(_city, "ScrapBody", _solid, TrackBuilder.WallLayer, null, 0.05f);
        }

        /// <summary>Walks along both sides of every road and puts something at each place that has room for it.</summary>
        private void BesideRoad()
        {
            foreach (ScrapTerrain.Strip s in _land.Strips)
            {
                if (s.Road == null) continue;
                for (int i = 0; i < s.Count; i += 4)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (s.Clear[i]) continue;
                        Vector3 At(float out_) { Vector3 p = s.Points[i] + CoastKit.Flat(s.Rights[i]) * side * (s.Half[i] + out_); p.Y = _land.Height(p); return p; }
                        float roll = _random.Randf();
                        // Close by: small things, seldom, and never on the way out of a turn a car would run wide in.
                        if (i % 12 == 0 && roll < 0.55f) Put(roll < 0.25f ? "Tyres" : "Wreck", At(_random.RandfRange(7.0f, 13.0f)), roll < 0.25f ? 1.9f : 2.9f, 1.0f, roll < 0.25f ? new Vector3(3.2f, 2.6f, 3.2f) : new Vector3(2.6f, 2.4f, 5.4f), Turn());
                        if (i % 4 == 0) Put("Scraps", At(_random.RandfRange(1.5f, 24.0f)), 0.8f, 0.0f, Vector3.Zero, Turn(), false);
                        // Further out: stacks, containers and pipes, mostly lined up with the road.
                        float along = Mathf.Atan2(s.Road.Tangents[i].X, s.Road.Tangents[i].Z) + (_random.Randf() - 0.5f) * 0.3f;
                        if (i % 8 == 0)
                        {
                            float which = _random.Randf();
                            Vector3 p = At(_random.RandfRange(15.0f, 30.0f));
                            if (which < 0.45f) { int k = _random.RandiRange(0, 2); Put("Car stack " + (k + 1), p, 4.6f, 4.0f, new Vector3(5.4f, 3.0f + 2.1f * (k + 2), 5.6f), along); }
                            else if (which < 0.7f) { int k = _random.RandiRange(0, 1); Put("Containers " + (k + 1), p, 7.4f, 4.0f, new Vector3(k == 0 ? 5.4f : 2.8f, k == 0 ? 6.0f : 8.6f, 12.4f), along); }
                            else if (which < 0.8f) Put("Pipes", p, 6.6f, 4.0f, new Vector3(6.6f, 5.4f, 11.0f), along);
                        }

                        if (i % 40 == (side > 0 ? 0 : 20))
                        {
                            Vector3 p = At(9.0f);
                            if (Free(p, 1.5f, 2.0f) && !BySign(p, 1.5f))
                            {
                                float turn = Mathf.Atan2(-s.Rights[i].X * side, -s.Rights[i].Z * side);
                                Add("Lamp mast", p, turn, Colors.White);
                                Add("Lamps", p, turn, Colors.White);
                                ForestProps.Pillar(_solid, p, 0.8f, -2.0f, 12.0f);
                                Take(p, 1.5f);
                            }
                        }
                    }
                }
            }
        }

        private float Turn() => _random.Randf() * Mathf.Tau;

        private void FarOff()
        {
            Vector2 low = _land.Min, size = _land.Max - _land.Min;
            for (int n = 0; n < 900; n++)
            {
                Vector2 p = low + new Vector2(_random.Randf(), _random.Randf()) * size;
                float far = _land.FromRoad(p.X, p.Y);
                var at = new Vector3(p.X, _land.Height(p.X, p.Y), p.Y);
                if (far < 55.0f) continue;
                if (far < 110.0f && at.Y > _land.Water + 2.0f)
                {
                    int k = _random.RandiRange(0, 2);
                    Put("Car stack " + (k + 1), at, 9.0f, 0.0f, new Vector3(5.4f, 3.0f + 2.1f * (k + 2), 5.6f), Turn(), true, 1.8f);
                }
                else if (far > 95.0f && n % 9 == 0 && Free(at, 24.0f, 0.0f))
                {
                    Take(at, 24.0f);
                    float turn = Turn();
                    Add("Chimney", at, turn, Colors.White, _random.RandfRange(0.8f, 1.35f));
                }
            }

            // The drowned city: a wide ring of dead towers, a few windows still lit.
            Vector2 middle = low + size * 0.5f;
            for (int n = 0; n < 170; n++)
            {
                float turn = Mathf.Tau * (n + 0.6f * _random.Randf()) / 170.0f * 3.0f, far = _random.RandfRange(0.56f, 1.02f);
                var p = middle + new Vector2(Mathf.Cos(turn) * (size.X * far + 80.0f), Mathf.Sin(turn) * (size.Y * far + 140.0f));
                bool inside = p.X > low.X && p.X < low.X + size.X && p.Y > low.Y && p.Y < low.Y + size.Y;
                if (inside && _land.FromRoad(p.X, p.Y) < 139.0f) continue;
                float tall = _random.RandfRange(0.5f, 1.6f), wide = _random.RandfRange(0.7f, 1.4f), way = Turn(), shade = _random.RandfRange(0.7f, 1.1f);
                var basis = new Basis(Vector3.Up, way).Rotated(Vector3.Right, _random.RandfRange(-0.06f, 0.06f)) * Basis.FromScale(new Vector3(wide, tall, wide));
                var t = new Transform3D(basis, new Vector3(p.X, _land.Water - 3.0f, p.Y));
                _crowd.Add("Drowned tower", t, new Color(shade, shade, shade));
                _crowd.Add("Tower windows", t, Colors.White);
            }
        }

        /// <summary>Puts a thing down if there is room, on fairly level ground above the water. `size` is its solid box.</summary>
        private void Put(string name, Vector3 at, float room, float clear, Vector3 size, float turn, bool solid = true, float scale = 1.0f)
        {
            if (at.Y < _land.Water + 0.5f || _land.Normal(at.X, at.Z).Y < (solid ? 0.90f : 0.8f) || !Free(at, room, clear)) return;
            if (solid) Take(at, room);
            float shade = _random.RandfRange(0.72f, 1.12f);
            if (BySign(at, room)) return;
            if (name == "Tyres") { _loose.Add(_tyre, TyrePile(at, turn)); return; }
            if (name == "Wreck") { _loose.Add(_wreck, new Transform3D(new Basis(Vector3.Up, turn), at + Vector3.Up * 0.55f)); return; }
            Add(name, at, turn, new Color(shade, shade, shade), scale);
            if (!solid) return;
            var rig = new ScrapRig { At = new Transform3D(new Basis(Vector3.Up, turn).Scaled(Vector3.One * scale), at) };
            rig.Block(new Vector3(0.0f, size.Y * 0.5f - 1.0f, 0.0f), new Vector3(size.X, size.Y + 2.0f, size.Z));
            _solid.AddRange(rig.Solid);
        }

        private void Add(string name, Vector3 at, float turn, Color color, float scale = 1.0f)
        {
            _crowd.Add(name, new Transform3D(new Basis(Vector3.Up, turn).Scaled(Vector3.One * scale), at), color);
            if (name == "Chimney") _crowd.Add("Chimney lamps", new Transform3D(new Basis(Vector3.Up, turn).Scaled(Vector3.One * scale), at), Colors.White);
        }

        private void Take(Vector3 p, float room) { _taken.Add((new Vector2(p.X, p.Z), room)); }

        /// <summary>True where a turn sign stands. Asked last, so that a sign that moves only clears its own spot and leaves all other scrap where it was.</summary>
        private bool BySign(Vector3 at, float room)
        {
            foreach (var (other, wide) in _signs) if (new Vector2(at.X, at.Z).DistanceSquaredTo(other) < (room + wide) * (room + wide)) return true;
            return false;
        }

        // ---- Tyres and wrecks that a car knocks about ------------------------------------------

        private const float TyreRadius = 0.85f, TyreHigh = 0.62f;

        /// <summary>Four on the ground and three on top of them, none inside another.</summary>
        private static Transform3D[] TyrePile(Vector3 at, float turn)
        {
            var pile = new Transform3D[7];
            for (int k = 0; k < 7; k++)
            {
                float a = turn + Mathf.Tau * k / 4.0f, out_ = k < 4 ? 1.23f : 0.06f * (k - 5);
                pile[k] = new Transform3D(new Basis(Vector3.Up, a * 1.7f), at + new Vector3(Mathf.Cos(a) * out_, TyreHigh * 0.5f + (k < 4 ? 0.0f : (k - 3) * (TyreHigh + 0.02f)), Mathf.Sin(a) * out_));
            }

            return pile;
        }

        /// <summary>Whether a spot is on a road or short cut, and where beside it something could lie instead. In a bowl or where the road stands clear of the ground: nowhere.</summary>
        private (bool on, Vector3? beside) OnRoad(Vector3 p)
        {
            foreach (ScrapTerrain.Strip s in _land.Strips)
            {
                for (int i = 0; i < s.Count; i++)
                {
                    Vector3 off = p - s.Points[i];
                    if (Mathf.Abs(off.Y) > 4.0f || off.X * off.X + off.Z * off.Z > 900.0f) continue;
                    Vector3 right = CoastKit.Flat(s.Rights[i]), ahead = right.Cross(Vector3.Up);
                    float half = s.Road != null && s.Road.HasTube(i) ? Mathf.Max(s.Road.Tubes[i].HalfWidth(1), s.Road.Tubes[i].HalfWidth(-1)) : s.Half[i];
                    if (Mathf.Abs(off.Dot(ahead)) > TrackPath.Step || Mathf.Abs(off.Dot(right)) > half + 0.8f) continue;
                    if (s.Clear[i] || s.Road != null && (s.Road.HasTube(i) || s.Road.LeftWalls[i] != 0.0f || s.Road.RightWalls[i] != 0.0f)) return (true, null);
                    Vector3 beside = s.Points[i] + right * (off.Dot(right) < 0.0f ? -1.0f : 1.0f) * (half + 4.0f);
                    return (true, ScrapScenery.Near(_land, beside, 1.5f) || beside.Y < _land.Water + 0.5f ? null : beside);
                }
            }

            return (false, null);
        }

        private float Lowest(Vector3 p) => Mathf.Max(_land.Height(p) - 2.5f, _land.Water - 1.2f);

        private bool Free(Vector3 at, float room, float clear)
        {
            var p = new Vector2(at.X, at.Z);
            foreach (var (other, wide) in _taken) if (p.DistanceSquaredTo(other) < (room + wide) * (room + wide)) return false;
            return clear <= 0.0f && room < 1.0f || !ScrapScenery.Near(_land, at, room + clear);
        }

        // ---- What each thing looks like: its foot at the middle, its length along z ---------------------

        private static Mesh Done(ScrapRig rig, bool glow = false) => (glow ? rig.Glow : rig.Steel).Commit();

        private static Color Paint(int n)
        {
            Color c = (n % 6) switch { 0 => Rust, 1 => Teal, 2 => Steel, 3 => new Color(0.52f, 0.13f, 0.09f), 4 => new Color(0.62f, 0.47f, 0.20f), _ => new Color(0.30f, 0.17f, 0.12f) };
            float shade = 0.75f + 0.5f * ScrapMachines.Hash(n, 31);
            return c * new Color(shade, shade, shade);
        }

        /// <summary>Crushed cars, two rows of them, piled two to four high.</summary>
        private static Mesh Stack(int kind)
        {
            var rig = new ScrapRig();
            int n = kind * 40;
            for (int layer = 0; layer < kind + 2; layer++)
            {
                for (int row = -1; row <= 1; row += 2)
                {
                    n++;
                    if (layer == kind + 1 && row > 0 && kind != 1) continue;
                    float a = ScrapMachines.Hash(n, 41) - 0.5f, b = ScrapMachines.Hash(n, 42) - 0.5f;
                    rig.At = new Transform3D(new Basis(Vector3.Up, a * 0.2f), new Vector3(row * 1.38f + b * 0.3f, layer * 2.05f - 0.3f, a * 0.8f));
                    rig.Box(new Vector3(0.0f, 0.55f, 0.0f), new Vector3(2.4f, 0.95f, 5.0f), Paint(n));
                    rig.Box(new Vector3(0.0f, 1.45f, 0.3f), new Vector3(2.0f, 0.9f, 2.7f), Paint(n + 3));
                    rig.Box(new Vector3(0.0f, 1.45f, 0.3f), new Vector3(2.04f, 0.4f, 2.3f), Dark);
                }
            }

            return Done(rig);
        }

        private static Mesh Containers(int kind)
        {
            var rig = new ScrapRig();
            foreach (var (x, y, n) in kind == 0 ? new[] { (-1.35f, 0.0f, 1), (1.35f, 0.0f, 3), (-1.2f, 2.7f, 4) } : new[] { (0.0f, 0.0f, 0), (0.1f, 2.7f, 1), (-0.1f, 5.4f, 5) })
            {
                Color c = Paint(n);
                rig.Box(new Vector3(x, y + 1.2f, 0.0f), new Vector3(2.5f, 2.6f, 12.0f), c);
                for (int k = 0; k < 12; k++) foreach (float s in new[] { -1.27f, 1.27f }) rig.Box(new Vector3(x + s, y + 1.2f, -5.5f + k), new Vector3(0.08f, 2.2f, 0.45f), c * new Color(0.72f, 0.72f, 0.72f));
                rig.Box(new Vector3(x, y + 1.2f, 6.02f), new Vector3(0.12f, 2.4f, 0.06f), Dark);
            }

            return Done(rig);
        }

        private static Mesh Pipes()
        {
            var rig = new ScrapRig();
            foreach (var (x, y, n) in new[] { (-2.1f, 1.0f, 0), (0.0f, 1.0f, 2), (2.1f, 1.0f, 0), (-1.05f, 2.8f, 2), (1.05f, 2.8f, 0), (0.0f, 4.6f, 4) })
            {
                float z = ScrapMachines.Hash(n + (int)(x * 10.0f), 51) - 0.5f;
                rig.Wheel(new Vector3(x, y - 0.2f, -5.2f + z), new Vector3(x, y - 0.2f, 5.2f + z), 1.05f, Paint(n), Dark, 12);
            }

            return Done(rig);
        }

        /// <summary>One tyre, lying flat, round its own middle.</summary>
        private static Mesh Tyre()
        {
            var rig = new ScrapRig();
            rig.Wheel(Vector3.Down * TyreHigh * 0.5f, Vector3.Up * TyreHigh * 0.5f, TyreRadius, new Color(0.08f, 0.08f, 0.09f), new Color(0.03f, 0.03f, 0.03f), 12);
            return Done(rig);
        }

        /// <summary>A solid drum of flat faces, which rolls. Not Godot's own cylinder: see ForestProps.Pillar for what that does.</summary>
        private static Shape3D Round(float radius, float half, int faces)
        {
            var points = new Vector3[faces * 2];
            for (int k = 0; k < faces; k++)
            {
                float a = Mathf.Tau * k / faces;
                points[k] = new Vector3(Mathf.Cos(a) * radius, -half, Mathf.Sin(a) * radius);
                points[k + faces] = new Vector3(Mathf.Cos(a) * radius, half, Mathf.Sin(a) * radius);
            }

            return new ConvexPolygonShape3D { Points = points };
        }

        /// <summary>A hover car that didn't make it: a bent hull with its pods torn off.</summary>
        private static Mesh Wreck()
        {
            var rig = new ScrapRig { At = new Transform3D(new Basis(new Vector3(0.2f, 0.0f, 1.0f).Normalized(), 0.22f), Vector3.Down * 0.15f) };
            rig.Box(new Vector3(0.0f, 0.2f, 0.0f), new Vector3(1.9f, 0.8f, 4.6f), Paint(1));
            rig.Box(new Vector3(0.0f, 0.85f, 0.5f), new Vector3(1.3f, 0.7f, 1.9f), Dark);
            rig.Beam(new Vector3(0.9f, 0.3f, -1.4f), new Vector3(2.1f, 0.9f, -1.9f), 0.3f, Rust);
            rig.Wheel(new Vector3(-1.5f, 0.1f, 0.6f), new Vector3(-1.5f, 0.2f, 2.4f), 0.5f, Steel, Dark, 8);
            rig.Box(new Vector3(0.0f, 0.75f, -1.7f), new Vector3(1.7f, 0.08f, 1.5f), Paint(4));
            return Done(rig);
        }

        private static Mesh Scraps()
        {
            var rig = new ScrapRig();
            for (int k = 0; k < 7; k++)
            {
                float a = ScrapMachines.Hash(k, 61), b = ScrapMachines.Hash(k, 62), c = ScrapMachines.Hash(k, 63);
                rig.At = new Transform3D(new Basis(new Vector3(a, b, c).Normalized(), 4.0f * a), new Vector3((a - 0.5f) * 2.6f, 0.1f, (b - 0.5f) * 2.6f));
                rig.Box(Vector3.Zero, new Vector3(0.12f + 0.5f * c, 0.1f, 0.5f + 0.9f * b), Paint(k));
            }

            return Done(rig);
        }

        private static Mesh Chimney(bool lamps)
        {
            var rig = new ScrapRig();
            const float high = 92.0f;
            for (int k = 0; k < 6; k++) rig.Wheel(new Vector3(0.0f, k * high / 6.0f - 6.0f, 0.0f), new Vector3(0.0f, (k + 1) * high / 6.0f - 6.0f, 0.0f), 5.6f - 0.45f * k, k == 5 ? new Color(0.62f, 0.22f, 0.13f) : Steel * new Color(0.9f, 0.85f, 0.8f), Dark, 14);
            rig.Box(new Vector3(13.0f, 9.0f, 0.0f), new Vector3(18.0f, 30.0f, 26.0f), Rust);
            rig.Box(new Vector3(-11.0f, 4.0f, 3.0f), new Vector3(15.0f, 20.0f, 18.0f), Steel);
            rig.Beam(new Vector3(13.0f, 22.0f, 0.0f), new Vector3(0.0f, 34.0f, 0.0f), 3.0f, Rust);
            for (int k = 0; k < 8; k++) rig.Lamp(new Vector3(13.0f + (k % 4 - 1.5f) * 4.0f, 6.0f + 7.0f * (k / 4), 13.1f), new Vector3(2.0f, 2.6f, 0.1f), new Color(1.0f, 0.62f, 0.24f));
            for (int k = 0; k < 4; k++) rig.Lamp(new Vector3(Mathf.Cos(k * 1.57f), 0.0f, Mathf.Sin(k * 1.57f)) * 3.6f + Vector3.Up * (high - 9.0f), Vector3.One * 1.3f, new Color(1.0f, 0.10f, 0.05f));
            return Done(rig, lamps);
        }

        private static Mesh Tower(bool lamps)
        {
            var rig = new ScrapRig();
            Color c = new Color(0.17f, 0.22f, 0.25f);
            rig.Box(new Vector3(0.0f, 45.0f, 0.0f), new Vector3(34.0f, 110.0f, 28.0f), c);
            rig.Box(new Vector3(5.0f, 108.0f, 2.0f), new Vector3(18.0f, 24.0f, 17.0f), c * new Color(0.85f, 0.85f, 0.85f));
            for (int k = 0; k < 12; k++) rig.Box(new Vector3(0.0f, 8.0f + k * 8.0f, 0.0f), new Vector3(34.6f, 1.0f, 28.6f), c * new Color(0.6f, 0.6f, 0.6f));
            for (int k = 0; k < 22; k++)
            {
                float a = ScrapMachines.Hash(k, 71), b = ScrapMachines.Hash(k, 72);
                float x = Mathf.Round((a - 0.5f) * 9.0f) * 3.2f, y = 12.0f + Mathf.Floor(b * 10.0f) * 8.0f, side = k % 2 == 0 ? 1.0f : -1.0f;
                rig.Lamp(new Vector3(x, y, side * 14.1f), new Vector3(2.2f, 2.6f, 0.1f), k % 5 == 0 ? new Color(0.35f, 0.75f, 0.80f) : new Color(0.95f, 0.62f, 0.28f));
            }

            return Done(rig, lamps);
        }

        private static Mesh Mast(bool lamps)
        {
            var rig = new ScrapRig();
            rig.Truss(new Vector3(0.0f, -1.0f, 0.0f), new Vector3(0.0f, 14.0f, 0.0f), 0.9f, 0.16f, Rust);
            rig.Box(new Vector3(0.0f, 14.4f, 0.0f), new Vector3(4.2f, 0.4f, 0.8f), Dark);
            foreach (float x in new[] { -1.5f, -0.5f, 0.5f, 1.5f })
            {
                rig.Box(new Vector3(x, 15.1f, 0.0f), new Vector3(0.85f, 1.0f, 0.6f), Dark);
                rig.Lamp(new Vector3(x, 15.0f, 0.34f), new Vector3(0.7f, 0.8f, 0.08f), new Color(1.0f, 0.88f, 0.62f));
            }

            return Done(rig, lamps);
        }
    }
}
