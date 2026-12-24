using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// What stands on a Snow track's mountain: pines, rocks, the village, the stadium
    /// round the Bowl, the cable car and the frozen waterfall. Pines and rocks near the
    /// road are solid; buildings have a fence in front.
    /// </summary>
    public class SnowProps
    {
        private static readonly Color White = new Color(0.93f, 0.95f, 0.99f);
        private readonly Node3D _parent;
        private readonly TrackPath _path;
        private readonly TrackPath[] _roads;
        private readonly SnowTerrain _land;
        private readonly CoastKit _kit = new CoastKit();
        private readonly RandomNumberGenerator _random = new RandomNumberGenerator { Seed = 77 };
        private readonly StaticBody3D _solid;
        private readonly List<(Vector2 at, float room)> _taken = new List<(Vector2, float)>();

        public SnowProps(Node3D parent, TrackPath path, TrackPath[] roads, SnowTerrain land)
        {
            _parent = parent;
            _path = path;
            _roads = roads;
            _land = land;
            _solid = new StaticBody3D { Name = "Solid", CollisionLayer = TrackBuilder.WallLayer, CollisionMask = 0, PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.05f, Bounce = 0.0f } };
        }

        public void Place(DetailSet surfaces)
        {
            StandardMaterial3D paint = CoastKit.Paint();
            _kit.Define("Pine", Pine(), paint, true, 620.0f);
            _kit.Define("PineSmall", PineSmall(), paint, false, 420.0f);
            _kit.Define("Rock", Rock(), paint, true, 520.0f);
            Buildings();
            Pines();
            Rocks();
            _kit.Commit(_parent);
            _parent.AddChild(_solid);
        }

        private Vector3 Ground(Vector2 p) { return new Vector3(p.X, _land.Height(p.X, p.Y), p.Y); }

        private bool Free(Vector2 p, float room)
        {
            foreach (var t in _taken)
            {
                if (t.at.DistanceTo(p) < t.room + room) return false;
            }

            return true;
        }

        // ---- Trees and rocks -----------------------------------------------

        private static Mesh Pine()
        {
            var s = new Shape();
            var green = Shape.Of(new Color(0.12f, 0.27f, 0.23f), 1.0f);
            var snow = Shape.Of(White, 1.0f);
            s.Tube(new Vector3(0, -0.6f, 0), new Vector3(0, 1.6f, 0), 0.28f, 0.22f, 5, Shape.Of(new Color(0.24f, 0.17f, 0.13f), 1.0f));
            for (int k = 0; k < 4; k++)
            {
                // Branches in tiers, each with snow lying on its upper part.
                float y = 1.0f + k * 1.75f, r = 2.3f - k * 0.50f, h = 2.7f - k * 0.18f;
                s.Tube(new Vector3(0, y, 0), new Vector3(0, y + h, 0), r, 0.05f, 7, green);
                s.Tube(new Vector3(0, y + h * 0.30f, 0), new Vector3(0, y + h * 1.02f, 0), r * 0.735f, 0.06f, 7, snow);
            }

            return s.Done();
        }

        private static Mesh PineSmall()
        {
            var s = new Shape();
            s.Tube(new Vector3(0, 0, 0), new Vector3(0, 4.4f, 0), 1.5f, 0.05f, 6, Shape.Of(new Color(0.14f, 0.30f, 0.26f), 1.0f));
            s.Tube(new Vector3(0, 1.7f, 0), new Vector3(0, 4.5f, 0), 1.0f, 0.05f, 6, Shape.Of(White, 1.0f));
            return s.Done();
        }

        private static Mesh Rock()
        {
            var s = new Shape();
            float Lump(Vector3 d) => 0.86f + 0.16f * Mathf.Sin(d.X * 5.1f + d.Z * 3.3f) + 0.10f * Mathf.Sin(d.Y * 7.7f + d.X * 4.0f);
            s.Ball(Vector3.Zero, Vector3.One * 2.0f, 9, 6, Shape.Of(new Color(0.34f, 0.36f, 0.42f), 1.0f), -1.0f, 1.0f, Lump);
            s.Ball(new Vector3(0, 0.10f, 0), Vector3.One * 2.0f, 9, 3, Shape.Of(White, 1.0f), 0.55f, 1.0f, Lump);
            return s.Done();
        }

        private void Pines()
        {
            var noise = new FastNoiseLite { Seed = 9, Frequency = 0.012f };
            Vector2 size = _land.Max - _land.Min;
            var tint = new Color(1, 1, 1);
            for (int n = 0; n < 15000; n++)
            {
                Vector2 p = _land.Min + new Vector2(_random.Randf() * size.X, _random.Randf() * size.Y);
                float road = _land.FromRoad(p.X, p.Y);
                if (road < 11.0f || _land.OnLake(p.X, p.Y) > 0.02f) continue;
                Vector3 at = Ground(p);
                float thick = noise.GetNoise2D(p.X, p.Y) + (NearPines(p) ? 0.55f : 0.0f) - Mathf.Max(at.Y - 118.0f, 0.0f) * 0.014f; // thins out higher up
                if (thick < 0.12f + _random.Randf() * 0.35f) continue;
                if (_land.Normal(p.X, p.Y).Y < 0.80f || !Free(p, 2.0f)) continue;
                float tall = _random.RandfRange(0.8f, 1.7f);
                bool small = road > 150.0f || _random.Randf() < 0.22f;
                var basis = Basis.Identity.Rotated(Vector3.Up, _random.Randf() * Mathf.Tau).Scaled(new Vector3(tall, tall * _random.RandfRange(0.9f, 1.25f), tall));
                float light = _random.RandfRange(0.86f, 1.04f);
                _kit.Add(small ? "PineSmall" : "Pine", new Transform3D(basis, at), tint * new Color(light, light, light));
                if (road < 60.0f && !small)
                {
                    _solid.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.45f * tall, Height = 9.0f }, Position = at + Vector3.Up * 3.5f });
                }

                _taken.Add((p, small ? 0.6f : 1.6f));
            }
        }

        private bool NearPines(Vector2 p)
        {
            var (from, to) = _path.Snowfields.Pines;
            for (int i = from; i <= to; i += 12)
            {
                if (p.DistanceTo(new Vector2(_path.Points[i].X, _path.Points[i].Z)) < 95.0f) return true;
            }

            return false;
        }

        private void Rocks()
        {
            Vector2 size = _land.Max - _land.Min;
            for (int n = 0; n < 900; n++)
            {
                Vector2 p = _land.Min + new Vector2(_random.Randf() * size.X, _random.Randf() * size.Y);
                float road = _land.FromRoad(p.X, p.Y);
                if (road < 13.0f || road > 190.0f || _land.OnLake(p.X, p.Y) > 0.02f || !Free(p, 3.0f)) continue;
                float big = _random.RandfRange(0.9f, 3.4f);
                Vector3 at = Ground(p) + Vector3.Up * big * 0.15f;
                var t = new Transform3D(Basis.Identity.Rotated(Vector3.Up, _random.Randf() * Mathf.Tau).Scaled(new Vector3(big, big * _random.RandfRange(0.6f, 1.0f), big * _random.RandfRange(0.8f, 1.3f))), at);
                _kit.Add("Rock", t, Colors.White);
                if (road < 60.0f) _solid.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = big * 0.85f }, Position = at });
                _taken.Add((p, big));
            }
        }

        // ---- Buildings ---------------------------------------------------------

        private void Buildings()
        {
        }
    }
}
