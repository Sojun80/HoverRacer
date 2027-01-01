using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Feels for something solid along a line. Use this and never PhysicsRayQueryParameters3D.Create: that makes a hidden
    /// list which C# may clean up while the engine still reads it, and then the whole game stops. It also leaves nothing
    /// behind to clean up, which matters for what runs every tick. For the main thread only.
    /// </summary>
    public readonly struct SolidRay
    {
        private static readonly PhysicsRayQueryParameters3D Query = new PhysicsRayQueryParameters3D { HitBackFaces = true };

        public readonly bool Hit;
        public readonly Vector3 Position, Normal;
        public readonly GodotObject Collider;

        private SolidRay(Godot.Collections.Dictionary found)
        {
            Hit = found.Count > 0;
            Position = Hit ? found["position"].AsVector3() : Vector3.Zero;
            Normal = Hit ? found["normal"].AsVector3() : Vector3.Zero;
            Collider = Hit ? found["collider"].AsGodotObject() : null;
        }

        public static SolidRay Cast(Node3D inWorldOf, Vector3 from, Vector3 to, uint layers) => Cast(inWorldOf.GetWorld3D().DirectSpaceState, from, to, layers);

        public static SolidRay Cast(PhysicsDirectSpaceState3D space, Vector3 from, Vector3 to, uint layers = uint.MaxValue)
        {
            Query.From = from;
            Query.To = to;
            Query.CollisionMask = layers;
            using Godot.Collections.Dictionary found = space.IntersectRay(Query);
            return new SolidRay(found);
        }
    }
}
