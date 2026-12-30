using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Driving in a pipe, up the walls and over the ceiling. Inside one, down is toward the wall under the car
    /// instead of toward the ground, so at speed it drives the same all the way round. A slow car is let go gently:
    /// it slides round the wall to the bottom, belly to the wall the whole way, and never drops off the ceiling.
    /// </summary>
    public partial class HoverCraft
    {
        /// <summary>How much a pipe holds the craft in place of gravity, 0 to 1.</summary>
        public float PipeShare { get; private set; }

        /// <summary>True in a pipe, whichever way up the craft is, and in the air in the middle of it too.</summary>
        public bool InPipe => PipeShare > 0.3f;

        /// <summary>Where the craft is in the pipe, while InPipe.</summary>
        public PipeSpot Pipe => _pipe;

        /// <summary>Which way is up for the craft: straight up on the road, off the wall in a pipe.</summary>
        public Vector3 WayUp => PipeShare > 0.0f ? Blend(Vector3.Up, _pipe.Up, PipeShare) : Vector3.Up;

        private const float SlowSlide = 0.8f;  // how much of the grip across the pipe a slow car loses
        private const float LeastPull = 0.5f;  // of gravity, for a slow car on the upper half: nearly level there, but it shouldn't hang about
        private const float GuideSpeed = 24.0f; // m/s, the fastest a car is eased down off the ceiling where it ends

        private IceRun _pipeRun;   // the pipe the craft is in
        private int _pipeNear = -1;
        private PipeSpot _pipe;
        private float _pipeStick = 1.0f; // 1 at speed, 0 when slow enough to slide down
        private Vector3 _pipeTurn;       // how fast the wall's direction changes under the craft, per second

        private static Vector3 Blend(Vector3 a, Vector3 b, float share)
        {
            Vector3 v = a.Lerp(b, share);
            return v.LengthSquared() > 0.01f ? v.Normalized() : b;
        }

        /// <summary>Finds the craft's place in the pipe, and swaps gravity for the pipe's own pull.</summary>
        private void FindPipe(CraftTuning t, Vector3 velocity, float dt)
        {
            PipeShare = 0.0f;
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
            _pipeTurn = _pipeRun.Find(at + velocity * dt, ref near, out PipeSpot next) ? (next.Up - _pipe.Up) / dt : Vector3.Zero;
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

        /// <summary>The share of its grip a slow car loses up on the wall, so that it slides down. None at the bottom.</summary>
        private float SlowInPipe => PipeShare * (1.0f - _pipeStick) * SlowSlide * Mathf.Clamp(1.5f * (1.0f - _pipe.Up.Y), 0.0f, 1.0f);

        /// <summary>What the road under the craft faces: what the pads feel, or the true curve of a pipe.</summary>
        private Vector3 RoadNormal(Vector3 felt) => PipeShare > 0.0f ? Blend(felt.Normalized(), _pipe.Up, PipeShare) : felt.Normalized();

        /// <summary>
        /// Eases the craft down the wall in time, where the ceiling opens at the end of a pipe. No speed is lost.
        /// Returns the new velocity.
        /// </summary>
        private Vector3 EaseOffCeiling(Vector3 velocity, float dt)
        {
            float over = GuideOver();
            if (over <= 0.0f) return velocity;
            float side = Mathf.Sign(_pipe.S), now = velocity.Dot(_pipe.Across) * side, wanted = -Mathf.Min(over * 3.0f, GuideSpeed);
            if (now <= wanted) return velocity;
            float speed = velocity.Length();
            velocity += _pipe.Across * side * (wanted - now) * (1.0f - Mathf.Exp(-10.0f * dt));
            return velocity.LengthSquared() > 1.0f ? velocity.Normalized() * speed : velocity;
        }

        /// <summary>Metres the craft is past where it should be on the wall, looking a moment ahead.</summary>
        private float GuideOver()
        {
            return _pipeRun == null ? 0.0f : Mathf.Abs(_pipe.S) - _pipe.Limit;
        }

        /// <summary>Extra turn (radians a second) that points the nose down the wall while it is eased off the ceiling.</summary>
        private float GuideNose(Vector3 nose, Vector3 normal, float speed)
        {
            float over = GuideOver();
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
