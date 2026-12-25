using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Says whether a spot is behind the fence in front of the trees. A car can jump the fence but not
    /// drive back through it, so LapTimer puts it back on the road.
    /// </summary>
    public class ForestFenceLine
    {
        private const float Square = 12.0f;  // metres along the side of a square of ground
        private const float Past = 0.8f;  // metres past the fence, so a car leaning on its front isn't behind it
        private const float Deep = 4.0f;     // metres into the forest that need no closer look

        private readonly ForestTerrain _land;
        private readonly List<List<Vector2>> _bare; // patches with no fence round them
        private readonly Dictionary<(int, int), List<(Vector2 a, Vector2 b)>> _pieces = new Dictionary<(int, int), List<(Vector2, Vector2)>>();

        public ForestFenceLine(ForestTerrain land, List<List<Vector2>> fences, List<List<Vector2>> bare)
        {
            _land = land;
            _bare = bare;
            foreach (List<Vector2> loop in fences)
            {
                for (int i = 0; i < loop.Count; i++)
                {
                    Vector2 a = loop[i], b = loop[(i + 1) % loop.Count];
                    if (!ForestScenery.Fenced(land, a, b)) continue;
                    (int, int) key = Key(a);
                    if (!_pieces.TryGetValue(key, out var list)) _pieces[key] = list = new List<(Vector2, Vector2)>();
                    list.Add((a, b));
                }
            }
        }

        private static (int, int) Key(Vector2 p) { return (Mathf.FloorToInt(p.X / Square), Mathf.FloorToInt(p.Y / Square)); }

        public bool Behind(Vector3 at)
        {
            float into = _land.IntoForest(at.X, at.Z);
            if (into < -Square) return false;
            var p = new Vector2(at.X, at.Z);
            if (into > Deep) return !ForestTerrain.InPatch(_bare, p.X, p.Y);

            // Near the fence: which side of the nearest piece of it?
            (int x, int z) = Key(p);
            float nearest = Square * Square, past = 0.0f;
            for (int i = x - 1; i <= x + 1; i++)
            {
                for (int k = z - 1; k <= z + 1; k++)
                {
                    if (!_pieces.TryGetValue((i, k), out var list)) continue;
                    foreach (var (a, b) in list)
                    {
                        float d = Geometry2D.GetClosestPointToSegment(p, a, b).DistanceSquaredTo(p);
                        if (d >= nearest) continue;
                        nearest = d;
                        Vector2 along = (b - a).Normalized();
                        past = (p.X - a.X) * along.Y - (p.Y - a.Y) * along.X; // above 0 is the side with the trees
                    }
                }
            }

            return past > Past;
        }
    }
}
