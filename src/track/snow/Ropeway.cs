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
        private MultiMesh _carriers;

        /// <summary>From a to b over the land, `tall` metres up and `apart` metres between the two ways.</summary>
        public static Ropeway Build(string name, SnowTerrain land, Vector3 a, Vector3 b, int towers, float tall, float apart, Color arms, Mesh carrier, int carriers, float speed)
        {
            var way = new Ropeway { Name = name, _speed = speed };
            var paint = CoastKit.Begin();
            Vector3 along = CoastKit.Flat(b - a), across = Vector3.Up.Cross(along);
            var top = new Vector3[towers];
            float thick = tall > 15.0f ? 1.1f : 0.6f;
            for (int k = 0; k < towers; k++)
            {
                Vector3 p = a.Lerp(b, k / (float)(towers - 1));
                p.Y = land.Height(p.X, p.Z);
                top[k] = p + Vector3.Up * tall;
                SnowScenery.AddBox(paint, CoastKit.Standing(p + Vector3.Down * 2.0f, along, thick, tall + 2.8f, thick), Steel);
                SnowScenery.AddBox(paint, CoastKit.Standing(top[k], along, apart + 1.0f, thick * 0.65f, thick * 0.8f), arms);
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
                Vector3 p = points[k], q = points[k + 1], up = Vector3.Up * 0.12f;
                CoastKit.Quad(paint, p, p + up, q + up, q, Cable);
                CoastKit.Quad(paint, p - across * 0.06f, p + across * 0.06f, q + across * 0.06f, q - across * 0.06f, Cable);
                way._upTo[k + 1] = way._upTo[k] + p.DistanceTo(q);
            }

            CoastKit.Show(way, "Line", paint, CoastKit.Paint());
            way._carriers = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = carrier, InstanceCount = carriers };
            Aabb box = new Aabb(points[0], Vector3.Zero);
            foreach (Vector3 p in points) box = box.Expand(p);
            way.AddChild(new MultiMeshInstance3D
            {
                Name = "Carriers", Multimesh = way._carriers, MaterialOverride = CoastKit.Paint(), CastShadow = CoastKit.Off,
                CustomAabb = box.Grow(6.0f), PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
            });
            way._Process(0.0);
            return way;
        }

        public override void _Process(double delta)
        {
            float length = _upTo[^1];
            _at = (_at + (float)delta * _speed) % length;
            int count = _carriers.InstanceCount, k = 0;
            float apart = length / count, first = _at % apart;
            for (int c = 0; c < count; c++)
            {
                float d = first + c * apart;
                while (k < _line.Length - 2 && d > _upTo[k + 1]) k++;
                Vector3 to = CoastKit.Flat(_line[k + 1] - _line[k]);
                Vector3 p = _line[k].Lerp(_line[k + 1], (d - _upTo[k]) / Mathf.Max(_upTo[k + 1] - _upTo[k], 0.01f));
                _carriers.SetInstanceTransform(c, new Transform3D(new Basis(Vector3.Up.Cross(to), Vector3.Up, to), p));
            }
        }

        // ---- What hangs on it --------------------------------------------------

        public static Mesh Cabin()
        {
            var s = new Shape();
            s.Bar(new Vector3(0, 0, 0), new Vector3(0, -2.4f, 0), 0.16f, new Color(0.2f, 0.2f, 0.25f));
            s.Box(new Vector3(0, -3.9f, 0), new Vector3(2.2f, 2.6f, 2.8f), new Color(0.90f, 0.20f, 0.12f));
            s.Box(new Vector3(0, -3.5f, 0), new Vector3(2.26f, 1.2f, 2.86f), new Color(0.20f, 0.34f, 0.46f));
            s.Box(new Vector3(0, -2.5f, 0), new Vector3(2.4f, 0.3f, 3.0f), new Color(0.95f, 0.96f, 0.98f));
            return s.Done();
        }

        /// <summary>A chair for three, with two people on it, skis and all.</summary>
        public static Mesh Chair()
        {
            var s = new Shape();
            var dark = new Color(0.16f, 0.17f, 0.21f);
            s.Bar(new Vector3(0, 0, 0), new Vector3(0, -1.9f, -0.35f), 0.10f, dark);
            s.Box(new Vector3(0, -1.9f, -0.35f), new Vector3(2.1f, 0.10f, 0.10f), dark);
            s.Box(new Vector3(0, -2.3f, -0.40f), new Vector3(2.1f, 0.75f, 0.10f), new Color(0.12f, 0.42f, 0.82f));
            s.Box(new Vector3(0, -2.7f, -0.05f), new Vector3(2.1f, 0.10f, 0.70f), new Color(0.12f, 0.42f, 0.82f));
            foreach (var (x, coat) in new[] { (-0.55f, new Color(0.92f, 0.22f, 0.18f)), (0.5f, new Color(1.0f, 0.76f, 0.16f)) })
            {
                s.Box(new Vector3(x, -2.30f, -0.12f), new Vector3(0.50f, 0.72f, 0.36f), coat);
                s.Box(new Vector3(x, -1.80f, -0.10f), new Vector3(0.28f, 0.30f, 0.30f), new Color(0.15f, 0.16f, 0.2f));
                s.Box(new Vector3(x, -2.60f, 0.25f), new Vector3(0.42f, 0.20f, 0.60f), dark);
                s.Box(new Vector3(x, -2.95f, 0.50f), new Vector3(0.36f, 0.75f, 0.20f), dark);
                for (int leg = -1; leg <= 1; leg += 2) s.Box(new Vector3(x + leg * 0.12f, -3.35f, 0.60f), new Vector3(0.09f, 0.05f, 1.7f), coat);
            }

            return s.Done();
        }
    }
}
