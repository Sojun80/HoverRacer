using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>The solid part of a track's ice runs. What they look like is up to the scenery.</summary>
    public partial class IceRun : StaticBody3D
    {
        private TrackPath _path;

        /// <summary>A bowl of steel plates instead of ice. It drives just the same.</summary>
        public bool Steel => _path.Scrap;

        /// <summary>A car that steers up the wall can fly off over the top.</summary>
        public bool Open => _path.OpenRuns;

        /// <summary>A pipe that holds the car all the way round, not an ice run.</summary>
        public bool Pipe { get; private set; }

        /// <summary>Where a point is inside this pipe. False outside it. `near` as in Along.</summary>
        public bool Find(Vector3 at, ref int near, out PipeSpot spot) => _path.InPipe(at, ref near, out spot);

        /// <summary>Which way the run goes at a point on it. `near` is the sample found last time (-1 = look everywhere).</summary>
        public Vector3 Along(Vector3 at, ref int near)
        {
            if (near >= _path.Count || (near >= 0 && _path.Points[near].DistanceSquaredTo(at) > 60.0f * 60.0f)) near = -1;
            int from = near < 0 ? 0 : near - 12, to = near < 0 ? _path.Count : near + 12;
            float best = float.MaxValue;
            for (int k = from; k < to; k++)
            {
                int i = _path.Wrap(k);
                float d = _path.Points[i].DistanceSquaredTo(at);
                if (d < best) { best = d; near = i; }
            }

            // Between samples, so the direction doesn't step as you go.
            float f = Mathf.Clamp((at - _path.Points[near]).Dot(_path.Tangents[near]) / TrackPath.Step, -1.0f, 1.0f);
            return _path.Tangents[near].Lerp(_path.Tangents[_path.Wrap(near + (f < 0.0f ? -1 : 1))], Mathf.Abs(f)).Normalized();
        }

        public static void AddBody(Node3D root, TrackPath path)
        {
            foreach (TrackPath p in path.Branch != null ? new[] { path, path.Branch } : new[] { path })
            {
                if (p.Tubes.Count == 0) continue;
                foreach (bool pipe in new[] { false, true })
                {
                    var faces = new List<Vector3>();
                    for (int i = 0; i < p.Segments; i++)
                    {
                        int j = p.Wrap(i + 1);
                        if (!p.HasTube(i) && !p.HasTube(j)) continue;
                        if ((p.Tubes[i].IsPipe || p.Tubes[j].IsPipe) != pipe) continue;
                        TubeSlice a = p.SliceBefore(i), b = p.SliceAfter(j);
                        for (int k = 0; k < TubeSlice.Strips; k++)
                        {
                            Vector3 a0 = p.TubePoint(i, a.Cut(k)), a1 = p.TubePoint(i, a.Cut(k + 1));
                            Vector3 b0 = p.TubePoint(j, b.Cut(k)), b1 = p.TubePoint(j, b.Cut(k + 1));
                            if (a0.DistanceSquaredTo(a1) + b0.DistanceSquaredTo(b1) < 1e-4f) continue;
                            // Cut each piece across the shorter way, so the curve stays smooth.
                            if (a0.DistanceSquaredTo(b1) < a1.DistanceSquaredTo(b0)) faces.AddRange(new[] { a0, a1, b1, a0, b1, b0 });
                            else faces.AddRange(new[] { a0, a1, b0, a1, b1, b0 });
                        }
                    }

                    if (faces.Count == 0) continue;
                    var body = new IceRun { Name = pipe ? "Pipe" : "IceRun", _path = p, Pipe = pipe, CollisionLayer = TrackBuilder.RoadLayer, PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.02f, Bounce = 0.0f } };
                    body.AddToGroup(TrackBuilder.TrackGroup);
                    if (!pipe) body.AddToGroup(TrackBuilder.IceGroup);
                    var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
                    shape.SetFaces(faces.ToArray());
                    body.AddChild(new CollisionShape3D { Shape = shape });
                    root.AddChild(body);
                }
            }
        }
    }
}
