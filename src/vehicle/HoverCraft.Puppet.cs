using Godot;

namespace HoverRacer
{
    /// <summary>
    /// A car that another PC runs. It isn't simulated here: it is shown where that PC last
    /// said it was, moved on by its speed to where it should be now. When fresh word
    /// comes and the guess was a little off, it eases across instead of jumping.
    /// </summary>
    public partial class HoverCraft
    {
        private const float LongestGuess = 0.4f; // seconds to carry on without word before stopping
        private const float EaseRate = 9.0f;     // per second
        private const float JumpDistance = 12.0f;

        private sealed class ShownControls : CarControls
        {
            public override void Update(HoverCraft craft, double delta) { }
            public void Show(float throttle) { Throttle = throttle; }
        }

        private bool _puppet, _told;
        private CarState _word;         // the last thing heard
        private double _wordTime;       // race time it was true at
        private double _now;            // race time now
        private Vector3 _offBy;         // how far the shown place is from the guess
        private Quaternion _turnOffBy = Quaternion.Identity;
        private ShownControls _shown;

        /// <summary>True for a car another PC runs.</summary>
        public bool IsPuppet => _puppet;
        /// <summary>Seconds since the word it is being shown by.</summary>
        public double WordAge => _now - _wordTime;

        /// <summary>Make this a car that another PC runs. Can't be undone.</summary>
        public void BecomePuppet()
        {
            _puppet = true;
            Controls = _shown = new ShownControls();
            CollisionLayer = CollisionMask = 0;
            FreezeMode = FreezeModeEnum.Static;
            Freeze = true;
        }

        /// <summary>Put it on its starting spot, waiting for word.</summary>
        public void ResetPuppet(Transform3D spot)
        {
            _told = false;
            _word = default;
            _offBy = Vector3.Zero;
            _turnOffBy = Quaternion.Identity;
            GlobalTransform = spot;
            LinearVelocity = AngularVelocity = Vector3.Zero;
            ResetPhysicsInterpolation();
        }

        /// <summary>Word from the PC that runs it, true at that race time. Late or doubled word is ignored.</summary>
        public void Tell(CarState state, double raceTime)
        {
            if (_told && raceTime <= _wordTime)
            {
                return;
            }

            Transform3D shown = GlobalTransform;
            bool first = !_told;
            _told = true;
            _word = state;
            _wordTime = raceTime;
            Transform3D guess = Guess();
            _offBy = shown.Origin - guess.Origin;
            _turnOffBy = (shown.Basis.GetRotationQuaternion() * guess.Basis.GetRotationQuaternion().Inverse()).Normalized();
            if (first || _offBy.Length() > JumpDistance)
            {
                _offBy = Vector3.Zero;
                _turnOffBy = Quaternion.Identity;
                GlobalTransform = guess;
                ResetPhysicsInterpolation();
            }
        }

        public void SetRaceTime(double now)
        {
            _now = now;
        }

        /// <summary>Where it should be now, going by the last word.</summary>
        private Transform3D Guess()
        {
            float age = Mathf.Clamp((float)(_now - _wordTime), 0.0f, LongestGuess);
            Vector3 spin = _word.Spin;
            float turn = spin.Length() * age;
            Quaternion turned = turn > 0.0001f ? new Quaternion(spin.Normalized(), turn) : Quaternion.Identity;
            // Its path bends as it turns: on average by half the turn so far.
            Quaternion half = turn > 0.0001f ? new Quaternion(spin.Normalized(), turn * 0.5f) : Quaternion.Identity;
            return new Transform3D(new Basis((turned * _word.Turn).Normalized()), _word.Position + half * _word.Velocity * age);
        }

        private void PuppetTick(float dt)
        {
            if (!_told)
            {
                UpdateJetLights(dt);
                return;
            }

            float keep = Mathf.Exp(-EaseRate * dt);
            _offBy *= keep;
            _turnOffBy = Quaternion.Identity.Slerp(_turnOffBy, keep).Normalized();
            Transform3D guess = Guess();
            GlobalTransform = new Transform3D(new Basis((_turnOffBy * guess.Basis.GetRotationQuaternion()).Normalized()), guess.Origin + _offBy);
            bool stale = WordAge > LongestGuess;
            Vector3 velocity = stale ? Vector3.Zero : _word.Velocity;
            LinearVelocity = velocity;
            AngularVelocity = stale ? Vector3.Zero : _word.Spin;

            // What the HUD, the sound and the lights read.
            float speed = velocity.Length();
            SpeedKmh = speed * 3.6f;
            SlipAngleDeg = _word.Slip;
            IsDrifting = (_word.Flags & CarState.FlagDrift) != 0;
            BoostChargeLevel = _word.Charge;
            GroundedRays = 4;
            _shown.Show(_word.Throttle / 255.0f);
            Energy.Show(_word.Energy / 255.0f, (_word.Flags & CarState.FlagEnergy) != 0);
            bool boost1 = (_word.Flags & CarState.FlagBoost1) != 0, boost2 = (_word.Flags & CarState.FlagBoost2) != 0;
            _boostFiredLevel = boost2 ? 2 : 1;
            _boostLength = 0.2f;
            _boostTimer = boost1 || boost2 ? 0.12f : 0.0f;
            _padTimer = (_word.Flags & CarState.FlagPad) != 0 ? 0.12f : 0.0f;
            _yawRate = _word.Spin.Dot(GlobalTransform.Basis.Y);
            UpdateVisualBank(speed, dt);
            for (int j = 0; j < 4; j++) _jetTargets[j] = 0.0f;
            float turning = Mathf.Clamp(Mathf.Abs(_yawRate) * speed / 60.0f, 0.0f, 1.0f);
            _jetTargets[_yawRate < 0.0f ? JetFL : JetFR] = turning;
            _jetTargets[_yawRate < 0.0f ? JetRL : JetRR] = turning;
            UpdateJetLights(dt);
        }

        /// <summary>This car as the other PCs should be told about it.</summary>
        public CarState State(byte car, LapTimer laps, bool untouchable)
        {
            byte flags = 0;
            if (IsDrifting) flags |= CarState.FlagDrift;
            if (IsDriftBoosting) flags |= _boostFiredLevel == 2 ? CarState.FlagBoost2 : CarState.FlagBoost1;
            if (Energy.Boosting) flags |= CarState.FlagEnergy;
            if (IsPadBoosting) flags |= CarState.FlagPad;
            if (untouchable) flags |= CarState.FlagUntouchable;
            if (laps.OnAlternateRoute) flags |= CarState.FlagBranch;
            return new CarState
            {
                Car = car,
                Flags = flags,
                Position = GlobalPosition,
                Velocity = LinearVelocity,
                Spin = AngularVelocity,
                Turn = GlobalTransform.Basis.GetRotationQuaternion(),
                Throttle = (byte)Mathf.RoundToInt(255.0f * Mathf.Clamp(Controls.Throttle, 0.0f, 1.0f)),
                Energy = (byte)Mathf.RoundToInt(255.0f * Energy.Level),
                Charge = (byte)BoostChargeLevel,
                Slip = (sbyte)Mathf.Clamp(Mathf.RoundToInt(SlipAngleDeg), -90, 90),
                Lap = (byte)Mathf.Clamp(laps.Lap, 0, 255),
                Index = (ushort)laps.Index,
                BranchIndex = (ushort)laps.BranchIndex,
                Distance = laps.Distance,
            };
        }
    }
}
