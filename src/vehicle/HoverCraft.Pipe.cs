using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Driving in a pipe, up the walls and over the ceiling. Inside one, down is toward the wall under the car
    /// instead of toward the ground, so at speed it drives the same all the way round. A slow car is let go gently:
    /// it slides round the wall to the bottom, belly to the wall the whole way, and never drops off the ceiling.
    /// At the end the wall unrolls into flat road with the car on it. Nothing steers the car there or anywhere else:
    /// it goes straight on along the piece of wall it is on, and can drive off the edge.
    /// </summary>
    public partial class HoverCraft
    {
        /// <summary>How much a pipe holds the craft in place of gravity, 0 to 1.</summary>
        public float PipeShare { get; private set; }

        /// <summary>True in a pipe, whichever way up the craft is, and in the air in the middle of it too.</summary>
        public bool InPipe => PipeShare > 0.3f;

        /// <summary>Seconds since the craft was last in a pipe: a car that drove off the edge at the end is still coming down, and may be upside down.</summary>
        public float SincePipe { get; private set; } = 1000.0f;

        /// <summary>Just off the edge where a pipe unrolls, or a moment after its end.</summary>
        private bool FellFromPipe => SincePipe > 0.0f && SincePipe < 2.0f;

        /// <summary>Where the craft is in the pipe, while InPipe.</summary>
        public PipeSpot Pipe => _pipe;

        /// <summary>Which way is up for the craft: straight up on the road, off the wall in a pipe.</summary>
        public Vector3 WayUp => PipeShare > 0.0f ? Blend(Vector3.Up, _pipe.Up, PipeShare) : Vector3.Up;

        private const float SlowSlide = 0.8f;  // how much of the grip across the pipe a slow car loses
        private const float LeastPull = 0.5f;  // of gravity, for a slow car on the upper half: nearly level there, but it shouldn't hang about
        private const float GuideSpeed = 24.0f; // m/s, the fastest a car is eased back from the edge on the way in, where the sides are low

        private const float FallRoll = 4.0f;    // radians a second, the fastest it rolls upright after falling out

        private IceRun _pipeRun;   // the pipe the craft is in
        private int _pipeNear = -1;
        private PipeSpot _pipe;
        private float _pipeStick = 1.0f; // 1 at speed, 0 when slow enough to slide down
        private Vector3 _pipeTurn;       // how fast the wall's direction changes under the craft, per second
        private float _pipeBend;         // how fast the wall's lanes turn under the craft where it unrolls, radians a second, left positive
        private float _pipeCarried;      // and how much of the craft's turning came from that last tick

        private static Vector3 Blend(Vector3 a, Vector3 b, float share)
        {
            Vector3 v = a.Lerp(b, share);
            return v.LengthSquared() > 0.01f ? v.Normalized() : b;
        }

        /// <summary>Finds the craft's place in the pipe, and swaps gravity for the pipe's own pull.</summary>
        private void FindPipe(CraftTuning t, Vector3 velocity, float dt)
        {
            SincePipe = InPipe ? 0.0f : SincePipe + dt;
            PipeShare = 0.0f;
            _pipeBend = 0.0f;
            if (_pipeRun == null) return;
            Vector3 at = GlobalPosition;
            if (!_pipeRun.Find(at, ref _pipeNear, out _pipe))
            {
                _pipeRun = null;
                _pipeNear = -1;
                return;
            }

            PipeShare = _pipe.Hold;
            int near = _pipeNear;
            bool goesOn = _pipeRun.Find(at + velocity * dt, ref near, out PipeSpot next);
            _pipeTurn = goesOn ? (next.Up - _pipe.Up) / dt : Vector3.Zero;
            if (goesOn && _pipe.Unrolling) _pipeBend = -(next.Along - _pipe.Along).Dot(_pipe.Across) / dt;
            float speed = velocity.Length();
            _pipeStick = Mathf.SmoothStep(t.PipeHoldSpeed * 0.4f, t.PipeHoldSpeed, speed);
            if (PipeShare <= 0.0f) return;

            // Gravity as the engine pulls, and as it should be here: all of it into the wall, plus what a hill along
            // the pipe gives, plus the pull down round the wall on a slow car.
            Vector3 gravity = Vector3.Down * t.Gravity, along = _pipe.Along * gravity.Dot(_pipe.Along);
            float round = gravity.Dot(_pipe.Across);
            if (_pipe.Up.Y < 0.0f) round = -Mathf.Sign(_pipe.S) * Mathf.Max(Mathf.Abs(round), LeastPull * t.Gravity);
            Vector3 wanted = _pipe.Up * -t.Gravity + along + _pipe.Across * round * (1.0f - _pipeStick);
            ApplyCentralForce((wanted - gravity) * PipeShare * Mass);
        }

        /// <summary>How fast to turn a craft that fell out of a pipe or flew off an ice run, so that it is the right way up well before it lands, from upside down too.</summary>
        private Vector3 RollUpright(Vector3 up, Vector3 wayUp)
        {
            float apart = up.AngleTo(wayUp);
            Vector3 axis = apart > 3.0f ? GlobalTransform.Basis.Z : up.Cross(wayUp);
            return axis.LengthSquared() < 1e-6f ? Vector3.Zero : axis.Normalized() * Mathf.Min(apart * 5.0f, FallRoll);
        }

        /// <summary>The share of its grip a slow car loses up on the wall, so that it slides down. None at the bottom.</summary>
        private float SlowInPipe => PipeShare * (1.0f - _pipeStick) * SlowSlide * Mathf.Clamp(1.5f * (1.0f - _pipe.Up.Y), 0.0f, 1.0f);

        /// <summary>What the road under the craft faces: what the pads feel, or the true curve of a pipe.</summary>
        private Vector3 RoadNormal(Vector3 felt) => PipeShare > 0.0f ? Blend(felt.Normalized(), _pipe.Up, PipeShare) : felt.Normalized();

        /// <summary>
        /// Turns the way the craft goes along with the wall where a pipe unrolls, so that straight on stays straight on along
        /// its lanes and steering works as on any straight. Returns the new velocity.
        /// </summary>
        private Vector3 GoWithPipe(Vector3 velocity, Vector3 normal, float dt) => _pipeBend == 0.0f ? velocity : velocity.Rotated(normal, _pipeBend * PipeShare * dt);

        /// <summary>
        /// Keeps the craft off the edge where a pipe starts, while its sides are still low. No speed is lost.
        /// Returns the new velocity.
        /// </summary>
        private Vector3 KeepOffEdge(Vector3 velocity, float dt)
        {
            float over = OverEdge();
            if (over <= 0.0f) return velocity;
            float side = Mathf.Sign(_pipe.S), now = velocity.Dot(_pipe.Across) * side, wanted = -Mathf.Min(over * 3.0f, GuideSpeed);
            if (now <= wanted) return velocity;
            float speed = velocity.Length();
            velocity += _pipe.Across * side * (wanted - now) * (1.0f - Mathf.Exp(-10.0f * dt));
            return velocity.LengthSquared() > 1.0f ? velocity.Normalized() * speed : velocity;
        }

        /// <summary>Metres the craft is past where it should be on the wall, on the way into a pipe.</summary>
        private float OverEdge()
        {
            return _pipeRun == null || _pipe.Unrolling ? 0.0f : Mathf.Abs(_pipe.S) - _pipe.Limit;
        }

        /// <summary>Extra turn (radians a second): turns the nose in from the edge on the way in.</summary>
        private float PipeNose(Vector3 nose, Vector3 normal, float speed)
        {
            float over = OverEdge();
            if (over <= 0.0f || nose.Dot(_pipe.Along) < 0.2f) return 0.0f;
            Vector3 way = _pipe.Along * Mathf.Max(speed, 10.0f) - _pipe.Across * Mathf.Sign(_pipe.S) * Mathf.Min(over * 3.0f, GuideSpeed);
            return 5.0f * nose.SignedAngleTo(way, normal);
        }

        /// <summary>Moves a point toward the middle of the pipe the craft is in, if it is nearer than `room` metres to its wall. For the camera.</summary>
        public Vector3 KeepInPipe(Vector3 at, float room)
        {
            int near = _pipeNear;
            if (!InPipe || _pipeRun == null || !_pipeRun.Find(at, ref near, out PipeSpot spot) || spot.Off >= room) return at;
            return at + spot.Up * (room - spot.Off);
        }
    }
}
