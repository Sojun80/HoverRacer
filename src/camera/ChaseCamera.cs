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
        private const float FallRoll = 3.0f;   // radians a second, how fast the view comes upright after a fall out of a pipe
        private const float PipeRoom = 1.3f;   // and off the wall of a pipe
        private const float WallMargin = 0.6f; // metres the camera stays off a wall when it drops back

        public HoverCraft Target { get; set; }

        private Vector3 _lastTargetPosition;
        private Vector3 _direction = Vector3.Forward;
        private bool _hasPosition;
        private float _boostView, _boostEase; // 0 to 1, how much of the boost view is on, and the value it follows
        private float _padView, _padEase;     // the same for a boost pad
        private float _room = 1.0f;           // how much of the way further back is free of walls
        private float _shake;                 // seconds left of the little shake as a boost starts
        private float _jolt;                  // and of the bigger one as the car hits something soft
        private bool _wasBoosting;
        private const float ShakeTime = 0.3f, JoltTime = 0.45f;

        /// <summary>A short shake, for hitting a snowman. How big is hit_shake in craft.cfg.</summary>
        public void Jolt() { _jolt = JoltTime; }

        /// <summary>0 to 1: how much of the boost view is on, for the streaks at the edges of the screen.</summary>
        public float BoostView => Mathf.Max(_boostView, 0.5f * _padView);
        private Vector3 _place;           // where it would be with nothing in the way
        private float _reach = 1.0f;      // how much of the way back to there it is, less than 1 beside a tree
        private Vector3 _up = Vector3.Up; // leans with the craft on the wall of an ice run
        private Vector3 _level = Vector3.Up; // what the view turns about: straight up, or off the wall in a pipe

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
            WidenForBoost(t, (float)delta);

            Transform3D craft = Target.GetGlobalTransformInterpolated();

            // Snap instead of swooping across the map after a restart.
            bool snap = !_hasPosition || craft.Origin.DistanceTo(_lastTargetPosition) > SnapDistance;
            RollWithPipe(t, snap, (float)delta);
            Vector3 nose = Flatten(-craft.Basis.Z, _direction);

            // Aim partly along the direction of travel (velocity_follow) and let the
            // camera swing round a little behind the craft (turn_sharpness), so a
            // slide shows as the craft turning sideways on screen.
            Vector3 velocity = Target.LinearVelocity;
            float speedScale = Mathf.Clamp(velocity.Length() / 10.0f, 0.0f, 1.0f);
            Vector3 travel = Flatten(velocity, nose);
            Vector3 wanted = nose.Lerp(travel, t.CameraVelocityFollow * speedScale);
            wanted = wanted.LengthSquared() > 0.0001f ? wanted.Normalized() : nose;

            _lastTargetPosition = craft.Origin;
            _hasPosition = true;

            float turnBlend = snap ? 1.0f : 1.0f - Mathf.Exp(-t.CameraTurnSharpness * (float)delta);
            // Turn by yaw angle on the ground plane, or the wall's in a pipe (robust, no slerp edge cases).
            _direction = _direction.Rotated(_level, _direction.SignedAngleTo(wanted, _level) * turnBlend).Normalized();
            Vector3 forward = _direction;

            LeanWithRun(craft.Basis.Y, t, snap, (float)delta);
            Vector3 desired = craft.Origin - forward * t.CameraDistance + _up * t.CameraHeight;
            // The smooth follow trails the craft by speed / follow_sharpness metres,
            // which at 300 km/h pushed the camera out to about 16 m. Leading the
            // target by part of that (speed_catch_up) keeps the car a sensible size.
            Vector3 flatVelocity = velocity - _level * velocity.Dot(_level);
            desired += flatVelocity * (t.CameraSpeedCatchUp / Mathf.Max(t.CameraFollowSharpness, 0.1f));
            Vector3 lookAt = craft.Origin + forward * t.CameraLookAhead;

            float blend = snap ? 1.0f : 1.0f - Mathf.Exp(-t.CameraFollowSharpness * (float)delta);
            _place = _place.Lerp(desired, blend);
            _place = Target.KeepInPipe(_place, PipeRoom);
            Vector3 place = Target.KeepInPipe(DropBack(craft.Origin, forward, t, snap, (float)delta), PipeRoom);
            GlobalTransform = new Transform3D(Basis.Identity, KeepOutOfTrees(craft.Origin, place, snap, (float)delta)).LookingAt(lookAt, _up);
        }

        /// <summary>
        /// The view widens as a boost comes on, in about a quarter of a second, and settles back in about one.
        /// Drift boosts and pads do less of it. Two steps after each other, so neither end is a jolt, and boosts that
        /// follow each other closely run into one.
        /// </summary>
        private void WidenForBoost(CraftTuning t, float delta)
        {
            void Ease(ref float ease, ref float view, float to)
            {
                float rate = to > view ? 13.0f : 3.5f;
                ease = Mathf.Lerp(ease, to, 1.0f - Mathf.Exp(-rate * delta));
                view = Mathf.Lerp(view, ease, 1.0f - Mathf.Exp(-rate * delta));
            }

            bool boosting = Target.Energy.Boosting;
            Ease(ref _boostEase, ref _boostView, boosting ? 1.0f : 0.6f * Target.DriftBoostShare);
            Ease(ref _padEase, ref _padView, Target.IsPadBoosting ? 1.0f : 0.0f);
            Fov = Mathf.Min(t.CameraFov + Mathf.Max(t.Energy.FovKick * _boostView, t.Pads.FovKick * _padView), 130.0f);
            _shake = boosting && !_wasBoosting && _boostView < 0.3f ? ShakeTime : Mathf.Max(0.0f, _shake - delta);
            _wasBoosting = boosting;
        }

        /// <summary>Its place, further back and a little lower while boosting, as far as there is room before a wall.</summary>
        private Vector3 DropBack(Vector3 car, Vector3 forward, CraftTuning t, bool snap, float delta)
        {
            Vector3 extra = (-forward * t.CameraBoostBack - _up * t.CameraBoostDrop) * BoostView;
            float room = 1.0f;
            if (extra.LengthSquared() > 0.0025f)
            {
                Vector3 full = -forward * (t.CameraBoostBack + WallMargin) - _up * t.CameraBoostDrop;
                SolidRay wall = SolidRay.Cast(this, _place, _place + full, TrackBuilder.WallLayer | TrackBuilder.RoadLayer);
                if (wall.Hit) room = Mathf.Clamp((wall.Position.DistanceTo(_place) - WallMargin) / full.Length(), 0.0f, 1.0f);
            }

            float most = Mathf.Min(1.0f, room / Mathf.Max(BoostView, 0.01f));
            _room = snap || most < _room ? most : Mathf.Lerp(_room, most, 1.0f - Mathf.Exp(-3.0f * delta)); // in at once, out slowly
            Vector3 at = _place + extra * _room;
            if (_shake > 0.0f)
            {
                float left = _shake / ShakeTime, run = (ShakeTime - _shake) * Mathf.Tau;
                at += (_up * Mathf.Sin(run * 11.0f) + forward.Cross(_up) * 0.6f * Mathf.Sin(run * 8.0f)) * (t.CameraBoostShake * left * left);
            }

            if (_jolt > 0.0f)
            {
                _jolt = Mathf.Max(0.0f, _jolt - delta);
                float left = _jolt / JoltTime, run = (JoltTime - _jolt) * Mathf.Tau;
                at += (_up * Mathf.Sin(run * 9.0f) + forward.Cross(_up) * 0.7f * Mathf.Sin(run * 7.0f + 0.6f)) * (t.CameraHitShake * left * left);
            }

            return at;
        }

        /// <summary>
        /// Where the camera goes: its place, or closer to the car when a trunk is in the way.
        /// In quickly, back out slowly, and never inside the bark.
        /// </summary>
        private Vector3 KeepOutOfTrees(Vector3 car, Vector3 place, bool snap, float delta)
        {
            CameraTrunks trunks = CameraTrunks.Current;
            float free = trunks?.FreeShare(car, place) ?? 1.0f;
            _reach = snap ? free : Mathf.Lerp(_reach, free, 1.0f - Mathf.Exp(-(free < _reach ? 9.0f : 3.0f) * delta));
            if (free >= 1.0f && _reach > 0.999f) _reach = 1.0f;
            if (_reach >= 1.0f) return place;
            Vector3 At(float share) => new Vector3(Mathf.Lerp(car.X, place.X, share), place.Y, Mathf.Lerp(car.Z, place.Z, share));
            if (free < _reach && trunks.Inside(At(_reach))) _reach = free;
            return At(_reach);
        }

        /// <summary>
        /// Up on the wall of an ice run the camera leans part of the way with the craft
        /// (run_tilt), so you feel the wall under you but can still tell which way is down.
        /// </summary>
        private void LeanWithRun(Vector3 craftUp, CraftTuning t, bool snap, float delta)
        {
            if (_level != Vector3.Up)
            {
                _up = _level; // in a pipe it already rolls all the way over with the wall
                return;
            }

            float share = t.CameraRunTilt * Target.RunShare;
            Vector3 wanted = share > 0.01f ? Vector3.Up.Lerp(craftUp, share).Normalized() : Vector3.Up;
            _up = snap || (share <= 0.01f && _up.Dot(Vector3.Up) > 0.9999f) ? wanted : _up.Lerp(wanted, 1.0f - Mathf.Exp(-6.0f * delta)).Normalized();
        }

        /// <summary>
        /// In a pipe the whole view rolls with the wall under the car, so the road stays at the bottom of the screen
        /// upside down too. It follows a moment behind (pipe_roll), which is what lets you see the car roll.
        /// </summary>
        private void RollWithPipe(CraftTuning t, bool snap, float delta)
        {
            Vector3 wanted = Target.WayUp, before = _level;
            float apart = before.AngleTo(wanted);
            if (snap || apart < 0.0005f) _level = wanted;
            else
            {
                // Straight over to the other side of the pipe there are two ways round: roll about the way it looks.
                Vector3 axis = apart > 3.1f ? _direction : before.Cross(wanted).Normalized();
                float roll = apart * (1.0f - Mathf.Exp(-t.CameraPipeRoll * delta));
                apart = Target.PipeShare > 0.0f ? roll : Mathf.Min(roll, FallRoll * delta); // out of a pipe and falling: no faster than the eye can follow
                _level = before.Rotated(axis, apart).Normalized();
                _direction = _direction.Rotated(axis, apart); // carried round with it, so rolling over never swings the view sideways
            }

            if (_level == before) return;
            _direction = (_direction - _level * _direction.Dot(_level)).Normalized();
        }

        private Vector3 Flatten(Vector3 v, Vector3 fallback)
        {
            v -= _level * v.Dot(_level);
            return v.LengthSquared() > 0.01f ? v.Normalized() : fallback;
        }
    }
}
