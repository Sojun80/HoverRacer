using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Where a car can get to on a Coast track, off the road included: a map of
    /// 2 m squares filled outward from the road, through every gap in the
    /// barriers, over any land above the water and round the buildings. It
    /// leans toward "reachable": it ignores how steep the ground is.
    /// </summary>
    public class CarReach
    {
        private const float Cell = 2.0f, Hull = 2.2f; // Hull: from the middle of the car to the tip of a wing
        private readonly Vector2 _low;
        private readonly int _nx, _nz;
        private readonly bool[] _reached;

        public CarReach(TrackPath path, TrackPath[] roads, CoastTerrain land, IEnumerable<CoastScenery.IFootprint> buildings)
        {
            _low = land.Min;
            Vector2 size = land.Max - land.Min;
            _nx = Mathf.CeilToInt(size.X / Cell) + 1;
            _nz = Mathf.CeilToInt(size.Y / Cell) + 1;
            _reached = new bool[_nx * _nz];
            if (!path.OffRoad) return; // walls all round: a car never leaves the road
            var open = new bool[_nx * _nz];
            for (int k = 0; k < open.Length; k++)
            {
                Vector2 p = _low + new Vector2(k % _nx, k / _nx) * Cell;
                open[k] = land.Height(p.X, p.Y) > land.Sea - 0.3f;
            }

            foreach (CoastScenery.IFootprint b in buildings)
            {
                // The car's middle can't come nearer a wall than half its narrow side.
                Fill(open, b.Middle, b.Reach + 1.3f, false, p => b.DistanceTo(p) < 1.3f);
            }

            var queue = new Queue<int>();
            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Count; i++)
                {
                    Vector3 p = road.Points[i], along = road.Tangents[i], right = road.Rights[i];
                    float half = road.HalfWidth(i);
                    float ground = land.Height(p.X, p.Z);
                    if (p.Y - ground > 13.0f) continue; // a bridge: the land and sea under it have nothing to do with it
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if ((side < 0 ? road.LeftWalls[i] : road.RightWalls[i]) <= 0.0f) continue;
                        for (float o = half - 0.4f; o < half + 2.8f; o += 0.7f)
                        {
                            for (float s = -1.0f; s <= 1.0f; s += 0.5f)
                            {
                                int k = At(p + right * side * o + along * s);
                                if (k >= 0) open[k] = false;
                            }
                        }
                    }
                }
            }

            foreach (TrackPath road in roads)
            {
                for (int i = 0; i < road.Count; i++)
                {
                    float half = road.HalfWidth(i) - 1.5f;
                    for (float o = -half; o <= half; o += 1.5f)
                    {
                        int k = At(road.Points[i] + road.Rights[i] * o);
                        if (k < 0 || _reached[k]) continue;
                        _reached[k] = true;
                        queue.Enqueue(k);
                    }
                }
            }

            while (queue.Count > 0)
            {
                int k = queue.Dequeue(), x = k % _nx, z = k / _nx;
                foreach (int n in new[] { x > 0 ? k - 1 : -1, x < _nx - 1 ? k + 1 : -1, z > 0 ? k - _nx : -1, z < _nz - 1 ? k + _nx : -1 })
                {
                    if (n < 0 || _reached[n] || !open[n]) continue;
                    _reached[n] = true;
                    queue.Enqueue(n);
                }
            }
        }

        private int At(Vector3 p)
        {
            int x = Mathf.RoundToInt((p.X - _low.X) / Cell), z = Mathf.RoundToInt((p.Z - _low.Y) / Cell);
            return x < 0 || z < 0 || x >= _nx || z >= _nz ? -1 : z * _nx + x;
        }

        private void Fill(bool[] map, Vector2 middle, float reach, bool to, System.Func<Vector2, bool> where)
        {
            int x0 = Mathf.Max(Mathf.FloorToInt((middle.X - reach - _low.X) / Cell), 0), x1 = Mathf.Min(Mathf.CeilToInt((middle.X + reach - _low.X) / Cell), _nx - 1);
            int z0 = Mathf.Max(Mathf.FloorToInt((middle.Y - reach - _low.Y) / Cell), 0), z1 = Mathf.Min(Mathf.CeilToInt((middle.Y + reach - _low.Y) / Cell), _nz - 1);
            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    if (where(_low + new Vector2(x, z) * Cell)) map[z * _nx + x] = to;
                }
            }
        }

        /// <summary>True if any part of a car could come within `room` metres of the point.</summary>
        public bool Near(Vector3 p, float room)
        {
            float reach = room + Hull;
            int span = Mathf.CeilToInt(reach / Cell), x = Mathf.RoundToInt((p.X - _low.X) / Cell), z = Mathf.RoundToInt((p.Z - _low.Y) / Cell);
            for (int dz = -span; dz <= span; dz++)
            {
                for (int dx = -span; dx <= span; dx++)
                {
                    int cx = x + dx, cz = z + dz;
                    if (cx < 0 || cz < 0 || cx >= _nx || cz >= _nz || !_reached[cz * _nx + cx]) continue;
                    Vector2 c = _low + new Vector2(cx, cz) * Cell;
                    if (c.DistanceTo(new Vector2(p.X, p.Z)) < reach) return true;
                }
            }

            return false;
        }

        /// <summary>Share of the island's land a car can reach, for checking.</summary>
        public float Share(CoastTerrain land)
        {
            int dry = 0, got = 0;
            for (int k = 0; k < _reached.Length; k++)
            {
                Vector2 p = _low + new Vector2(k % _nx, k / _nx) * Cell;
                if (land.Height(p.X, p.Y) < land.Sea + 0.2f) continue;
                dry++;
                if (_reached[k]) got++;
            }

            return got / (float)Mathf.Max(dry, 1);
        }
    }
}
