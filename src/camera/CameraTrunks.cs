using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The tree trunks near the road, as upright round shapes the chase camera keeps out of, so
    /// you never see a tree from the inside. Plain sums and no physics, so it can't change how
    /// a car drives. A map without trunks has none of these, and its camera moves as it always did.
    /// </summary>
    public partial class CameraTrunks : Node
    {
        private const float Margin = 0.35f; // metres the camera stays off the bark
        private const float Ease = 0.6f;    // and the metres outside that over which it starts to give way
        private const float Bin = 16.0f;

        /// <summary>How far a trunk reaches out from its middle, at each of a few heights going up.</summary>
        public sealed record Outline(float[] Heights, float[] Radii)
        {
            public float At(float height)
            {
                if (height < Heights[0]) return 0.0f;
                for (int i = 1; i < Heights.Length; i++)
                {
                    if (height <= Heights[i]) return Mathf.Lerp(Radii[i - 1], Radii[i], Mathf.InverseLerp(Heights[i - 1], Heights[i], height));
                }

                return 0.0f;
            }
        }

        private readonly record struct Trunk(Vector3 Foot, float Wide, float Tall, Outline Shape);

        /// <summary>The ones on the map being driven, or null.</summary>
        public static CameraTrunks Current { get; private set; }

        private readonly Dictionary<(int, int), List<Trunk>> _bins = new Dictionary<(int, int), List<Trunk>>();

        public override void _EnterTree() { Current = this; }

        public override void _ExitTree()
        {
            if (Current == this) Current = null; // the next map's may be in already
        }

        public void Add(Transform3D at, Outline shape)
        {
            var key = (Mathf.FloorToInt(at.Origin.X / Bin), Mathf.FloorToInt(at.Origin.Z / Bin));
            if (!_bins.TryGetValue(key, out List<Trunk> list)) _bins[key] = list = new List<Trunk>();
            list.Add(new Trunk(at.Origin, at.Basis.X.Length(), at.Basis.Y.Length(), shape));
        }

        /// <summary>
        /// How much of the way from the car back to the camera is free, 0 to 1. The camera keeps its
        /// height. It changes smoothly as a trunk comes into the way from any side.
        /// </summary>
        public float FreeShare(Vector3 car, Vector3 camera)
        {
            var from = new Vector2(car.X, car.Z);
            Vector2 line = new Vector2(camera.X, camera.Z) - from;
            float length = line.Length(), free = 1.0f;
            if (length < 0.01f) return 1.0f;
            foreach (Trunk trunk in Near(from + line * 0.5f))
            {
                float keep = Reach(trunk, camera.Y);
                if (keep <= 0.0f) continue;
                Vector2 middle = new Vector2(trunk.Foot.X, trunk.Foot.Z) - from;
                float along = middle.Dot(line) / length, beside = Mathf.Abs(middle.Cross(line)) / length;
                // Ahead of the car, or the car is under the tree: it has fallen through the ground and is about to be put back.
                if (along <= 0.0f || middle.Length() < keep) continue;
                float gap = middle.DistanceTo(line * Mathf.Min(along / length, 1.0f));
                if (gap >= keep + Ease) continue;
                float touch = along - (beside < keep ? Mathf.Sqrt(keep * keep - beside * beside) : 0.0f);
                float share = Mathf.Clamp(touch / length, 0.0f, 1.0f);
                free = Mathf.Min(free, Mathf.Lerp(share, 1.0f, Mathf.SmoothStep(keep, keep + Ease, gap)));
            }

            return free;
        }

        /// <summary>True if a camera here would be in a trunk, or as good as.</summary>
        public bool Inside(Vector3 camera)
        {
            var at = new Vector2(camera.X, camera.Z);
            foreach (Trunk trunk in Near(at))
            {
                if (at.DistanceTo(new Vector2(trunk.Foot.X, trunk.Foot.Z)) < Reach(trunk, camera.Y) - 0.01f) return true;
            }

            return false;
        }

        private static float Reach(Trunk trunk, float height)
        {
            float bark = trunk.Shape.At((height - trunk.Foot.Y) / trunk.Tall) * trunk.Wide;
            return bark > 0.0f ? bark + Margin : 0.0f;
        }

        private IEnumerable<Trunk> Near(Vector2 at)
        {
            int x = Mathf.FloorToInt(at.X / Bin), z = Mathf.FloorToInt(at.Y / Bin);
            for (int i = x - 1; i <= x + 1; i++)
            {
                for (int k = z - 1; k <= z + 1; k++)
                {
                    if (!_bins.TryGetValue((i, k), out List<Trunk> list)) continue;
                    foreach (Trunk trunk in list) yield return trunk;
                }
            }
        }
    }
}
