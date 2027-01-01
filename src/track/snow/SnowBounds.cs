using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// How far from the road a car may go on a Snow track. The line lies fixed on the map: a distance past the edge of the
    /// nearest road, measured flat, wider on the lake and tight round bends that invite a cut. Everything between the two
    /// routes is in, and so is the crevasse: both are there to wander about in.
    /// </summary>
    public class SnowBounds
    {
        private const float Cell = SnowTerrain.Cell;
        private const float Past = 50.0f, LakeExtra = 12.0f, TightPast = 30.0f; // metres past the road's edge

        private readonly Vector2 _origin;
        private readonly int _nx, _nz;
        private readonly float[] _room;   // metres left before the line, below 0 outside
        private readonly float[] _island; // 1 between the two routes
        private readonly SnowTerrain _land;

        public SnowBounds(TrackPath path, TrackPath[] roads, SnowTerrain land)
        {
            _land = land;
            _origin = land.Min;
            _nx = Mathf.RoundToInt((land.Max.X - land.Min.X) / Cell) + 1;
            _nz = Mathf.RoundToInt((land.Max.Y - land.Min.Y) / Cell) + 1;
            _room = new float[_nx * _nz];
            _island = new float[_nx * _nz];
            var limit = new float[_nx * _nz];
            (int from, int to) = path.Snowfields.Tight;
            var flat = new float[_nx * _nz];
            for (int n = 0; n < flat.Length; n++)
            {
                Vector2 p = At(n);
                float best = float.MaxValue;
                bool tight = false;
                foreach (TrackPath road in roads)
                {
                    for (int i = 0; i < road.Count; i += 2)
                    {
                        float d = p.DistanceTo(new Vector2(road.Points[i].X, road.Points[i].Z)) - road.HalfWidth(i);
                        if (d >= best) continue;
                        best = d;
                        tight = road == path && i >= from && i <= to;
                    }
                }

                flat[n] = best;
                limit[n] = tight ? TightPast : Past + LakeExtra * land.OnLake(p.X, p.Y);
            }

            limit = Soft(Soft(limit)); // no sudden step where one limit gives way to another
            for (int n = 0; n < flat.Length; n++) _room[n] = limit[n] - flat[n];
            if (path.Branch == null) return;
            var ring = new List<Vector2>();
            for (int i = path.BranchFrom; i <= path.BranchTo; i++) ring.Add(new Vector2(path.Points[i].X, path.Points[i].Z));
            for (int k = path.Branch.Count - 1; k >= 0; k--) ring.Add(new Vector2(path.Branch.Points[k].X, path.Branch.Points[k].Z));
            Vector2[] island = ring.ToArray();
            for (int n = 0; n < flat.Length; n++)
            {
                if (!Geometry2D.IsPointInPolygon(At(n), island)) continue;
                _island[n] = 1.0f;
                _room[n] = Mathf.Max(_room[n], Cell);
            }
        }

        public bool Outside(Vector3 p) => Read(_room, p) < 0.0f && !_land.InCrevasse(p);

        /// <summary>Between the two routes, where you can wander about as long as you like.</summary>
        public bool Between(Vector3 p) => Read(_island, p) > 0.5f;

        private Vector2 At(int n) => _origin + new Vector2(n % _nx, n / _nx) * Cell;

        private float[] Soft(float[] a)
        {
            var b = (float[])a.Clone();
            for (int z = 1; z < _nz - 1; z++)
            {
                for (int x = 1; x < _nx - 1; x++)
                {
                    int n = z * _nx + x;
                    b[n] = (a[n] + a[n - 1] + a[n + 1] + a[n - _nx] + a[n + _nx]) / 5.0f;
                }
            }

            return b;
        }

        private float Read(float[] data, Vector3 p)
        {
            float fx = Mathf.Clamp((p.X - _origin.X) / Cell, 0.0f, _nx - 1.001f), fz = Mathf.Clamp((p.Z - _origin.Y) / Cell, 0.0f, _nz - 1.001f);
            int i = (int)fx, k = (int)fz;
            fx -= i; fz -= k;
            float a = data[k * _nx + i], b = data[k * _nx + i + 1], c = data[(k + 1) * _nx + i], d = data[(k + 1) * _nx + i + 1];
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fz);
        }
    }
}
