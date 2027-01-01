using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>The rocks and thick trees on the ridges that close a bend's inside to a straight run across (SnowMarks.Ridges), and the ground kept clear beside a side bank.</summary>
    public partial class SnowProps
    {
        private const float BankClear = 8.0f; // metres past the foot of a side bank with nothing to hit

        private void Ridges()
        {
            var random = new RandomNumberGenerator { Seed = 41 };
            var trunks = new List<Vector3>();
            foreach (SnowRidge ridge in _path.Snowfields.Ridges)
            {
                List<Vector2> line = SnowTerrain.RidgeLine(_path, ridge);
                float gone = 0.0f, rock = 0.0f, tree = 2.0f;
                int rocks = 0, trees = 0;
                for (int k = 1; k < line.Count; k++)
                {
                    Vector2 from = line[k - 1], step = line[k] - from, along = step.Normalized(), across = new Vector2(-along.Y, along.X);
                    gone += step.Length();
                    for (; rock < gone; rock += 5.5f)
                    {
                        Vector2 p = line[k] - along * (gone - rock) + across * ((rocks++ % 2 == 0 ? -3.2f : 3.2f) + random.RandfRange(-0.8f, 0.8f));
                        if (_land.FromRoad(p.X, p.Y) < 11.0f) continue;
                        float big = random.RandfRange(2.3f, 3.5f);
                        Vector3 at = Ground(p) + Vector3.Up * big * 0.15f;
                        _crowd.Add("Rock" + Mathf.Min((int)(Dice(at, 9) * 3.0f), 2), new Transform3D(Basis.Identity.Rotated(Vector3.Up, random.Randf() * Mathf.Tau).Scaled(new Vector3(big, big * random.RandfRange(0.7f, 1.0f), big * random.RandfRange(0.9f, 1.2f))), at), Colors.White);
                        ForestProps.Pillar(trunks, at, big * 0.9f, -3.0f, big * 0.8f);
                        _taken.Add((p, big));
                    }

                    for (; tree < gone; tree += 2.6f)
                    {
                        Vector2 p = line[k] - along * (gone - tree) + across * ((trees++ % 2 == 0 ? -8.0f : 8.0f) + random.RandfRange(-2.4f, 2.4f));
                        if (_land.FromRoad(p.X, p.Y) < 11.0f || _land.OnLake(p.X, p.Y) > 0.02f || !Free(p, 1.0f)) continue;
                        float tall = random.RandfRange(0.9f, 1.5f), light = random.RandfRange(0.86f, 1.04f);
                        Vector3 at = Ground(p);
                        _trees.Add(trees % 3 == 0 ? "SpruceBroad" : "Spruce", new Transform3D(Basis.Identity.Rotated(Vector3.Up, random.Randf() * Mathf.Tau).Scaled(new Vector3(tall, tall * 1.1f, tall)), at), new Color(light, light, light));
                        ForestProps.Pillar(trunks, at, 0.45f * tall, -1.5f, 8.0f);
                        _taken.Add((p, 1.6f));
                    }
                }
            }

            SnowScenery.AddBody(_parent, "RidgeBody", trunks, TrackBuilder.WallLayer, null, 0.05f);
        }

        private readonly List<FlyOver> _jumps = new List<FlyOver>();

        private void Jumps()
        {
            foreach (SnowJump jump in _path.Snowfields.Jumps)
            {
                FlyOver over = FlyOver.Build(_parent, _path, _land, jump);
                _jumps.Add(over);
                foreach (Transform3D at in over.Flags()) _crowd.Add("Gate", at, jump.Sleds ? new Color(1.0f, 0.45f, 0.10f) : Red);
            }
        }

        private bool UnderJump(Vector2 p)
        {
            foreach (FlyOver jump in _jumps) if (jump.InTheWay(p)) return true;
            return false;
        }

        /// <summary>On a ramp up the back of a wall, or right in front of its foot.</summary>
        private bool BehindRamp(Vector2 p)
        {
            foreach (WallRamp ramp in _path.WallRamps)
            {
                for (int i = ramp.From - 6; i <= ramp.To + 6; i += 2)
                {
                    int k = _path.Wrap(i);
                    var off = new Vector2(p.X - _path.Points[k].X, p.Y - _path.Points[k].Z);
                    if (off.Length() < _path.HalfWidth(k) + WallRamps.Room && off.Dot(new Vector2(_path.Rights[k].X, _path.Rights[k].Z)) * ramp.Side > 0.0f) return true;
                }
            }

            return false;
        }

        private bool BesideBank(Vector2 p)
        {
            foreach (SideBank bank in _path.SideBanks)
            {
                for (int i = bank.From; i <= bank.To; i += 3)
                {
                    int k = _path.Wrap(i);
                    var off = new Vector2(p.X - _path.Points[k].X, p.Y - _path.Points[k].Z);
                    float reach = _path.HalfWidth(k) + bank.Width + BankClear;
                    if (off.Length() < reach && off.Dot(new Vector2(_path.Rights[k].X, _path.Rights[k].Z)) * bank.Side > 0.0f) return true;
                }
            }

            return false;
        }
    }
}
