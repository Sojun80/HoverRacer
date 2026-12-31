using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Slick ice, and ice runs whose walls you ride up. The hover pads already push
    /// straight off whatever is under them, so a curved wall turns the craft by
    /// itself: fast, it climbs until the wall leans as much as the bend asks for;
    /// slower, gravity brings it back down. All that is different here is low grip
    /// and a nose that swings round to follow the way it is going.
    /// </summary>
    public partial class HoverCraft
    {
        /// <summary>How much of the craft is over slick ice, and over an ice run (0 to 1 each).</summary>
        public float IceShare { get; private set; }
        public float RunShare { get; private set; }

        /// <summary>True while the pads are on an ice run, however far it leans.</summary>
        public bool OnIceRun => RunShare > 0.5f && GroundedRays >= 2;

        /// <summary>Flying after going over the top of an ice run, until it touches down.</summary>
        public bool ThrownOff => _offRun > ThrownAfter;

        private const float ThrownAfter = 0.2f; // seconds in the air: less than that is a bump
        private const float OverTheTop = 0.4f;  // seconds the pads may brush the snow behind the wall on the way over it
        private float _sinceRun = 999.0f;       // seconds since the pads last felt an ice run that is open at the top
        private bool _wentOver;                 // it left the ground just after that
        private float _offRun;                  // and seconds in the air since

        private void WatchForThrow(int grounded, int runRays, float dt)
        {
            _sinceRun = runRays > 0 && _run != null && _run.Open ? 0.0f : _sinceRun + dt;
            if (grounded > 0) _wentOver = _sinceRun < OverTheTop;
            _offRun = grounded == 0 && _wentOver ? _offRun + dt : 0.0f;
        }

        private void UpdateIce(float iceRays, float runRays, float share, float blend)
        {
            IceShare = Mathf.Lerp(IceShare, iceRays * share, blend);
            RunShare = Mathf.Lerp(RunShare, runRays * share, blend);
        }

        /// <summary>Grip and engine pull on ice, as a share of normal.</summary>
        private (float accel, float grip) IceEffect(CraftTuning t)
        {
            float flat = Mathf.Max(IceShare - RunShare, 0.0f);
            return (1.0f - flat * (1.0f - t.IceAccel), 1.0f - flat * (1.0f - t.IceGrip) - RunShare * (1.0f - t.RunGrip));
        }

        private IceRun _run; // the ice run under the craft, if any
        private int _runNear = -1;

        /// <summary>
        /// An ice run carries the craft along: speed across it (up or down the wall) turns
        /// into speed along it, so the craft settles on its line instead of shooting up and
        /// over the edge. No speed is lost or won. On an open run it lets go of a car that steers
        /// up the wall. Returns the new velocity.
        /// </summary>
        private Vector3 CarryAlong(CraftTuning t, Vector3 velocity, Vector3 normal, float dt)
        {
            if (_run == null || RunShare < 0.01f) return velocity;
            Vector3 along = _run.Along(GlobalPosition, ref _runNear);
            along = (along - normal * along.Dot(normal)).Normalized();
            _runAlong = along;
            Vector3 off = normal * velocity.Dot(normal), flat = velocity - off;
            float forward = flat.Dot(along);
            Vector3 across = flat - along * forward;
            float up = _run.Open && across.Y > 0.0f ? Mathf.Max(Controls.Steer * Mathf.Sign(along.Cross(normal).Y), 0.0f) : 0.0f; // steering on up the wall
            across *= Mathf.Exp(-t.RunCarry * (1.0f - up * t.RunLetGo) * RunShare * dt);
            if (Mathf.Abs(forward) < 5.0f) return velocity;
            forward = Mathf.Sign(forward) * Mathf.Sqrt(Mathf.Max(flat.LengthSquared() - across.LengthSquared(), 0.0f));
            return off + across + along * forward;
        }

        private Vector3 _runAlong;
        private Vector3 _runTurn; // how fast the wall under the craft is turning, radians a second

        /// <summary>
        /// Up on the wall of a bend the surface itself turns under the craft. The pads damp
        /// any turning, so left alone the nose would lag and dip toward the ice. This lets
        /// them damp only what differs from the wall, and turns the craft along with it.
        /// </summary>
        private Vector3 TurnWithRun(CraftTuning t, Vector3 normalChange, Vector3 angularVelocity, float dt)
        {
            float share = Mathf.Max(RunShare, PipeShare);
            if (share < 0.01f)
            {
                _runTurn = Vector3.Zero;
                return angularVelocity;
            }

            _runTurn = _runTurn.Lerp(_smoothNormal.Cross(normalChange) * share, 1.0f - Mathf.Exp(-dt / 0.05f));
            AngularVelocity = angularVelocity + _runTurn * t.AngularDamp * dt;
            return AngularVelocity;
        }


        /// <summary>Extra turn (radians a second) that keeps the nose pointing along an ice run.</summary>
        private float FollowRun(CraftTuning t, Vector3 nose, Vector3 normal, bool drift)
        {
            if (_run == null || drift || nose.Dot(_runAlong) < 0.2f) return 0.0f;
            return RunShare * t.RunFollow * nose.SignedAngleTo(_runAlong, normal);
        }
    }
}
