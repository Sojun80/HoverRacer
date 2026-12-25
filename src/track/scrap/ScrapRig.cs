using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Puts one machine together from boxes, beams and wheels: what it looks like, its lamps, and the plain solid
    /// shapes a car runs into. Everything is given in the machine's own metres: x right of the road, y up, z back along it.
    /// </summary>
    public sealed class ScrapRig
    {
        public readonly SurfaceTool Steel = CoastKit.Begin(), Glow = CoastKit.Begin();
        public readonly List<Vector3> Solid = new List<Vector3>();
        public Transform3D At = Transform3D.Identity;

        public void Box(Vector3 middle, Vector3 size, Color color, bool solid = false)
        {
            SnowScenery.AddBox(Steel, At * CoastKit.Box(middle, size), color);
            if (solid) Block(middle, size);
        }

        public void Lamp(Vector3 middle, Vector3 size, Color color) { SnowScenery.AddBox(Glow, At * CoastKit.Box(middle, size), color); }

        /// <summary>The maker's name on a dark plate, on a flat side that faces `face`. The letters shine a little, to be read at dusk.</summary>
        public void Name(Vector3 middle, Vector3 face, float wide, float high)
        {
            Vector3 right = Vector3.Up.Cross(face);
            BrandMark maker = BrandMark.Drumlok;
            SnowScenery.AddBox(Steel, At * new Transform3D(new Basis(right * wide, Vector3.Up * high, face * 0.12f), middle), maker.Ground);
            maker.Paint(Glow, At * (middle + face * 0.12f), At.Basis * right, At.Basis * Vector3.Up, Mathf.Min(high * 0.72f, wide * 0.9f / maker.Wide), false, maker.Ink * 0.85f);
        }

        public void Beam(Vector3 a, Vector3 b, float thick, Color color) { ScrapScenery.Beam(Steel, At * a, At * b, thick, color); }

        /// <summary>A lattice of four long beams with cross pieces between them, as in a crane's boom.</summary>
        public void Truss(Vector3 a, Vector3 b, float wide, float thick, Color color, float end = 1.0f)
        {
            Vector3 along = (b - a).Normalized(), side = along.Cross(Mathf.Abs(along.Y) > 0.95f ? Vector3.Right : Vector3.Up).Normalized() * wide * 0.5f, up = side.Cross(along).Normalized() * wide * 0.5f;
            var corner = new[] { side + up, up - side, -side - up, side - up };
            int n = Mathf.Max(Mathf.RoundToInt(a.DistanceTo(b) / (wide * 1.6f)), 1);
            for (int c = 0; c < 4; c++)
            {
                Beam(a + corner[c], b + corner[c] * end, thick, color);
                for (int k = 0; k < n; k++)
                {
                    float f = k / (float)n, g = (k + 1) / (float)n;
                    Beam(a.Lerp(b, f) + corner[c] * Mathf.Lerp(1.0f, end, f), a.Lerp(b, g) + corner[(c + 1) % 4] * Mathf.Lerp(1.0f, end, g), thick * 0.55f, color);
                }
            }
        }

        /// <summary>A round drum or wheel from a to b. `teeth` puts ribs on it.</summary>
        public void Wheel(Vector3 a, Vector3 b, float radius, Color color, Color cap, int round = 18, float teeth = 0.0f, bool solid = false)
        {
            Vector3 along = (b - a).Normalized(), u = along.Cross(Mathf.Abs(along.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized(), v = along.Cross(u);
            for (int k = 0; k < round; k++)
            {
                Vector3 R(int n, float r) { float t = Mathf.Tau * n / round; return (u * Mathf.Cos(t) + v * Mathf.Sin(t)) * r; }
                float r0 = radius + (k % 2 == 0 ? teeth : 0.0f);
                Vector3 p = R(k, r0), q = R(k + 1, r0);
                CoastKit.Quad(Steel, At * (a + p), At * (b + p), At * (b + q), At * (a + q), k % 2 == 0 ? color : color * new Color(0.86f, 0.86f, 0.86f));
                foreach (Vector3 end in new[] { a, b })
                {
                    CoastKit.Triangle(Steel, At * end, At * (end + p * 0.55f), At * (end + q * 0.55f), cap, cap, cap);
                    CoastKit.Quad(Steel, At * (end + p * 0.55f), At * (end + p), At * (end + q), At * (end + q * 0.55f), color * new Color(0.8f, 0.8f, 0.8f));
                }

                if (teeth > 0.0f && k % 2 == 0)
                {
                    foreach ((Vector3 edge, int n) in new[] { (p, k), (q, k + 1) }) CoastKit.Quad(Steel, At * (a + R(n, radius)), At * (a + edge), At * (b + edge), At * (b + R(n, radius)), color * new Color(0.6f, 0.6f, 0.6f));
                }

                if (!solid) continue;
                SnowScenery.AddFace(Solid, At * (a + p), At * (b + p), At * (b + q), At * (a + q));
                foreach (Vector3 end in new[] { a, b }) { Solid.Add(At * end); Solid.Add(At * (end + p)); Solid.Add(At * (end + q)); }
            }
        }

        /// <summary>Only solid, not seen: an upright box, reaching down into the ground.</summary>
        public void Block(Vector3 middle, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => At * (middle + new Vector3(x * h.X, y * h.Y, z * h.Z));
            SnowScenery.AddFace(Solid, P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1));
            SnowScenery.AddFace(Solid, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
            SnowScenery.AddFace(Solid, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1));
            SnowScenery.AddFace(Solid, P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1));
            SnowScenery.AddFace(Solid, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
            SnowScenery.AddFace(Solid, P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1));
        }

        public void Show(Node3D parent, string name, Material paint, Material lit)
        {
            CoastKit.Show(parent, name, Steel, paint, true, nameof(ScrapMachines.Place), "src/track/scrap/ScrapMachines.cs");
            CoastKit.Show(parent, name + " lamps", Glow, lit, false, nameof(ScrapMachines.Place), "src/track/scrap/ScrapMachines.cs");
        }
    }

    /// <summary>Moves the working parts of the machines: slowly, and always the same way from the moment the map is ready.</summary>
    public partial class ScrapMotion : Node3D
    {
        private readonly List<(Node3D part, Func<float, Transform3D> pose)> _parts = new List<(Node3D, Func<float, Transform3D>)>();
        private double _time;

        public void Move(Node3D part, Func<float, Transform3D> pose)
        {
            _parts.Add((part, pose));
            part.Transform = pose(0.0f);
        }

        public override void _PhysicsProcess(double delta)
        {
            _time += delta;
            foreach (var (part, pose) in _parts) part.Transform = pose((float)_time);
        }
    }
}
