using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>A cable up a hillside on towers, with cabins or chairs going round it for ever.</summary>
    public partial class Ropeway : Node3D
    {
        private static readonly Color Steel = new Color(0.55f, 0.60f, 0.66f), Cable = new Color(0.15f, 0.16f, 0.2f);

        private Vector3[] _line;
        private float[] _upTo; // metres along the line at each of its points
        private float _at, _speed;
        private CraftedMovers _carriers;
        private int _count;

        /// <summary>From a to b over the land, `tall` metres up and `apart` metres between the two ways.</summary>
        public static Ropeway Build(string name, SnowTerrain land, Vector3 a, Vector3 b, int towers, float tall, float apart, Color arms, System.Func<bool, Mesh> carrier, int carriers, float speed)
        {
            var way = new Ropeway { Name = name, _speed = speed };
            var s = new SmoothShape();
            Color steel = SmoothShape.Of(Steel, SmoothShape.Metal), cable = SmoothShape.Of(Cable, SmoothShape.Metal), arm = SmoothShape.Of(arms, SmoothShape.Metal);
            Vector3 along = CoastKit.Flat(b - a), across = Vector3.Up.Cross(along);
            var top = new Vector3[towers];
            float thick = tall > 15.0f ? 1.1f : 0.6f;
            for (int k = 0; k < towers; k++)
            {
                Vector3 p = a.Lerp(b, k / (float)(towers - 1));
                p.Y = land.Height(p.X, p.Z);
                top[k] = p + Vector3.Up * tall;
                Tower(s, new Transform3D(new Basis(across, Vector3.Up, along), p), tall, apart, thick, steel, arm);
            }

            const int parts = 6; // between two towers, so the cable hangs
            var points = new List<Vector3>();
            for (int side = -1; side <= 1; side += 2)
            {
                for (int n = 0; n <= (towers - 1) * parts; n++)
                {
                    int m = side < 0 ? n : (towers - 1) * parts - n, k = Mathf.Min(m / parts, towers - 2);
                    float f = m / (float)parts - k;
                    points.Add(top[k].Lerp(top[k + 1], f) + across * side * apart * 0.5f + Vector3.Down * (tall * 0.23f * f * (1.0f - f)));
                }
            }

            points.Add(points[0]);
            way._line = points.ToArray();
            way._upTo = new float[points.Count];
            for (int k = 0; k < points.Count - 1; k++)
            {
                Vector3 p = points[k], q = points[k + 1];
                s.Tube(p, q, 0.055f, 0.055f, 4, cable);
                way._upTo[k + 1] = way._upTo[k] + p.DistanceTo(q);
            }

            way.AddChild(new MeshInstance3D { Name = "Line", Mesh = s.Done(), MaterialOverride = SnowProps.Crafted, CastShadow = CoastKit.Off });
            Aabb box = new Aabb(points[0], Vector3.Zero);
            foreach (Vector3 p in points) box = box.Expand(p);
            way._count = carriers;
            way.AddChild(way._carriers = new CraftedMovers("Carriers", carrier(true), carrier(false), SnowProps.Crafted, carriers, 130.0f, 0.0f, box.Grow(6.0f)));
            way._Process(0.0);
            return way;
        }

        public override void _Process(double delta)
        {
            float length = _upTo[^1];
            _at = (_at + (float)delta * _speed) % length;
            int count = _count, k = 0;
            _carriers.Begin();
            float apart = length / count, first = _at % apart;
            for (int c = 0; c < count; c++)
            {
                float d = first + c * apart;
                while (k < _line.Length - 2 && d > _upTo[k + 1]) k++;
                Vector3 to = CoastKit.Flat(_line[k + 1] - _line[k]);
                Vector3 p = _line[k].Lerp(_line[k + 1], (d - _upTo[k]) / Mathf.Max(_upTo[k + 1] - _upTo[k], 0.01f));
                _carriers.Put(new Transform3D(new Basis(Vector3.Up.Cross(to), Vector3.Up, to), p), Colors.White);
            }

            _carriers.End();
        }

        /// <summary>A round steel tower with a ladder, and an arm across it with a row of wheels under each way of the cable.</summary>
        private static void Tower(SmoothShape s, Transform3D at, float tall, float apart, float thick, Color steel, Color arm)
        {
            s.At = at;
            float r = thick * 0.5f;
            s.Tube(new Vector3(0, -2.0f, 0), new Vector3(0, tall + 0.8f, 0), r * 1.15f, r * 0.75f, 12, steel, true);
            s.Turned(new[] { (r * 2.0f, -2.0f), (r * 2.0f, 0.35f), (r * 1.3f, 0.45f) }, 12, SmoothShape.Of(0.55f, 0.55f, 0.57f, SmoothShape.Plaster));
            s.Box(new Vector3(0, tall + 0.30f, 0), new Vector3(apart + 0.7f, thick * 0.55f, thick * 0.70f), arm, 0.04f);
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * apart * 0.5f;
                s.Bar(new Vector3(side * r, tall - apart * 0.22f, 0), new Vector3(x * 0.8f, tall + 0.2f, 0), thick * 0.25f, thick * 0.3f, arm);
                s.Box(new Vector3(x, tall - 0.06f, 0), new Vector3(0.10f, 0.14f, 2.3f), arm);
                for (int k = 0; k < 6; k++)
                {
                    float z = -1.0f + k * 0.4f;
                    s.Tube(new Vector3(x - 0.06f, tall - 0.16f, z), new Vector3(x + 0.06f, tall - 0.16f, z), 0.15f, 0.15f, 8, SmoothShape.Of(0.12f, 0.12f, 0.14f, SmoothShape.Metal), true);
                }
            }

            for (int side = -1; side <= 1; side += 2) s.Tube(new Vector3(side * 0.18f, 0.8f, r + 0.16f), new Vector3(side * 0.18f, tall + 0.2f, r * 0.8f + 0.16f), 0.02f, 0.02f, 3, steel);
            for (float y = 1.0f; y < tall; y += 0.4f) s.Tube(new Vector3(-0.18f, y, r + 0.16f), new Vector3(0.18f, y, r + 0.16f), 0.015f, 0.015f, 3, steel);
            s.At = Transform3D.Identity;
        }
    }
}
