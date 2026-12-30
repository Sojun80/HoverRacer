using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The heavy equipment of a Scrap track, each where a "machine" line in the track file puts it: beside the
    /// road, over it, or round it. Everything within reach of a car is solid, with plain flat shapes that turn a car
    /// away rather than catch it. The parts that move do so out of reach, except the dozer.
    /// </summary>
    public sealed class ScrapMachines
    {
        public static readonly string[] Names = { "dragline", "truck", "crusher", "conveyor", "dozer", "crane", "excavator", "drum", "furnace" };

        // Every machine here is a Drumlok, in the maker's sand color.
        private static readonly Color Rust = ScrapScenery.Rust, Steel = ScrapScenery.Steel, Dark = ScrapScenery.Dark, Body = new Color(0.80f, 0.68f, 0.46f), Teal = ScrapScenery.Teal;
        private static readonly Color Tyre = new Color(0.07f, 0.07f, 0.08f), Window = new Color(1.0f, 0.82f, 0.45f), Red = new Color(1.0f, 0.12f, 0.06f), Hot = new Color(1.0f, 0.48f, 0.08f), White = new Color(1.0f, 0.95f, 0.85f);

        /// <summary>Spots the machines stand on, so that no scrap is strewn there.</summary>
        public readonly List<(Vector2 at, float room)> Taken = new List<(Vector2, float)>();

        private readonly Node3D _city;
        private readonly TrackPath _path;
        private readonly ScrapTerrain _land;
        private readonly ScrapMotion _motion = new ScrapMotion { Name = "MovingParts" };
        private readonly List<Vector3> _solid = new List<Vector3>();
        private Material _paint, _lit;

        public ScrapMachines(Node3D city, TrackPath path, ScrapTerrain land)
        {
            _city = city;
            _path = path;
            _land = land;
        }

        public void Place(Material paint, Material lit)
        {
            _paint = paint;
            _lit = lit;
            _city.AddChild(_motion);
            foreach (TrackPath road in _path.Branch != null ? new[] { _path, _path.Branch } : new[] { _path })
            {
                foreach (TrackMachine m in road.Machines)
                {
                    int i = road.Wrap((m.From + m.To) / 2);
                    float half = road.HalfWidth(i), x = m.Side * (half + m.Out);
                    Transform3D at = Upright(road, i);
                    var rig = new ScrapRig { At = at };
                    switch (m.Name)
                    {
                        case "dragline": Dragline(rig, x, m.Side); break;
                        case "truck": Truck(rig, half); break;
                        case "excavator": Excavator(rig, half, x, m.Side); break;
                        case "crane": Crane(rig, half, m); break;
                        case "dozer": Dozer(road, i, m, at); break;
                        case "conveyor": Conveyor(rig, road, m); break;
                        case "crusher": Crusher(rig, road, m); break;
                        case "drum": Drum(rig, road, m); break;
                        case "furnace": Furnace(rig, road, m); break;
                    }

                    _solid.AddRange(rig.Solid);
                    rig.Show(_city, char.ToUpperInvariant(m.Name[0]) + m.Name[1..], paint, lit);
                }
            }

            SnowScenery.AddBody(_city, "Machines", _solid, TrackBuilder.WallLayer, null, 0.05f);
        }

        /// <summary>A place on the road, turned the way the road goes but standing upright.</summary>
        private static Transform3D Upright(TrackPath road, int i)
        {
            Vector3 ahead = CoastKit.Flat(road.Tangents[road.Wrap(i)]);
            return new Transform3D(new Basis(ahead.Cross(Vector3.Up), Vector3.Up, -ahead), road.Point(i));
        }

        /// <summary>How high the ground lies at a spot, seen from the machine.</summary>
        private float Ground(ScrapRig rig, float x, float z) { Vector3 p = rig.At * new Vector3(x, 0.0f, z); return _land.Height(p) - rig.At.Origin.Y; }

        private void Take(ScrapRig rig, float x, float z, float room) { Vector3 p = rig.At * new Vector3(x, 0.0f, z); Taken.Add((new Vector2(p.X, p.Z), room)); }

        /// <summary>A part that moves: built round its own middle, then placed by `pose` in the machine's own metres.</summary>
        private void Moving(ScrapRig on, string name, Action<ScrapRig> build, Func<float, Transform3D> pose)
        {
            var part = new ScrapRig();
            build(part);
            var node = new Node3D { Name = name };
            part.Show(node, name, _paint, _lit);
            Transform3D at = on.At;
            _motion.AddChild(node);
            _motion.Move(node, t => at * pose(t));
        }

        // ---- Over and beside the road --------------------------------------------

        /// <summary>A walking dragline: a house as large as a block of flats, and a boom that swings its bucket across, high over the road.</summary>
        private void Dragline(ScrapRig rig, float x, int side)
        {
            x += side * 14.0f;
            float g = Ground(rig, x, 0.0f);
            Take(rig, x, 0.0f, 30.0f);
            foreach (float z in new[] { -13.0f, 13.0f }) rig.Box(new Vector3(x, g + 1.2f, z), new Vector3(30.0f, 4.0f, 6.0f), Dark, true);
            rig.Wheel(new Vector3(x, g - 2.0f, 0.0f), new Vector3(x, g + 4.4f, 0.0f), 12.5f, Rust, Dark, 24, 0.0f, true);
            Vector3 turn = new Vector3(x, g + 4.5f, 0.0f);
            Moving(rig, "DraglineBoom", p =>
            {
                p.Box(new Vector3(0.0f, 7.0f, 4.0f), new Vector3(17.0f, 13.0f, 26.0f), Body);
                p.Box(new Vector3(0.0f, 14.0f, 4.0f), new Vector3(18.0f, 1.0f, 27.0f), Dark);
                p.Box(new Vector3(0.0f, 16.5f, 8.0f), new Vector3(8.0f, 5.0f, 9.0f), Rust);
                p.Box(new Vector3(6.4f, 9.0f, -10.5f), new Vector3(4.6f, 5.0f, 4.0f), Body);
                p.Lamp(new Vector3(6.4f, 9.6f, -12.55f), new Vector3(4.0f, 2.4f, 0.1f), Window);
                for (int n = 0; n < 6; n++) foreach (float s in new[] { -8.55f, 8.55f }) p.Lamp(new Vector3(s, 9.5f, -5.0f + n * 4.0f), new Vector3(0.1f, 1.2f, 2.2f), Window);
                p.Box(new Vector3(0.0f, 2.2f, -9.1f), new Vector3(17.1f, 1.6f, 0.3f), Dark);
                foreach (float s in new[] { -1.0f, 1.0f }) p.Name(new Vector3(s * 8.6f, 4.4f, 4.0f), new Vector3(s, 0.0f, 0.0f), 22.0f, 4.2f);
                p.Name(new Vector3(0.0f, 6.5f, 17.1f), Vector3.Back, 15.0f, 3.4f);
                Vector3 root = new Vector3(0.0f, 3.0f, -9.0f), tip = new Vector3(0.0f, 46.0f, -76.0f), mast = new Vector3(0.0f, 33.0f, -6.0f);
                p.Truss(root, tip, 5.0f, 0.55f, Rust, 0.5f);
                p.Truss(new Vector3(0.0f, 13.0f, 2.0f), mast, 3.0f, 0.45f, Rust);
                foreach (float s in new[] { -1.4f, 1.4f }) { p.Beam(mast + Vector3.Right * s, tip + Vector3.Right * s, 0.22f, Dark); p.Beam(mast + Vector3.Right * s, new Vector3(s, 14.0f, 16.0f), 0.22f, Dark); }
                p.Lamp(tip + Vector3.Up, new Vector3(1.4f, 1.4f, 1.4f), Red);
                Vector3 bucket = new Vector3(0.0f, 22.0f, -70.0f);
                foreach (float s in new[] { -2.0f, 2.0f }) { p.Beam(tip, bucket + new Vector3(s, 4.0f, 0.0f), 0.2f, Dark); p.Beam(root + Vector3.Up * 2.0f, bucket + new Vector3(s, 0.0f, 3.5f), 0.2f, Dark); }
                p.Box(bucket, new Vector3(7.0f, 5.0f, 6.0f), Rust);
                for (int n = -2; n <= 2; n++) p.Box(bucket + new Vector3(n * 1.4f, -2.2f, 3.9f), new Vector3(0.7f, 0.6f, 2.0f), Steel);
            }, t => new Transform3D(new Basis(Vector3.Up, side * 1.15f + 0.30f * Mathf.Sin(t * 0.16f)), turn));
            rig.Block(new Vector3(x, g + 11.0f, 0.0f), new Vector3(24.0f, 13.0f, 26.0f));
        }

        /// <summary>A mining truck so large that the road runs between its wheels.</summary>
        private void Truck(ScrapRig rig, float half)
        {
            float x = half + 4.6f;
            foreach (float z in new[] { -13.0f, 9.0f, 15.5f })
            {
                foreach (float s in new[] { -1.0f, 1.0f })
                {
                    if (z == 15.5f) continue;
                    rig.Wheel(new Vector3(s * (x - 3.6f), 5.2f, z), new Vector3(s * (x + 3.6f), 5.2f, z), 7.0f, Tyre, Body, 20, 0.28f, true);
                    rig.Beam(new Vector3(s * x, 5.2f, z), new Vector3(s * x, 13.0f, z), 2.0f, Dark);
                }
            }

            foreach (float s in new[] { -1.0f, 1.0f }) Take(rig, s * x, 0.0f, 24.0f);
            float wide = 2.0f * x + 4.0f;
            rig.Box(new Vector3(0.0f, 13.4f, -1.0f), new Vector3(wide - 6.0f, 2.2f, 40.0f), Dark);
            rig.Box(new Vector3(0.0f, 16.0f, -17.5f), new Vector3(wide, 4.0f, 9.0f), Body);
            for (int n = -5; n <= 5; n++) rig.Box(new Vector3(n * wide * 0.055f, 15.8f, -22.1f), new Vector3(wide * 0.028f, 3.0f, 0.3f), Dark);
            foreach (float s in new[] { -0.42f, -0.34f, 0.34f, 0.42f }) rig.Lamp(new Vector3(s * wide, 16.0f, -22.15f), new Vector3(1.4f, 1.4f, 0.3f), White);
            rig.Box(new Vector3(-wide * 0.3f, 21.0f, -16.0f), new Vector3(9.0f, 6.0f, 7.0f), Body);
            rig.Lamp(new Vector3(-wide * 0.3f, 21.8f, -19.55f), new Vector3(8.0f, 2.6f, 0.1f), Window);
            // The bed, sloping up to the back, heaped with scrap.
            Vector3 P(float px, float py, float pz) => rig.At * new Vector3(px, py, pz);
            float h = wide * 0.5f;
            foreach (float s in new[] { -1.0f, 1.0f }) CoastKit.Quad(rig.Steel, P(s * h, 15.0f, -10.0f), P(s * h, 26.0f, -12.0f), P(s * h, 25.0f, 24.0f), P(s * h, 18.5f, 22.0f), Body);
            CoastKit.Quad(rig.Steel, P(-h, 15.0f, -10.0f), P(h, 15.0f, -10.0f), P(h, 18.5f, 22.0f), P(-h, 18.5f, 22.0f), Rust);
            CoastKit.Quad(rig.Steel, P(-h, 15.0f, -10.0f), P(-h, 26.0f, -12.0f), P(h, 26.0f, -12.0f), P(h, 15.0f, -10.0f), Body);
            rig.Box(new Vector3(0.0f, 26.2f, -16.0f), new Vector3(wide, 0.6f, 9.0f), Body);
            foreach (float s in new[] { -1.0f, 1.0f }) rig.Name(new Vector3(s * (h + 0.1f), 21.4f, 4.0f), new Vector3(s, 0.0f, 0.0f), 22.0f, 4.0f);
            rig.Name(new Vector3(0.0f, 13.4f, 19.1f), Vector3.Back, 16.0f, 2.8f);
            for (int n = 0; n < 40; n++)
            {
                float a = Hash(n, 1), b = Hash(n, 2), c = Hash(n, 3);
                rig.Box(new Vector3((a - 0.5f) * wide * 0.86f, 22.0f + 5.0f * c * (1.0f - Mathf.Abs(a - 0.5f) * 1.6f), -8.0f + b * 28.0f), new Vector3(3.0f + 2.0f * c, 2.2f, 4.0f), n % 3 == 0 ? Teal : (n % 3 == 1 ? Rust : Steel));
            }
        }

        /// <summary>A bucket-wheel excavator: it stands on one side of the road and digs on the other, with its arm across.</summary>
        private void Excavator(ScrapRig rig, float half, float x, int side)
        {
            float g = Ground(rig, x, 0.0f), far = -side * (half + 13.0f), up = Mathf.Max(g + 13.0f, 13.0f);
            Take(rig, x, 0.0f, 24.0f);
            Take(rig, far, 0.0f, 14.0f);
            foreach (float z in new[] { -9.0f, 9.0f })
            {
                rig.Box(new Vector3(x, g + 1.5f, z), new Vector3(22.0f, 4.4f, 6.0f), Dark, true);
                for (int n = 0; n < 5; n++) rig.Wheel(new Vector3(x - 8.0f + n * 4.0f, g + 1.6f, z - 3.1f), new Vector3(x - 8.0f + n * 4.0f, g + 1.6f, z + 3.1f), 1.5f, Steel, Rust, 10);
            }

            rig.Box(new Vector3(x, g + 7.0f, 0.0f), new Vector3(14.0f, 7.0f, 18.0f), Body, true);
            rig.Box(new Vector3(x + side * 3.0f, g + 13.5f, 0.0f), new Vector3(12.0f, 6.0f, 13.0f), Rust);
            rig.Name(new Vector3(x, g + 7.0f, 9.1f), Vector3.Back, 13.0f, 2.8f);
            rig.Name(new Vector3(x - side * 7.1f, g + 5.2f, 0.0f), new Vector3(-side, 0.0f, 0.0f), 16.0f, 2.8f);
            for (int n = 0; n < 4; n++) rig.Lamp(new Vector3(x - side * 7.06f, g + 8.0f, -6.0f + n * 4.0f), new Vector3(0.1f, 1.6f, 2.4f), Window);
            Vector3 neck = new Vector3(x - side * 4.0f, up, 0.0f), wheel = new Vector3(far, 9.5f, 0.0f), mast = new Vector3(x + side * 2.0f, up + 21.0f, 0.0f), over = new Vector3(far + side * 7.0f, 14.5f, 0.0f);
            rig.Truss(neck, over, 4.0f, 0.5f, Body);
            rig.Beam(over, wheel, 1.6f, Body);
            rig.Truss(new Vector3(x, g + 14.0f, 0.0f), mast, 3.0f, 0.45f, Rust);
            foreach (float z in new[] { -1.6f, 1.6f }) { rig.Beam(mast + Vector3.Back * z, over + Vector3.Back * z, 0.25f, Dark); rig.Beam(mast + Vector3.Back * z, new Vector3(x + side * 20.0f, g + 16.0f, z), 0.25f, Dark); }
            rig.Box(new Vector3(x + side * 20.0f, g + 14.5f, 0.0f), new Vector3(8.0f, 5.0f, 9.0f), Steel);
            rig.Truss(new Vector3(x + side * 6.0f, g + 14.0f, 0.0f), new Vector3(x + side * 18.0f, g + 14.0f, 0.0f), 3.0f, 0.45f, Rust);
            rig.Lamp(mast + Vector3.Up, new Vector3(1.2f, 1.2f, 1.2f), Red);
            Moving(rig, "BucketWheel", p =>
            {
                p.Wheel(new Vector3(-0.9f, 0.0f, 0.0f), new Vector3(0.9f, 0.0f, 0.0f), 7.2f, Rust, Body, 20);
                for (int n = 0; n < 10; n++)
                {
                    var turn = new Transform3D(new Basis(Vector3.Right, Mathf.Tau * n / 10.0f), Vector3.Zero);
                    SnowScenery.AddBox(p.Steel, turn * CoastKit.Box(new Vector3(0.0f, 8.0f, 0.0f), new Vector3(3.0f, 2.2f, 2.4f)), n % 2 == 0 ? Body : Steel);
                    for (int k = -1; k <= 1; k++) SnowScenery.AddBox(p.Steel, turn * CoastKit.Box(new Vector3(k * 1.0f, 9.3f, 1.1f), new Vector3(0.4f, 1.2f, 0.5f)), Dark);
                }
            }, t => new Transform3D(new Basis(Vector3.Right, t * 0.45f), wheel));
            rig.Block(new Vector3(far, 8.0f, 0.0f), new Vector3(3.2f, 22.0f, 17.0f));
        }

        /// <summary>A travelling crane over the road: a magnet carries a crushed car across and back.</summary>
        private void Crane(ScrapRig rig, float half, TrackMachine m)
        {
            float near = half + 9.0f, wide = Mathf.Max(half + m.Out, near), top = 24.0f; // `out` moves the legs on its side further away, to stand over a short cut too
            float Leg(float s) => s * m.Side > 0.0f ? wide : near;
            float x;
            foreach (float s in new[] { -1.0f, 1.0f })
            {
                x = Leg(s);
                foreach (float z in new[] { -7.0f, 7.0f })
                {
                    float g = Ground(rig, s * x, z);
                    rig.Beam(new Vector3(s * (x + 2.0f), g - 1.0f, z), new Vector3(s * x, top, z * 0.45f), 1.3f, Body);
                    rig.Block(new Vector3(s * (x + 1.6f), g + 4.0f, z), new Vector3(1.9f, 14.0f, 1.9f));
                }

                float low = Ground(rig, s * x, 0.0f);
                rig.Box(new Vector3(s * (x + 2.0f), low + 1.3f, 0.0f), new Vector3(2.4f, 2.6f, 17.0f), Dark, true);
                Take(rig, s * x, 0.0f, 13.0f);
            }

            foreach (float z in new[] { -3.0f, 3.0f }) rig.Truss(new Vector3(-Leg(-1.0f) - 9.0f, top + 1.0f, z), new Vector3(Leg(1.0f) + 9.0f, top + 1.0f, z), 2.6f, 0.4f, Body);
            rig.Name(new Vector3(0.0f, top + 1.0f, 4.6f), Vector3.Back, 18.0f, 3.0f);
            foreach (float s in new[] { -1.0f, 1.0f }) rig.Lamp(new Vector3(s * (Leg(s) + 9.0f), top + 3.0f, 0.0f), new Vector3(1.0f, 1.0f, 1.0f), Red);
            x = near;
            rig.Box(new Vector3(x - 4.0f, top - 2.2f, 5.2f), new Vector3(4.0f, 3.6f, 3.6f), Teal);
            rig.Lamp(new Vector3(x - 4.0f, top - 2.0f, 7.05f), new Vector3(3.4f, 2.0f, 0.1f), Window);
            Moving(rig, "Magnet", p =>
            {
                p.Box(new Vector3(0.0f, 1.0f, 0.0f), new Vector3(5.0f, 1.8f, 7.6f), Dark);
                foreach (float s in new[] { -1.0f, 1.0f }) p.Beam(new Vector3(s, 0.0f, 0.0f), new Vector3(s, -9.0f, 0.0f), 0.2f, Dark);
                p.Wheel(new Vector3(0.0f, -9.0f, 0.0f), new Vector3(0.0f, -10.2f, 0.0f), 2.6f, Steel, Rust, 16);
                p.Box(new Vector3(0.2f, -11.3f, 0.0f), new Vector3(2.4f, 2.0f, 5.2f), Teal);
                p.Box(new Vector3(0.0f, -12.2f, 0.4f), new Vector3(2.7f, 0.9f, 4.6f), Rust);
            }, t => new Transform3D(new Basis(Vector3.Up, 0.5f * Mathf.Sin(t * 0.3f)), new Vector3((x + 3.0f) * Mathf.Sin(t * 0.21f), top - 1.0f, 0.0f)));
        }

        /// <summary>A bulldozer working up and down beside the road, with a heap of scrap before its blade. The one machine that moves within reach.</summary>
        private void Dozer(TrackPath road, int i, TrackMachine m, Transform3D at)
        {
            float x = m.Side * (road.HalfWidth(i) + m.Out);
            const float reach = 13.0f;
            for (float z = -reach - 8.0f; z <= reach + 8.0f; z += 7.0f) { Vector3 p = at * new Vector3(x, 0.0f, z); Taken.Add((new Vector2(p.X, p.Z), 9.0f)); }
            var rig = new ScrapRig();
            foreach (float s in new[] { -3.0f, 3.0f })
            {
                rig.Box(new Vector3(s, 1.5f, 0.6f), new Vector3(1.9f, 2.6f, 10.0f), Tyre);
                for (int n = 0; n < 4; n++) rig.Wheel(new Vector3(s - 1.05f, 1.4f, -3.0f + n * 2.4f), new Vector3(s + 1.05f, 1.4f, -3.0f + n * 2.4f), 0.9f, Body, Dark, 10);
                rig.Beam(new Vector3(s * 0.95f, 1.4f, -1.0f), new Vector3(s * 0.95f, 1.2f, -6.6f), 0.6f, Body);
            }

            rig.Box(new Vector3(0.0f, 3.4f, -1.4f), new Vector3(4.2f, 2.8f, 6.4f), Body);
            rig.Box(new Vector3(0.0f, 5.6f, 2.6f), new Vector3(4.4f, 3.6f, 3.6f), Body);
            foreach (float s in new[] { -1.0f, 1.0f }) rig.Name(new Vector3(s * 2.15f, 3.7f, -1.6f), new Vector3(s, 0.0f, 0.0f), 5.8f, 1.15f);
            rig.Name(new Vector3(0.0f, 5.2f, 4.45f), Vector3.Back, 4.2f, 0.95f);
            rig.Lamp(new Vector3(0.0f, 6.0f, 0.75f), new Vector3(3.8f, 1.8f, 0.1f), Window);
            rig.Beam(new Vector3(1.4f, 4.6f, -2.8f), new Vector3(1.4f, 7.4f, -2.8f), 0.4f, Dark);
            rig.Lamp(new Vector3(0.0f, 7.7f, 2.6f), new Vector3(0.8f, 0.7f, 0.8f), Hot);
            rig.Box(new Vector3(0.0f, 2.0f, -7.0f), new Vector3(9.6f, 4.4f, 0.7f), Steel);
            for (int n = 0; n < 16; n++)
            {
                float a = Hash(n, 5), b = Hash(n, 6), c = Hash(n, 7);
                rig.Box(new Vector3((a - 0.5f) * 8.6f, 0.6f + c * 2.0f * (1.0f - b), -8.2f - b * 3.6f), new Vector3(1.6f + c, 1.3f, 1.8f), n % 3 == 0 ? Teal : Rust);
            }

            var body = new AnimatableBody3D { Name = "Dozer", CollisionLayer = TrackBuilder.WallLayer, CollisionMask = 0, SyncToPhysics = false, PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.05f } };
            rig.Show(body, "Bulldozer", _paint, _lit);
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(8.2f, 8.0f, 11.0f) }, Position = new Vector3(0.0f, 2.5f, 0.6f) });
            body.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = new[] { new Vector3(-4.8f, -2.0f, -5.0f), new Vector3(4.8f, -2.0f, -5.0f), new Vector3(-4.8f, 4.2f, -5.0f), new Vector3(4.8f, 4.2f, -5.0f), new Vector3(-3.6f, -2.0f, -12.0f), new Vector3(3.6f, -2.0f, -12.0f), new Vector3(-3.0f, 2.0f, -10.5f), new Vector3(3.0f, 2.0f, -10.5f) } } });
            _motion.AddChild(body);
            _motion.Move(body, t =>
            {
                float z = reach * Mathf.Sin(t * 0.22f);
                float High(float dz) { Vector3 p = at * new Vector3(x, 0.0f, z + dz); return _land.Height(p) - at.Origin.Y; }
                float front = High(-4.0f), back = High(4.0f);
                return at * new Transform3D(new Basis(Vector3.Right, Mathf.Atan2(front - back, 8.0f)), new Vector3(x, (front + back) * 0.5f, z));
            });
        }

        // ---- Along and round the road ------------------------------------------------

        /// <summary>A conveyor on legs that runs beside the road, loaded with scrap on its way up.</summary>
        private void Conveyor(ScrapRig rig, TrackPath road, TrackMachine m)
        {
            rig.At = Transform3D.Identity;
            var line = new List<Vector3>();
            for (int i = m.From; i <= m.To; i += 4)
            {
                Vector3 p = CoastKit.Beside(road, i, 0.0f, 0.0f) + CoastKit.Flat(road.Rights[road.Wrap(i)]) * m.Side * (road.HalfWidth(i) + m.Out);
                line.Add(p + Vector3.Up * Mathf.Lerp(7.0f, 12.0f, (i - m.From) / (float)Mathf.Max(m.To - m.From, 1)));
            }

            for (int k = 0; k + 1 < line.Count; k++)
            {
                rig.Truss(line[k], line[k + 1], 2.6f, 0.28f, Teal);
                Vector3 across = (line[k + 1] - line[k]).Cross(Vector3.Up).Normalized() * 1.7f, up = Vector3.Up * 1.45f;
                CoastKit.Quad(rig.Steel, line[k] - across + up, line[k] + across + up, line[k + 1] + across + up, line[k + 1] - across + up, Tyre);
                if (k % 3 != 1) continue;
                foreach (float s in new[] { -1.0f, 1.0f })
                {
                    Vector3 top = line[k] + across * s, foot = line[k] + across * s * 1.8f;
                    foot.Y = _land.Height(foot) - 1.0f;
                    rig.Beam(foot, top, 0.7f, Rust);
                }

                Vector3 middle = line[k];
                float g = _land.Height(middle);
                rig.Block(new Vector3(middle.X, g + 2.0f, middle.Z), new Vector3(5.0f, 9.0f, 5.0f));
                rig.Box(new Vector3(middle.X, g + 0.5f, middle.Z), new Vector3(5.0f, 2.2f, 5.0f), Dark);
                Taken.Add((new Vector2(middle.X, middle.Z), 7.0f));
            }

            float length = 0.0f;
            for (int k = 0; k + 1 < line.Count; k++) length += line[k].DistanceTo(line[k + 1]);
            const float apart = 7.0f, speed = 5.0f;
            int many = Mathf.FloorToInt(length / apart);
            for (int n = 0; n < many; n++)
            {
                int which = n;
                Moving(new ScrapRig(), "Load", p =>
                {
                    float a = Hash(which, 11), b = Hash(which, 12);
                    p.Box(new Vector3(0.0f, 0.8f, 0.0f), new Vector3(1.8f + a, 1.2f + b, 2.4f + b), which % 3 == 0 ? Teal : (which % 3 == 1 ? Rust : Steel));
                }, t =>
                {
                    float s = Mathf.PosMod(which * apart + t * speed, many * apart);
                    int k = 0;
                    while (k + 2 < line.Count && s > line[k].DistanceTo(line[k + 1]))
                    {
                        s -= line[k].DistanceTo(line[k + 1]);
                        k++;
                    }

                    return new Transform3D(new Basis(Vector3.Up, Hash(which, 13) * 3.0f), line[k].MoveToward(line[k + 1], s) + Vector3.Up * 1.5f);
                });
            }
        }

        /// <summary>A shredder hall round the road: two long toothed rollers turn against each other overhead, and sparks fall down the walls.</summary>
        private void Crusher(ScrapRig rig, TrackPath road, TrackMachine m)
        {
            const float high = 19.0f;
            Hall(rig, road, m, high, Steel, Teal);
            rig.At = Upright(road, m.From);
            rig.Name(new Vector3(0.0f, high - 2.4f, 2.6f), Vector3.Back, 17.0f, 3.0f);
            int mid = (m.From + m.To) / 2;
            float reach = (m.To - m.From) * TrackPath.Step * 0.36f;
            rig.At = Upright(road, mid);
            for (int s = -1; s <= 1; s += 2)
            {
                int way = s;
                Moving(rig, "Roller", p => p.Wheel(new Vector3(0.0f, 0.0f, -reach), new Vector3(0.0f, 0.0f, reach), 2.9f, Rust, Body, 16, 0.9f), t => new Transform3D(new Basis(Vector3.Back, way * t * 0.9f), new Vector3(way * 3.9f, 14.6f, 0.0f)));
                for (int n = -1; n <= 1; n += 2) Sparks(rig.At * new Vector3(way * (road.HalfWidth(mid) - 1.0f), 13.0f, n * reach * 0.6f), Vector3.Down);
            }
        }

        /// <summary>Walls and a roof round a stretch of road, on ribs, with a striped mouth at each end.</summary>
        private void Hall(ScrapRig rig, TrackPath road, TrackMachine m, float high, Color wall, Color rib)
        {
            rig.At = Transform3D.Identity;
            for (int i = m.From; i < m.To; i++)
            {
                Vector3 P(int k, float side, float out_, float up) => road.Point(k) + CoastKit.Flat(road.Rights[road.Wrap(k)]) * side * (road.HalfWidth(k) + out_) + Vector3.Up * up;
                float shade = 0.8f + 0.3f * Hash(i / 3, 21);
                Color sheet = wall * new Color(shade, shade, shade);
                foreach (float s in new[] { -1.0f, 1.0f })
                {
                    CoastKit.Quad(rig.Steel, P(i, s, 0.1f, -2.0f), P(i, s, 0.1f, 2.2f), P(i + 1, s, 0.1f, 2.2f), P(i + 1, s, 0.1f, -2.0f), (i / 3) % 2 == 0 ? Body : Dark);
                    CoastKit.Quad(rig.Steel, P(i, s, 0.15f, 2.2f), P(i, s, 0.15f, high), P(i + 1, s, 0.15f, high), P(i + 1, s, 0.15f, 2.2f), i % 12 is 5 or 6 ? Rust : sheet);
                    CoastKit.Quad(rig.Steel, P(i, s, 1.6f, -6.0f), P(i, s, 1.6f, high + 1.0f), P(i + 1, s, 1.6f, high + 1.0f), P(i + 1, s, 1.6f, -6.0f), sheet);
                    SnowScenery.AddFace(rig.Solid, P(i, s, 1.6f, -6.0f), P(i, s, 1.6f, high), P(i + 1, s, 1.6f, high), P(i + 1, s, 1.6f, -6.0f));
                    if (i % 6 == 0)
                    {
                        rig.Beam(P(i, s, -0.05f, 2.0f), P(i, s, -0.05f, high), 0.55f, rib);
                        CoastKit.Quad(rig.Glow, P(i + 1, s, 0.05f, 5.2f), P(i + 1, s, 0.05f, 5.7f), P(i + 4, s, 0.05f, 5.7f), P(i + 4, s, 0.05f, 5.2f), Window);
                    }
                }

                CoastKit.Quad(rig.Steel, P(i, -1.0f, 1.6f, high), P(i, 1.0f, 1.6f, high), P(i + 1, 1.0f, 1.6f, high), P(i + 1, -1.0f, 1.6f, high), Dark);
                CoastKit.Quad(rig.Steel, P(i, -1.0f, 1.6f, high + 1.0f), P(i, 0.0f, 0.0f - road.HalfWidth(i), high + 4.0f), P(i + 1, 0.0f, 0.0f - road.HalfWidth(i + 1), high + 4.0f), P(i + 1, -1.0f, 1.6f, high + 1.0f), sheet);
                CoastKit.Quad(rig.Steel, P(i, 1.0f, 1.6f, high + 1.0f), P(i, 0.0f, 0.0f, high + 4.0f), P(i + 1, 0.0f, 0.0f, high + 4.0f), P(i + 1, 1.0f, 1.6f, high + 1.0f), sheet);
                if (i % 6 == 0) rig.Beam(P(i, -1.0f, 0.0f, high - 0.6f), P(i, 1.0f, 0.0f, high - 0.6f), 0.7f, rib);
                if (i % 5 == 0) Taken.Add((new Vector2(road.Point(i).X, road.Point(i).Z), road.HalfWidth(i) + 7.0f));
            }

            foreach (int end in new[] { m.From, m.To })
            {
                rig.At = Upright(road, end);
                float h = road.HalfWidth(end), out_ = end == m.From ? 0.6f : -0.6f;
                for (int n = 0; n < 9; n++)
                {
                    float y = n * 2.0f + 1.0f;
                    foreach (float s in new[] { -1.0f, 1.0f }) rig.Lamp(new Vector3(s * (h + 1.1f), y, out_), new Vector3(1.9f, 2.0f, 0.5f), n % 2 == 0 ? Body : Dark);
                }

                rig.Box(new Vector3(0.0f, high + 1.0f, out_), new Vector3(h * 2.0f + 6.0f, 4.0f, 1.0f), Rust);
            }

            rig.At = Transform3D.Identity;
        }

        /// <summary>A rotary kiln: a steel drum the road runs through, its ribbed lining turning slowly round you.</summary>
        private void Drum(ScrapRig rig, TrackPath road, TrackMachine m)
        {
            rig.At = Transform3D.Identity;
            const int round = 28;
            const float middle = 4.2f;
            float half = 0.0f;
            for (int i = m.From; i <= m.To; i++) half = Mathf.Max(half, road.HalfWidth(i));
            float radius = Mathf.Sqrt((half + 0.7f) * (half + 0.7f) + middle * middle);
            Vector3 On(int i, float turn, float r)
            {
                return road.Point(i) + Vector3.Up * middle + (CoastKit.Flat(road.Rights[road.Wrap(i)]) * Mathf.Cos(turn) + Vector3.Up * Mathf.Sin(turn)) * r;
            }

            for (int i = m.From; i < m.To; i++)
            {
                for (int k = 0; k < round; k++)
                {
                    float a = Mathf.Tau * k / round, b = Mathf.Tau * (k + 1) / round, shade = 0.75f + 0.4f * Hash(i / 6, k / 4);
                    CoastKit.Quad(rig.Steel, On(i, a, radius + 1.1f), On(i, b, radius + 1.1f), On(i + 1, b, radius + 1.1f), On(i + 1, a, radius + 1.1f), Rust * new Color(shade, shade, shade));
                    if (i % 14 is 3 or 4) CoastKit.Quad(rig.Steel, On(i, a, radius + 2.2f), On(i, b, radius + 2.2f), On(i + 1, b, radius + 2.2f), On(i + 1, a, radius + 2.2f), Steel);
                    if (i == m.From || i == m.To - 1)
                    {
                        int e = i == m.From ? i : i + 1;
                        CoastKit.Quad(rig.Glow, On(e, a, radius - 0.2f), On(e, b, radius - 0.2f), On(e, b, radius + 2.2f), On(e, a, radius + 2.2f), k % 2 == 0 ? new Color(1.0f, 0.55f, 0.08f) : Dark);
                    }
                }

                foreach (float s in new[] { -1.0f, 1.0f })
                {
                    // Solid outside too, so nothing gets in under the drum.
                    Vector3 a = road.Point(i) + CoastKit.Flat(road.Rights[road.Wrap(i)]) * s * (radius + 1.2f), b = road.Point(i + 1) + CoastKit.Flat(road.Rights[road.Wrap(i + 1)]) * s * (radius + 1.2f);
                    SnowScenery.AddFace(rig.Solid, a + Vector3.Down * 6.0f, a + Vector3.Up * 14.0f, b + Vector3.Up * 14.0f, b + Vector3.Down * 6.0f);
                }

                if (i % 5 == 0) Taken.Add((new Vector2(road.Point(i).X, road.Point(i).Z), radius + 6.0f));
            }

            // The lining: rings of ribs a little inside the shell, each turning on the drum's middle line.
            for (int i = m.From; i < m.To; i += 4)
            {
                int at = i;
                Transform3D stand = Upright(road, at + 2);
                float deep = 4.0f * TrackPath.Step + 0.1f;
                Moving(new ScrapRig { At = stand.TranslatedLocal(Vector3.Up * middle) }, "Lining", p =>
                {
                    for (int k = 0; k < round; k++)
                    {
                        float a = Mathf.Tau * k / round, b = Mathf.Tau * (k + 1) / round, r = radius + 0.9f;
                        Vector3 A = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.0f) * r, B = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0.0f) * r, z = Vector3.Back * deep * 0.5f;
                        bool ember = (k + at / 4 * 3) % 7 == 0;
                        CoastKit.Quad(ember ? p.Glow : p.Steel, A - z, B - z, B + z, A + z, ember ? new Color(0.85f, 0.26f, 0.05f) : (k % 2 == 0 ? Rust : Steel * new Color(0.7f, 0.7f, 0.7f)));
                        if (k % 4 == 0) p.Beam(A * 0.97f - z, A * 0.97f + z, 0.5f, Dark);
                    }
                }, t => new Transform3D(new Basis(Vector3.Back, t * 0.35f), Vector3.Zero));
            }
        }

        /// <summary>A furnace hall, open at the top: glowing ovens on both sides, and a channel of melted steel along each wall.</summary>
        private void Furnace(ScrapRig rig, TrackPath road, TrackMachine m)
        {
            rig.At = Transform3D.Identity;
            for (int i = m.From; i < m.To; i++)
            {
                Vector3 P(int k, float side, float out_, float up) => road.Point(k) + CoastKit.Flat(road.Rights[road.Wrap(k)]) * side * (road.HalfWidth(k) + out_) + Vector3.Up * up;
                int bay = (i - m.From) % 14;
                foreach (float s in new[] { -1.0f, 1.0f })
                {
                    CoastKit.Quad(rig.Steel, P(i, s, 0.0f, -1.5f), P(i, s, 0.0f, 1.1f), P(i + 1, s, 0.0f, 1.1f), P(i + 1, s, 0.0f, -1.5f), Dark);
                    CoastKit.Quad(rig.Steel, P(i, s, 0.0f, 1.1f), P(i, s, 0.7f, 1.1f), P(i + 1, s, 0.7f, 1.1f), P(i + 1, s, 0.0f, 1.1f), Steel);
                    CoastKit.Quad(rig.Glow, P(i, s, 0.7f, 0.6f), P(i, s, 3.2f, 0.6f), P(i + 1, s, 3.2f, 0.6f), P(i + 1, s, 0.7f, 0.6f), Hot);
                    CoastKit.Quad(rig.Steel, P(i, s, 3.2f, -3.0f), P(i, s, 3.2f, 15.0f), P(i + 1, s, 3.2f, 15.0f), P(i + 1, s, 3.2f, -3.0f), bay is > 3 and < 10 ? Rust : Dark);
                    CoastKit.Quad(rig.Steel, P(i, s, 9.0f, -8.0f), P(i, s, 9.0f, 15.0f), P(i + 1, s, 9.0f, 15.0f), P(i + 1, s, 9.0f, -8.0f), Rust);
                    CoastKit.Quad(rig.Steel, P(i, s, 3.2f, 15.0f), P(i, s, 9.0f, 15.0f), P(i + 1, s, 9.0f, 15.0f), P(i + 1, s, 3.2f, 15.0f), Dark);
                    SnowScenery.AddFace(rig.Solid, P(i, s, 9.0f, -8.0f), P(i, s, 9.0f, 15.0f), P(i + 1, s, 9.0f, 15.0f), P(i + 1, s, 9.0f, -8.0f));
                    if (bay is >= 4 and < 10) CoastKit.Quad(rig.Glow, P(i, s, 3.1f, 2.6f), P(i, s, 3.1f, bay is 4 or 9 ? 6.0f : 7.6f), P(i + 1, s, 3.1f, bay is 4 or 9 ? 6.0f : 7.6f), P(i + 1, s, 3.1f, 2.6f), bay is 6 or 7 ? new Color(1.0f, 0.74f, 0.28f) : Hot);
                    if (bay == 0) rig.Beam(P(i, s, 1.9f, -1.0f), P(i, s, 1.9f, 21.0f), 1.0f, Teal);
                    if (bay == 7 && i % 2 == 0) Sparks(P(i, s, 2.0f, 1.0f), Vector3.Up);
                }

                if (bay == 0) rig.Truss(P(i, -1.0f, 1.9f, 20.0f), P(i, 1.0f, 1.9f, 20.0f), 1.8f, 0.35f, Teal);
                if (i % 5 == 0) Taken.Add((new Vector2(road.Point(i).X, road.Point(i).Z), road.HalfWidth(i) + 14.0f));
            }

            foreach (int end in new[] { m.From, m.To })
            {
                // Closes the ends of both walls, at a slant.
                foreach (float s in new[] { -1.0f, 1.0f })
                {
                    Vector3 right = CoastKit.Flat(road.Rights[road.Wrap(end)]) * s, back = CoastKit.Flat(road.Tangents[road.Wrap(end)]) * (end == m.From ? -1.0f : 1.0f), a = road.Point(end) + right * road.HalfWidth(end), b = road.Point(end) + right * (road.HalfWidth(end) + 9.0f);
                    Vector3 tip = a + back * 0.5f, side = b;
                    CoastKit.Quad(rig.Steel, tip + Vector3.Down * 3.0f, tip + Vector3.Up * 2.0f, side + Vector3.Up * 15.0f, side + Vector3.Down * 8.0f, Body);
                    SnowScenery.AddFace(rig.Solid, tip + Vector3.Down * 3.0f, tip + Vector3.Up * 3.0f, side + Vector3.Up * 15.0f, side + Vector3.Down * 8.0f);
                }
            }

            // A ladle that travels up and down over the road, full to the brim.
            int mid = (m.From + m.To) / 2;
            float reach = (m.To - m.From) * TrackPath.Step * 0.35f;
            rig.At = Upright(road, mid);
            Moving(rig, "Ladle", p =>
            {
                p.Box(new Vector3(0.0f, 3.6f, 0.0f), new Vector3(16.0f, 1.0f, 3.0f), Body);
                foreach (float s in new[] { -3.4f, 3.4f }) p.Beam(new Vector3(s, 3.4f, 0.0f), new Vector3(s, -1.0f, 0.0f), 0.5f, Dark);
                p.Wheel(new Vector3(0.0f, -3.4f, 0.0f), new Vector3(0.0f, 0.4f, 0.0f), 3.0f, Dark, Rust, 16);
                p.Lamp(new Vector3(0.0f, 0.5f, 0.0f), new Vector3(3.6f, 0.2f, 3.6f), Hot);
            }, t => new Transform3D(Basis.Identity, new Vector3(0.0f, 14.5f, reach * Mathf.Sin(t * 0.2f))));
            rig.At = Transform3D.Identity;
        }

        private void Sparks(Vector3 at, Vector3 way)
        {
            _city.AddChild(new CpuParticles3D
            {
                Name = "Sparks", Position = at, Amount = 26, Lifetime = 1.1f, Direction = way, Spread = 22.0f, Gravity = new Vector3(0.0f, -16.0f, 0.0f),
                InitialVelocityMin = way.Y > 0.0f ? 8.0f : 2.0f, InitialVelocityMax = way.Y > 0.0f ? 14.0f : 6.0f, VisibilityRangeEnd = 260.0f,
                Mesh = new BoxMesh { Size = new Vector3(0.10f, 0.42f, 0.10f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1.0f, 0.72f, 0.2f) } },
            });
        }

        /// <summary>0 to 1, always the same for the same two numbers.</summary>
        internal static float Hash(int n, int salt) => (float)(((uint)(n * 73856093) ^ (uint)(salt * 19349663)) * 2654435761u % 10007u) / 10006.0f;
    }
}
