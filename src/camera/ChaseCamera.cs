using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Follows behind the craft. Runs every rendered frame and reads the craft's
    /// interpolated transform, so it stays smooth at any frame rate. It moves in closer
    /// rather than into a tree: see CameraTrunks.
    /// </summary>
    public partial class ChaseCamera : Camera3D
    {
        private const float SnapDistance = 40.0f;

        public HoverCraft Target { get; set; }

        private Vector3 _lastTargetPosition;
        private Vector3 _direction = Vector3.Forward;
        private bool _hasPosition;
        private float _boostView; // 0 to 1, how far the view has widened for the energy boost
        private float _padView;   // the same for a boost pad
        private Vector3 _place;           // where it would be with nothing in the way
        private float _reach = 1.0f;      // how much of the way back to there it is, less than 1 beside a tree
        private Vector3 _up = Vector3.Up; // leans with the craft on the wall of an ice run

        public override void _Ready()
        {
            PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
            Current = true;
            Near = 0.1f;
            Far = 4000.0f;
        }

        public override void _Process(double delta)
        {
            if (Target == null)
            {
                return;
            }

            CraftTuning t = Target.Tuning;
            // The view widens fast as the energy boost or a pad comes on and settles back slower.
            bool boosting = Target.Energy.Boosting;
            _boostView = Mathf.Lerp(_boostView, boosting ? 1.0f : 0.0f, 1.0f - Mathf.Exp(-(boosting ? 7.0f : 3.0f) * (float)delta));
            _padView = Mathf.Lerp(_padView, Target.IsPadBoosting ? 1.0f : 0.0f, 1.0f - Mathf.Exp(-(Target.IsPadBoosting ? 9.0f : 3.0f) * (float)delta));
            Fov = Mathf.Min(t.CameraFov + t.Energy.FovKick * _boostView + t.Pads.FovKick * _padView, 130.0f);

            Transform3D craft = Target.GetGlobalTransformInterpolated();
            Vector3 nose = Flatten(-craft.Basis.Z, Vector3.Forward);

            // Aim partly along the direction of travel (velocity_follow) and let the
            // camera swing round a little behind the craft (turn_sharpness), so a
            // slide shows as the craft turning sideways on screen.
            Vector3 velocity = Target.LinearVelocity;
            float speedScale = Mathf.Clamp(velocity.Length() / 10.0f, 0.0f, 1.0f);
            Vector3 travel = Flatten(velocity, nose);
            Vector3 wanted = nose.Lerp(travel, t.CameraVelocityFollow * speedScale);
            wanted = wanted.LengthSquared() > 0.0001f ? wanted.Normalized() : nose;

            // Snap instead of swooping across the map after a restart.
            bool snap = !_hasPosition || craft.Origin.DistanceTo(_lastTargetPosition) > SnapDistance;
            _lastTargetPosition = craft.Origin;
            _hasPosition = true;

            float turnBlend = snap ? 1.0f : 1.0f - Mathf.Exp(-t.CameraTurnSharpness * (float)delta);
            // Turn by yaw angle on the flat ground plane (robust, no slerp edge cases).
            float currentYaw = Mathf.Atan2(_direction.X, _direction.Z);
            float wantedYaw = Mathf.Atan2(wanted.X, wanted.Z);
            float newYaw = currentYaw + Mathf.AngleDifference(currentYaw, wantedYaw) * turnBlend;
            _direction = new Vector3(Mathf.Sin(newYaw), 0.0f, Mathf.Cos(newYaw));
            Vector3 forward = _direction;

            LeanWithRun(craft.Basis.Y, t, snap, (float)delta);
            Vector3 desired = craft.Origin - forward * t.CameraDistance + _up * t.CameraHeight;
            // The smooth follow trails the craft by speed / follow_sharpness metres,
            // which at 300 km/h pushed the camera out to about 16 m. Leading the
            // target by part of that (speed_catch_up) keeps the car a sensible size.
            Vector3 flatVelocity = new Vector3(velocity.X, 0.0f, velocity.Z);
            desired += flatVelocity * (t.CameraSpeedCatchUp / Mathf.Max(t.CameraFollowSharpness, 0.1f));
            Vector3 lookAt = craft.Origin + forward * t.CameraLookAhead;

            float blend = snap ? 1.0f : 1.0f - Mathf.Exp(-t.CameraFollowSharpness * (float)delta);
            _place = _place.Lerp(desired, blend);
            GlobalTransform = new Transform3D(Basis.Identity, KeepOutOfTrees(craft.Origin, snap, (float)delta)).LookingAt(lookAt, _up);
        }

        /// <summary>
        /// Where the camera goes: its place, or closer to the car when a trunk is in the way.
        /// In quickly, back out slowly, and never inside the bark.
        /// </summary>
        private Vector3 KeepOutOfTrees(Vector3 car, bool snap, float delta)
        {
            CameraTrunks trunks = CameraTrunks.Current;
            float free = trunks?.FreeShare(car, _place) ?? 1.0f;
            _reach = snap ? free : Mathf.Lerp(_reach, free, 1.0f - Mathf.Exp(-(free < _reach ? 9.0f : 3.0f) * delta));
            if (free >= 1.0f && _reach > 0.999f) _reach = 1.0f;
            if (_reach >= 1.0f) return _place;
            Vector3 At(float share) => new Vector3(Mathf.Lerp(car.X, _place.X, share), _place.Y, Mathf.Lerp(car.Z, _place.Z, share));
            if (free < _reach && trunks.Inside(At(_reach))) _reach = free;
            return At(_reach);
        }

        /// <summary>
        /// Up on the wall of an ice run the camera leans part of the way with the craft
        /// (run_tilt), so you feel the wall under you but can still tell which way is down.
        /// </summary>
        private void LeanWithRun(Vector3 craftUp, CraftTuning t, bool snap, float delta)
        {
            float share = t.CameraRunTilt * Target.RunShare;
            Vector3 wanted = share > 0.01f ? Vector3.Up.Lerp(craftUp, share).Normalized() : Vector3.Up;
            _up = snap || (share <= 0.01f && _up.Dot(Vector3.Up) > 0.9999f) ? wanted : _up.Lerp(wanted, 1.0f - Mathf.Exp(-6.0f * delta)).Normalized();
        }

        private static Vector3 Flatten(Vector3 v, Vector3 fallback)
        {
            v.Y = 0.0f;
            return v.LengthSquared() > 0.01f ? v.Normalized() : fallback;
        }
    }
}
