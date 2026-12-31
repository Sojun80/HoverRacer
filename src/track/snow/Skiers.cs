using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>People skiing down one run, each in their own line of turns, over and over. Only for show: nothing bumps into them.</summary>
    public partial class Skiers : Node3D
    {
        private class One { public float At, Speed, Swing, Turn, Phase, Off; public Color Coat; }

        private readonly List<Vector3> _line = new List<Vector3>();
        private readonly List<One> _people = new List<One>();
        private SnowTerrain _land;
        private CraftedMovers _drawn;
        private float _length;

        /// <summary>`line` is the middle of the run from its top down, about evenly spaced.</summary>
        public static Skiers Build(List<Vector3> line, float half, int count, SnowTerrain land, int seed)
        {
            var random = new RandomNumberGenerator { Seed = (ulong)seed };
            var all = new Skiers { Name = "Skiers", _land = land };
            all._line.AddRange(line);
            for (int k = 1; k < line.Count; k++) all._length += line[k].DistanceTo(line[k - 1]);
            var coats = new[] { new Color(0.95f, 0.18f, 0.15f), new Color(0.12f, 0.45f, 0.92f), new Color(1.0f, 0.78f, 0.12f), new Color(0.15f, 0.72f, 0.42f), new Color(0.75f, 0.25f, 0.75f), new Color(1.0f, 0.45f, 0.10f) };
            for (int k = 0; k < count; k++)
            {
                float swing = random.RandfRange(2.0f, half * 0.45f);
                all._people.Add(new One { At = random.Randf() * all._length, Speed = random.RandfRange(6.5f, 12.0f), Swing = swing, Turn = random.RandfRange(0.10f, 0.19f), Phase = random.Randf() * Mathf.Tau, Off = random.RandfRange(-1.0f, 1.0f) * (half - swing - 1.5f), Coat = new Color(coats[k % coats.Length], random.Randf()) });
            }

            Aabb box = new Aabb(line[0], Vector3.Zero);
            foreach (Vector3 p in line) box = box.Expand(p);
            all.AddChild(all._drawn = new CraftedMovers("People", WinterPeople.Skier(), WinterPeople.Skier(false), SnowProps.Crafted, count, 110.0f, 500.0f, box.Grow(half + 6.0f)));
            all._Process(0.0);
            return all;
        }

        public override void _Process(double delta)
        {
            _drawn.Begin();
            foreach (One p in _people)
            {
                p.At = (p.At + p.Speed * (float)delta) % _length;
                float share = p.At / _length * (_line.Count - 1);
                int k = Mathf.Min((int)share, _line.Count - 2);
                Vector3 down = CoastKit.Flat(_line[k + 1] - _line[k]), side = new Vector3(-down.Z, 0.0f, down.X);
                float t = p.At * p.Turn + p.Phase, lean = Mathf.Sin(t);
                Vector3 at = _line[k].Lerp(_line[k + 1], share - k) + side * (p.Off + lean * p.Swing);
                at.Y = _land.Height(at.X, at.Z) + 0.25f;
                Vector3 way = (down + side * (Mathf.Cos(t) * p.Swing * p.Turn)).Normalized();
                Vector3 up = (_land.Normal(at.X, at.Z) - side * lean * 0.35f).Normalized(), x = up.Cross(way).Normalized();
                _drawn.Put(new Transform3D(new Basis(x, up, x.Cross(up)), at), p.Coat);
            }

            _drawn.End();
        }
    }
}
