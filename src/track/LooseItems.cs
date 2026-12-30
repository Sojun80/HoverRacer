using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HoverRacer
{
    /// <summary>What a loose item looks like, and how it behaves when a car runs into it.</summary>
    public sealed class LooseKind
    {
        public string Name;
        public Mesh Mesh;
        public Material Material;
        public Shape3D Shape;
        public float Half;          // from its middle down to what it lies on
        public Vector3[] Middles;   // a car touches it within Radius of any of these
        public float Radius;
        public float Mass = 30.0f;
        public float Cost;          // the share of the closing speed one hit takes off the car
        public float Throw = 1.0f;  // how fast it leaves, against the speed it was hit at
        public float Lift = 0.12f;  // and how much of that goes upward
        public float Aside = 0.2f;  // and off to the side, out of the car's way
        public float Range = 420.0f; // metres it is drawn out to at the top DETAIL step
    }

    /// <summary>
    /// Things beside the road that a car knocks away instead of stopping at. At rest they are only drawn, so hundreds cost
    /// next to nothing; those hit become real bodies until they lie still again. They never block, tip or catch a car: a
    /// hit throws the item and takes a little of the car's speed. That is also why each PC in a network race can
    /// move its own: an item lying elsewhere on another PC changes nothing that matters there.
    /// One that ends up on the road is moved to the roadside once no car is near. A restart puts everything back.
    /// </summary>
    public partial class LooseItems : Node3D
    {
        public const string Cars = "cars";          // every HoverCraft is in this group
        public const uint Layer = 8;                // only they hit each other here; no car or hover ray does
        private const int MostMoving = 48;          // real bodies at a time; the oldest comes to rest where it is
        private const float Gravity = 20.0f, Fastest = 58.0f, Cell = 7.0f, Square = 150.0f;
        private const float MostCost = 0.12f;       // of a car's speed within half a second, however many it hits
        private const float TidyAfter = 3.0f, TidyClear = 80.0f; // seconds lying on the road, metres to the nearest car
        private static readonly Vector3 CarHalf = new Vector3(1.15f, 0.45f, 2.1f);

        private sealed class Item
        {
            public LooseKind Kind;
            public Transform3D Home, At;
            public int Pile, Index;
            public MultiMesh Drawn;
            public RigidBody3D Body;
            public float Age, Still, Lying;
            public double LastHit = -1.0;
            public bool Gone, OnRoad;
        }

        private readonly List<Item> _items = new List<Item>();
        private readonly List<List<Item>> _piles = new List<List<Item>>();
        private readonly List<Item> _moving = new List<Item>();
        private readonly List<(MultiMeshInstance3D node, float range)> _drawn = new List<(MultiMeshInstance3D, float)>();
        private readonly Dictionary<(int, int), List<Item>> _resting = new Dictionary<(int, int), List<Item>>();
        private readonly Dictionary<ulong, float> _spent = new Dictionary<ulong, float>();
        private readonly RandomNumberGenerator _random = new RandomNumberGenerator { Seed = 5 };
        private readonly Func<Vector3, (bool on, Vector3? beside)> _road;
        private readonly Func<Vector3, float> _lowest;
        private readonly List<HoverCraft> _cars = new List<HoverCraft>();
        private int _tick;
        private double _time;
        private bool _settled;

        /// <summary>Called when a car hits something, with how hard in m/s.</summary>
        public event Action<HoverCraft, float> Struck;

        /// <summary>How many are moving right now.</summary>
        public int Moving => _moving.Count;

        /// <summary>
        /// `road` tells whether a spot is on a road, and where beside it an item could go instead (nothing: take it away).
        /// Below `lowest` an item has fallen in the water or through the ground, and is gone until the restart.
        /// </summary>
        public LooseItems(Func<Vector3, (bool on, Vector3? beside)> road, Func<Vector3, float> lowest)
        {
            Name = "LooseItems";
            _road = road;
            _lowest = lowest;
        }

        public LooseItems() { } // for the engine

        /// <summary>One item, or several that stand in a pile and all wake when one is hit.</summary>
        public void Add(LooseKind kind, params Transform3D[] pile)
        {
            var list = new List<Item>();
            foreach (Transform3D at in pile) list.Add(new Item { Kind = kind, Home = at, At = at, Pile = _piles.Count });
            _piles.Add(list);
            _items.AddRange(list);
        }

        /// <summary>Call once after adding them all.</summary>
        public void Commit(int by)
        {
            foreach (var group in _items.GroupBy(i => (i.Kind, Mathf.FloorToInt(i.Home.Origin.X / Square), Mathf.FloorToInt(i.Home.Origin.Z / Square))))
            {
                LooseKind kind = group.Key.Kind;
                List<Item> list = group.ToList();
                var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = kind.Mesh, InstanceCount = list.Count };
                for (int n = 0; n < list.Count; n++)
                {
                    list[n].Drawn = multi;
                    list[n].Index = n;
                    multi.SetInstanceTransform(n, list[n].At);
                    multi.SetInstanceColor(n, Colors.White);
                }

                var node = new MultiMeshInstance3D { Name = kind.Name, Multimesh = multi, MaterialOverride = kind.Material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Layers = DetailKit.SmallLayer, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
                SceneryNotes.Add(node, kind.Name, list.Select(i => i.At).ToArray(), list.Select(_ => by).ToArray());
                AddChild(node);
                _drawn.Add((node, kind.Range));
            }

            foreach (Item item in _items) Rest(item);
        }

        public override void _EnterTree()
        {
            SceneryDetail.Changed += Follow;
            Follow(SceneryDetail.Level);
        }

        public override void _ExitTree() { SceneryDetail.Changed -= Follow; }

        private void Follow(float level)
        {
            foreach (var (node, range) in _drawn) node.VisibilityRangeEnd = range * Mathf.Lerp(0.4f, 1.0f, level) + Square * 0.5f;
        }

        /// <summary>Everything back where it stood, for a new race or time trial.</summary>
        public void PutBack()
        {
            foreach (Item item in _items)
            {
                item.Body?.QueueFree();
                item.Body = null;
                item.At = item.Home;
                item.Gone = false;
                item.LastHit = -1.0;
            }

            _moving.Clear();
            _resting.Clear();
            _spent.Clear();
            foreach (Item item in _items) Rest(item);
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            _time += delta;
            _tick++;
            if (!_settled)
            {
                if (_tick < 4) return; // the ground can't be felt before this
                _settled = true;
                foreach (List<Item> pile in _piles) Settle(pile);
                PutBack();
            }

            if (_tick % 30 == 1)
            {
                _cars.Clear();
                foreach (Node node in GetTree().GetNodesInGroup(Cars)) if (node is HoverCraft car) _cars.Add(car);
                Tidy(30 * dt);
            }

            foreach (HoverCraft car in _cars)
            {
                if (!IsInstanceValid(car) || !car.IsInsideTree() || !car.Visible || car.Held || car.IsSeeThrough) continue;
                Transform3D at = car.GlobalTransform;
                ulong id = car.GetInstanceId();
                if (_spent.TryGetValue(id, out float spent)) _spent[id] = Mathf.Max(spent - MostCost * 2.0f * dt, 0.0f);
                (int x, int z) = Key(at.Origin);
                for (int i = x - 1; i <= x + 1; i++)
                {
                    for (int k = z - 1; k <= z + 1; k++)
                    {
                        if (!_resting.TryGetValue((i, k), out List<Item> list)) continue;
                        Item touched = list.Find(item => Touches(item, item.At, at, out _));
                        if (touched == null) continue;
                        Vector3 where = touched.At.Origin;
                        foreach (Item other in _piles[touched.Pile]) if (other.Body == null && !other.Gone && other.At.Origin.DistanceSquaredTo(where) < 36.0f) Wake(other);
                    }
                }

                for (int n = 0; n < _moving.Count; n++)
                {
                    if (Touches(_moving[n], _moving[n].Body.GlobalTransform, at, out Vector3 from)) Hit(car, at, _moving[n], from, dt);
                }
            }

            for (int n = _moving.Count - 1; n >= 0; n--)
            {
                Item item = _moving[n];
                Vector3 p = item.Body.GlobalPosition;
                item.Age += dt;
                float speed = item.Body.LinearVelocity.Length();
                item.Still = speed < 0.5f && item.Body.AngularVelocity.Length() < 0.8f ? item.Still + dt : 0.0f;
                if (_tick % 8 == n % 8 && p.Y < _lowest(p)) Stop(item, true);
                else if (item.Still > 0.4f || item.Age > 12.0f && speed < 2.0f || item.Age > 25.0f) Stop(item, false);
            }
        }

        // ---- Hits ------------------------------------------------------------

        /// <summary>True if a car touches an item. `from` is the way from the car to it, level with the car.</summary>
        private static bool Touches(Item item, Transform3D it, Transform3D car, out Vector3 from)
        {
            from = Vector3.Zero;
            if (it.Origin.DistanceSquaredTo(car.Origin) > 36.0f) return false;
            foreach (Vector3 middle in item.Kind.Middles)
            {
                Vector3 local = car.Basis.Transposed() * (it * middle - car.Origin); // a car is never scaled
                Vector3 near = local.Clamp(-CarHalf, CarHalf), off = local - near;
                if (off.LengthSquared() > item.Kind.Radius * item.Kind.Radius) continue;
                // Mostly the way out of the car's box; from the inside, away from its middle.
                Vector3 flat = new Vector3(off.X, 0.0f, off.Z);
                if (flat.LengthSquared() < 0.0004f) flat = new Vector3(local.X / CarHalf.X, 0.0f, local.Z / CarHalf.Z);
                if (flat.LengthSquared() < 0.0004f) flat = Vector3.Forward;
                from = car.Basis * flat.Normalized();
                return true;
            }

            return false;
        }

        private void Hit(HoverCraft car, Transform3D at, Item item, Vector3 from, float dt)
        {
            LooseKind kind = item.Kind;
            Vector3 v = item.Body.LinearVelocity, side = at.Basis.X;
            float closing = (car.LinearVelocity - v).Dot(from);
            if (closing < 0.4f)
            {
                item.Body.LinearVelocity = v + from * 6.0f * dt; // leaning on it: it slides off
                return;
            }

            bool fresh = _time - item.LastHit > 0.25;
            item.LastHit = _time;
            float away = Mathf.Sign(side.Dot(item.Body.GlobalPosition - at.Origin)), chance = _random.RandfRange(0.7f, 1.3f);
            v += from * closing * (1.0f + (kind.Throw - 1.0f) * (fresh ? 1.0f : 0.0f));
            if (fresh)
            {
                v += side * away * closing * kind.Aside * chance + Vector3.Up * Mathf.Min(closing * kind.Lift * chance, 9.0f);
                var spin = new Vector3(_random.RandfRange(-1.0f, 1.0f), _random.RandfRange(-1.0f, 1.0f), _random.RandfRange(-1.0f, 1.0f));
                item.Body.AngularVelocity += (spin + Vector3.Up.Cross(from)) * Mathf.Min(closing * 6.0f / Mathf.Sqrt(kind.Mass), 14.0f);
            }

            item.Body.LinearVelocity = v.LimitLength(Fastest);
            item.Age = Mathf.Min(item.Age, 4.0f);
            item.Still = 0.0f;
            if (!fresh) return;
            Struck?.Invoke(car, closing * Mathf.Clamp(kind.Cost * 6.0f, 0.1f, 1.0f));
            if (car.IsPuppet) return; // its own PC takes its speed
            ulong id = car.GetInstanceId();
            float spent = _spent.GetValueOrDefault(id), cost = Mathf.Min(kind.Cost, MostCost - spent);
            if (cost <= 0.0f) return;
            _spent[id] = spent + cost;
            car.Shove(-from * closing * cost);
        }

        // ---- Waking and resting ------------------------------------------------

        private static (int, int) Key(Vector3 p) => (Mathf.FloorToInt(p.X / Cell), Mathf.FloorToInt(p.Z / Cell));

        private void Wake(Item item)
        {
            if (_moving.Count >= MostMoving)
            {
                Item oldest = _moving[0];
                foreach (Item other in _moving) if (other.Age > oldest.Age) oldest = other;
                Stop(oldest, false);
            }

            if (_resting.TryGetValue(Key(item.At.Origin), out List<Item> list)) list.Remove(item);
            LooseKind kind = item.Kind;
            item.Body = new RigidBody3D
            {
                Name = kind.Name, Mass = kind.Mass, CollisionLayer = Layer, CollisionMask = TrackBuilder.RoadLayer | TrackBuilder.WallLayer | Layer, ContinuousCd = true, Transform = item.At,
                GravityScale = Gravity / (float)ProjectSettings.GetSetting("physics/3d/default_gravity", 9.8f), LinearDamp = 0.3f, AngularDamp = 0.9f,
                PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.7f, Rough = true, Bounce = 0.3f }, // rough: its own grip counts, not the slick ground the cars glide on
            };
            item.Body.AddChild(new CollisionShape3D { Shape = kind.Shape });
            item.Body.AddChild(new MeshInstance3D { Mesh = kind.Mesh, MaterialOverride = kind.Material });
            AddChild(item.Body);
            item.Body.ResetPhysicsInterpolation();
            item.Age = item.Still = 0.0f;
            item.Drawn.SetInstanceTransform(item.Index, Away(item));
            _moving.Add(item);
        }

        private void Stop(Item item, bool gone)
        {
            item.At = item.Body.GlobalTransform.Orthonormalized();
            item.Body.QueueFree();
            item.Body = null;
            _moving.Remove(item);
            item.Gone = gone;
            Rest(item);
        }

        /// <summary>Drawn where it lies, and there to be hit again.</summary>
        private void Rest(Item item)
        {
            item.Lying = 0.0f;
            item.OnRoad = !item.Gone && item.At != item.Home && _road(item.At.Origin).on;
            item.Drawn.SetInstanceTransform(item.Index, item.Gone ? Away(item) : item.At);
            if (item.Gone) return;
            (int, int) key = Key(item.At.Origin);
            if (!_resting.TryGetValue(key, out List<Item> list)) _resting[key] = list = new List<Item>();
            list.Add(item);
        }

        // Too small to see, but still at its place, so the group's box doesn't stretch.
        private static Transform3D Away(Item item) => new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), item.Home.Origin);

        /// <summary>Moves what lies on the road off it, while nobody is near enough to see or hit it.</summary>
        private void Tidy(float dt)
        {
            foreach (Item item in _items)
            {
                if (!item.OnRoad || item.Body != null || item.Gone) continue;
                item.Lying += dt;
                if (item.Lying < TidyAfter) continue;
                bool near = false;
                foreach (HoverCraft car in _cars) near |= car.GlobalPosition.DistanceSquaredTo(item.At.Origin) < TidyClear * TidyClear;
                if (near) continue;
                Vector3? beside = _road(item.At.Origin).beside;
                if (_resting.TryGetValue(Key(item.At.Origin), out List<Item> list)) list.Remove(item);
                if (beside is Vector3 spot && Feel(spot) is (Vector3 ground, Vector3 up)) item.At = Lying(item.Kind, ground, up, item.At.Basis.Z);
                else item.Gone = true;
                Rest(item);
                item.OnRoad = false;
            }
        }

        // ---- Standing on the ground ----------------------------------------------

        private (Vector3 at, Vector3 up)? Feel(Vector3 p)
        {
            var ray = new PhysicsRayQueryParameters3D { From = p + Vector3.Up * 5.0f, To = p + Vector3.Down * 9.0f, CollisionMask = TrackBuilder.RoadLayer, HitBackFaces = true };
            Godot.Collections.Dictionary hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
            if (hit.Count == 0) return null;
            var up = (Vector3)hit["normal"];
            return ((Vector3)hit["position"], up.Y < 0.0f ? -up : up);
        }

        private static Transform3D Lying(LooseKind kind, Vector3 ground, Vector3 up, Vector3 along)
        {
            Vector3 z = along - up * along.Dot(up);
            z = z.LengthSquared() < 0.01f ? up.Cross(Vector3.Right).Normalized() : z.Normalized();
            return new Transform3D(new Basis(up.Cross(z), up, z), ground + up * (kind.Half + 0.02f));
        }

        /// <summary>Tilts and lifts a pile to stand on the ground as it can be driven on, which may lie above the land it was placed by.</summary>
        private void Settle(List<Item> pile)
        {
            Vector3 middle = Vector3.Zero;
            float low = float.MaxValue;
            foreach (Item item in pile) { middle += item.Home.Origin / pile.Count; low = Mathf.Min(low, item.Home.Origin.Y); }
            middle.Y = low - pile[0].Kind.Half; // its foot
            float wide = pile.Count > 1 ? 1.6f : 1.2f;
            var felt = new Vector3?[4];
            for (int n = 0; n < 4; n++) felt[n] = Feel(middle + new Vector3(n == 0 ? wide : (n == 1 ? -wide : 0.0f), 0.0f, n == 2 ? wide : (n == 3 ? -wide : 0.0f)))?.at;
            if (felt.Any(f => f == null)) return;
            Vector3 up = (felt[2].Value - felt[3].Value).Cross(felt[0].Value - felt[1].Value).Normalized();
            Vector3 foot = (felt[0].Value + felt[1].Value + felt[2].Value + felt[3].Value) * 0.25f;
            if (Feel(middle) is (Vector3 centre, _)) foot.Y = Mathf.Max(foot.Y, centre.Y);
            Vector3 axis = Vector3.Up.Cross(up);
            Basis tilt = axis.Length() < 0.001f ? Basis.Identity : new Basis(axis.Normalized(), Vector3.Up.AngleTo(up));
            foreach (Item item in pile) item.Home = new Transform3D(tilt * item.Home.Basis, foot + up * 0.03f + tilt * (item.Home.Origin - middle));
        }
    }
}
