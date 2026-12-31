using Godot;

namespace HoverRacer
{
    /// <summary>
    /// A hover craft. A RigidBody3D held up by four spring-damper
    /// "hover rays" at its corners, with our own arcade drive and steering
    /// (no stock vehicle physics). All numbers come from CraftTuning.
    /// </summary>
    public partial class HoverCraft : RigidBody3D
    {
        private static readonly Vector3 HullSize = new Vector3(2.0f, 0.5f, 4.0f);
        private static readonly float SlideDragDeadZone = Mathf.Sin(Mathf.DegToRad(3.0f));
        private const float VisualBankPerLateralG = 0.012f; // radians of lean per m/s^2 of turning
        private const float MaxVisualBank = 0.2f; // radians; more than this can dip the body's edge into a banked road
        private const float FallResetHeight = -30.0f;

        public CraftTuning Tuning { get; private set; } = new CraftTuning();

        /// <summary>Who drives it. The person at this PC unless told otherwise.</summary>
        public CarControls Controls { get; set; } = new PlayerControls();

        /// <summary>Which car it is.</summary>
        public CarProfile Profile { get; private set; } = CarProfile.Current;

        // Read by the HUD.
        public float SpeedKmh { get; private set; }
        public int GroundedRays { get; private set; }
        /// <summary>True when the hover rays are touching a track's road (not the open ground).</summary>
        public bool OnTrack { get; private set; }
        public float SlipAngleDeg { get; private set; }
        public bool IsDrifting { get; private set; }
        public float YawRateDeg => Mathf.RadToDeg(_yawRate);

        /// <summary>How hard each corner jet is firing, 0..1: front-left, front-right, rear-left, rear-right.</summary>
        public float[] JetLevels { get; } = new float[4];

        /// <summary>Extra top speed built by keeping momentum, m/s.</summary>
        public float MomentumBonus { get; private set; }

        /// <summary>Top speed change from the in-game keys, m/s (not saved).</summary>
        public float TopSpeedOffset { get; set; }

        /// <summary>Top speed before momentum: max_speed plus the key offset, m/s.</summary>
        public float BaseTopSpeed => Tuning.MaxSpeed + TopSpeedOffset;

        /// <summary>Top speed right now, including momentum, m/s.</summary>
        public float CurrentTopSpeed => BaseTopSpeed + MomentumBonus;

        /// <summary>The speed that fills the energy bar, km/h: a share of the fastest this car goes without a boost, so it follows the car's own numbers.</summary>
        public float FillSpeedKmh => (BaseTopSpeed + Tuning.MomentumMax) * Tuning.Energy.FastShare * 3.6f;

        /// <summary>Drift boost charged so far: 0 = none, 1 = small, 2 = big.</summary>
        public int BoostChargeLevel { get; private set; }

        /// <summary>True while a drift boost is pushing.</summary>
        public bool IsDriftBoosting => _boostTimer > 0.0f;

        /// <summary>The drift boost going now against the energy boost, 0 to 1, for how far the camera drops back.</summary>
        public float DriftBoostShare => IsDriftBoosting ? Mathf.Clamp(_boostPush / Mathf.Max(Tuning.Energy.Push, 1.0f), 0.0f, 1.0f) : 0.0f;

        /// <summary>True while any boost is on: from a drift, from energy or from a pad.</summary>
        public bool IsBoosting => IsDriftBoosting || Energy.Boosting || IsPadBoosting;

        /// <summary>The energy bar, spent by holding the boost button.</summary>
        public EnergyTank Energy { get; } = new EnergyTank();

        /// <summary>Seconds of real sliding in the current drift.</summary>
        public float BoostCharge => _boostCharge;

        private readonly RayCast3D[] _rays = new RayCast3D[4];
        private readonly bool[] _rayHit = new bool[4];
        private readonly float[] _rayDistance = new float[4];
        private Vector3 _smoothNormal = Vector3.Up;
        private Vector3 _prevSmoothNormal = Vector3.Up;
        private float _curveLoad;
        private bool _hadGround;
        private Node3D _visual;
        private Transform3D _startTransform;
        private bool _resetRequested;
        private bool _justReset;
        private bool _refillEnergy;
        private bool _teleportRequested;
        private Transform3D _teleportTarget;
        private float _yawRate;
        private float _driftDirection; // 0 = not drifting, otherwise the side the drift started on
        private float _bumpTimer = 999.0f;
        private float _visualBank;
        private float _bumpScale = 1.0f;
        private float _swapKickCooldown;
        private float _prevSlip;
        private readonly float[] _jetTargets = new float[4];
        private CraftModel _model;
        private float _engineThrottle;
        private const int JetFL = 0, JetFR = 1, JetRL = 2, JetRR = 3;
        private static readonly Color JetOn = new Color(0.3f, 0.95f, 1.0f);
        private float _flashTimer;
        private Vector3 _velocityBefore, _spinBefore; // at the start of the last tick
        private int _sinceSeam = 99;                  // ticks
        private float _sinceAir = 999.0f;             // since a pad was last out of reach of the ground
        private const float LandingTime = 0.6f;
        private float _boostCharge;
        private float _pulse;
        private float _boostTimer;
        private float _boostLength;
        private float _boostPush;
        private int _boostFiredLevel;
        private bool _wasDrifting;
        private float _prevPlanarSpeed = -1.0f;
        private float _pathTurnRate; // how fast the direction of travel is turning, radians/s, positive = left
        private static readonly Color BoostColor1 = new Color(1.0f, 0.16f, 0.0f);
        private static readonly Color BoostColor2 = new Color(0.9f, 0.05f, 1.0f);
        private static readonly Color EnergyColor = new Color(0.25f, 0.55f, 1.0f); // electric blue, apart from the drift boost's orange and pink
        private float _energyFlame;
        private bool _flashRight; // time since the last drift entry, for the visual bump

        public override void _Ready()
        {
            ContinuousCd = true; // keeps fast impacts from passing through thin walls
            Mass = 1000.0f;
            CanSleep = false;
            MaxContactsReported = 4; // IgnoreRoadSeams and the sounds need to hear what was hit
            ContinuousCd = true;
            AngularDampMode = DampMode.Replace;
            LinearDampMode = DampMode.Replace; // No hidden engine drag: max_speed in craft.cfg is the real top speed.
            LinearDamp = 0.0f;
            PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.1f, Bounce = 0.0f };
            CollisionLayer = _puppet ? 0 : TrackBuilder.CarLayer; // its own layer, so no car hovers on top of another
            CollisionMask = _puppet ? 0 : TrackBuilder.RoadLayer | TrackBuilder.WallLayer; // bump into track walls too
            _startTransform = GlobalTransform;
            AddToGroup(LooseItems.Cars);

            AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = HullSize } });
            BuildVisual();
            BuildRays();
            ApplyTuning(Tuning);
        }

        /// <summary>Swap in new tuning values (called when craft.cfg is reloaded).</summary>
        public void ApplyTuning(CraftTuning tuning)
        {
            Tuning = tuning;
            float defaultGravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity", 9.8f);
            GravityScale = tuning.Gravity / defaultGravity;
            AngularDamp = tuning.AngularDamp;
            Mass = tuning.Mass;
            foreach (RayCast3D ray in _rays)
            {
                if (ray != null)
                {
                    ray.TargetPosition = new Vector3(0.0f, -tuning.RayLength, 0.0f);
                }
            }
        }

        /// <summary>
        /// Held on the start line for the countdown: the craft still hovers, but
        /// it can't drive, steer, drift or slide, so throttle held early does nothing.
        /// The engine trails still follow the throttle, so you can rev it.
        /// </summary>
        public bool Held { get; set; }

        /// <summary>How much of the craft is over off-road ground, a puddle or drifted sand (0 to 1 each).</summary>
        public float OffRoadShare { get; private set; }
        public float WaterShare { get; private set; }
        public float SandShare { get; private set; }

        /// <summary>At least half the pads are off the road: the energy boost only gives its weak off-road push.</summary>
        public bool IsOffRoad => OffRoadShare >= 0.5f;

        /// <summary>The surface under the craft, for the HUD: "", "OFF ROAD", "WATER" or "SAND".</summary>
        public string SurfaceName => OffRoadShare > 0.5f ? "OFF ROAD" : (WaterShare > 0.5f ? "WATER" : (SandShare > 0.5f ? "SAND" : (_pipeRun != null ? "PIPE" : (IceShare > 0.5f ? (_run != null && _run.Steel ? "BOWL" : "ICE") : ""))));

        /// <summary>Top speed, acceleration and grip multipliers for the surface under the craft.</summary>
        private (float top, float accel, float grip, float slowdown) SurfaceEffect(CraftTuning t)
        {
            float top = 1.0f - OffRoadShare * (1.0f - t.OffRoadTopSpeed) - WaterShare * (1.0f - t.WaterTopSpeed) - SandShare * (1.0f - t.SandTopSpeed);
            float accel = 1.0f - OffRoadShare * (1.0f - t.OffRoadAccel) - WaterShare * (1.0f - t.WaterAccel) - SandShare * (1.0f - t.SandAccel);
            float grip = 1.0f - OffRoadShare * (1.0f - t.OffRoadGrip) - WaterShare * (1.0f - t.WaterGrip) - SandShare * (1.0f - t.SandGrip);
            float slowdown = OffRoadShare * t.OffRoadSlowdown + WaterShare * t.WaterSlowdown + SandShare * t.SandSlowdown;
            var ice = IceEffect(t);
            accel *= ice.accel;
            grip *= ice.grip;
            return (Mathf.Clamp(top, 0.1f, 1.0f), Mathf.Clamp(accel, 0.1f, 1.0f), Mathf.Clamp(grip, 0.05f, 1.0f), slowdown);
        }

        public void RequestReset()
        {
            _resetRequested = true;
        }

        /// <summary>Where R puts the craft back (the open floor's origin, or a track's start line).</summary>
        public void SetStartTransform(Transform3D start)
        {
            _startTransform = start;
        }

        /// <summary>Put the craft somewhere else, stopped (used for track respawns).</summary>
        public void RequestTeleport(Transform3D target)
        {
            _teleportTarget = target;
            _teleportRequested = true;
        }

        /// <summary>
        /// Change the car's speed from outside, for a knock from another car. It doesn't count
        /// as a crash, so it costs no boost or momentum.
        /// </summary>
        public void Shove(Vector3 change)
        {
            LinearVelocity += change;
            _velocityBefore += change;
            _prevPlanarSpeed = -1.0f;
        }

        public override void _IntegrateForces(PhysicsDirectBodyState3D state)
        {
            // Only used for the restart teleport, which must happen inside the physics step.
            if (_resetRequested || _teleportRequested)
            {
                state.Transform = _teleportRequested ? _teleportTarget : _startTransform;
                _refillEnergy = !_teleportRequested; // a restart refills it, a put-back after a fall doesn't
                _resetRequested = false;
                _teleportRequested = false;
                _justReset = true;
                state.LinearVelocity = Vector3.Zero;
                state.AngularVelocity = Vector3.Zero;
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            if (_puppet)
            {
                PuppetTick((float)delta);
                return;
            }

            Controls.Update(this, delta);
            if (_justReset)
            {
                _justReset = false;
                _driftDirection = 0.0f;
                CancelBoost();
                if (_refillEnergy)
                {
                    Energy.Refill(Tuning.Energy);
                }

                MomentumBonus = 0.0f;
                _pathTurnRate = 0.0f;
                _velocityBefore = _spinBefore = Vector3.Zero;
                OffRoadShare = WaterShare = SandShare = IceShare = RunShare = 0.0f;
                _pipeNear = -1;
                _sinceRun = 999.0f;
                _wentOver = false;
                _offRun = 0.0f;
                ResetPhysicsInterpolation(); // Don't smear the craft across the map after a restart.
            }

            if (Held)
            {
                // Keep it on the spot: only the hover springs move it (up and down).
                Vector3 v = LinearVelocity;
                Vector3 craftUp = GlobalTransform.Basis.Y.Normalized();
                LinearVelocity = craftUp * v.Dot(craftUp);
                Vector3 w = AngularVelocity;
                AngularVelocity = w - craftUp * w.Dot(craftUp);
            }

            IgnoreRoadSeams();
            FindPipe(Tuning, LinearVelocity, (float)delta);

            // Cap how fast the craft can roll or pitch. A hard hit on a wall at
            // speed could otherwise flip it onto its back; the hover springs and
            // banking still tilt it, just never violently.
            {
                Vector3 craftUp = GlobalTransform.Basis.Y.Normalized();
                Vector3 av = AngularVelocity;
                Vector3 tiltRate = av - craftUp * av.Dot(craftUp);
                float maxTilt = Tuning.MaxTiltRate + PipeShare * _pipeTurn.Length(); // going round a pipe rolls it as fast as it goes round
                if (tiltRate.Length() > maxTilt)
                {
                    AngularVelocity = av - tiltRate + tiltRate.Normalized() * maxTilt;
                }
            }

            if (GlobalPosition.Y < FallResetHeight)
            {
                RequestReset();
            }

            CraftTuning t = Tuning;
            float dt = (float)delta;
            Transform3D xf = GlobalTransform;
            Vector3 up = xf.Basis.Y;
            Vector3 forward = -xf.Basis.Z;
            Vector3 linearVelocity = LinearVelocity;
            Vector3 angularVelocity = AngularVelocity;

            // 1. Hover: one spring-damper per corner ray.
            int grounded = 0;
            bool onTrack = false;
            int offRoadRays = 0, waterRays = 0, sandRays = 0, iceRays = 0, runRays = 0, pipeRays = 0;
            Vector3 normalSum = Vector3.Zero;
            for (int r = 0; r < _rays.Length; r++)
            {
                RayCast3D ray = _rays[r];
                ray.ForceRaycastUpdate();
                _rayHit[r] = ray.IsColliding();
                if (!_rayHit[r])
                {
                    continue;
                }

                _rayDistance[r] = (xf * ray.Position).DistanceTo(ray.GetCollisionPoint());
                grounded++;
                normalSum += ray.GetCollisionNormal();
                if (ray.GetCollider() is Node hit)
                {
                    if (hit is IceRun { Pipe: true } pipe)
                    {
                        onTrack = true;
                        pipeRays++;
                        _run = _pipeRun = pipe;
                    }
                    else if (hit.IsInGroup(TrackBuilder.IceGroup))
                    {
                        onTrack = true;
                        iceRays++;
                        if (hit is IceRun run)
                        {
                            _run = run;
                            runRays++;
                        }
                    }
                    else if (hit.IsInGroup(TrackBuilder.TrackGroup))
                    {
                        onTrack = true;
                    }
                    else if (hit.IsInGroup(TrackBuilder.WaterGroup))
                    {
                        onTrack = true; // a puddle on the road is still the road
                        waterRays++;
                    }
                    else if (hit.IsInGroup(TrackBuilder.SandGroup))
                    {
                        onTrack = true;
                        sandRays++;
                    }
                    else if (hit.IsInGroup(TrackBuilder.OffRoadGroup))
                    {
                        offRoadRays++;
                    }
                }
            }

            // Road-following load: to stay on a road that curves (a banked turn, the
            // bottom of a ramp), the hover pads must push harder than gravity alone.
            // The extra needed along the road's normal n is -v . dn/dt, worked out
            // from how fast the (smoothed) road normal is turning under the craft.
            float load = t.Gravity * Mathf.Max(0.0f, up.Dot(WayUp));
            if (grounded > 0)
            {
                Vector3 n = RoadNormal(normalSum);
                if (_hadGround)
                {
                    _smoothNormal = _smoothNormal.Lerp(n, 1.0f - Mathf.Exp(-dt / 0.06f)).Normalized();
                    Vector3 dn = (_smoothNormal - _prevSmoothNormal) / dt;
                    if (PipeShare > 0.0f) dn = dn.Lerp(_pipeTurn, PipeShare); // a pipe's curve is known, with no need to wait and feel it
                    float curveLoad = -linearVelocity.Dot(dn);
                    _curveLoad = Mathf.Lerp(_curveLoad, curveLoad, 1.0f - Mathf.Exp(-dt / 0.05f));
                    angularVelocity = TurnWithRun(t, dn, angularVelocity, dt);
                }
                else
                {
                    _smoothNormal = n;
                    _curveLoad = 0.0f;
                }

                _prevSmoothNormal = _smoothNormal;
                _hadGround = true;
                load += Mathf.Clamp(_curveLoad * t.CurveSupport, -0.5f * t.Gravity, Mathf.Lerp(4.0f, 12.0f, PipeShare) * t.Gravity);
            }
            else
            {
                _hadGround = false;
            }

            for (int r = 0; r < _rays.Length; r++)
            {
                if (!_rayHit[r])
                {
                    continue;
                }

                Vector3 origin = xf * _rays[r].Position;
                Vector3 offset = origin - xf.Origin;
                float distance = _rayDistance[r];
                float compression = t.HoverHeight - distance;
                Vector3 pointVelocity = linearVelocity + (angularVelocity - _runTurn).Cross(offset);
                float velocityAlongUp = pointVelocity.Dot(up);

                // Load share + spring - damper, as an acceleration. Never pull down.
                float accel = load + t.Spring * compression - t.Damping * velocityAlongUp;

                // Bump stop: the spring stiffens sharply in the last part of its travel,
                // so the hull doesn't touch down however hard you land or corner.
                float stopStart = t.HoverHeight * 0.6f;
                if (distance < stopStart)
                {
                    float into = stopStart - distance;
                    accel += t.BumpStop * into * into;
                    if (velocityAlongUp < 0.0f)
                    {
                        accel -= 2.0f * t.Damping * velocityAlongUp; // extra damping soaks up hard landings
                    }
                }

                ApplyForce(up * Mathf.Max(-RunShare * t.RunHold - PipeShare * t.PipeHold, accel) * Mass * 0.25f, offset); // on an ice run the pads also hold on a little
            }

            // Coming down on a slope, one end's pads find the road first and throw the
            // other end down. For a moment after any time in the air, the jets turn the
            // craft to lie along the road, so it doesn't rock over and dig its nose in.
            _sinceAir = grounded < _rays.Length ? 0.0f : _sinceAir + dt;
            if (grounded > 0 && _sinceAir < LandingTime && !Held)
            {
                Vector3 lean = up.Cross(RoadNormal(normalSum)); // the axis to turn about, as long as the sine of the angle
                Vector3 yawPart = up * angularVelocity.Dot(up);
                Vector3 tilt = (angularVelocity - yawPart).Lerp(lean * t.JetLandLevel, 1.0f - Mathf.Exp(-12.0f * dt));
                AngularVelocity = tilt + yawPart;
                angularVelocity = AngularVelocity;
            }

            GroundedRays = grounded;
            OnTrack = onTrack;
            WatchForThrow(grounded, runRays, dt);
            // Share of the hover pads over each kind of surface (smoothed a little, so
            // a pad flicking across an edge doesn't jolt the handling).
            float share = grounded > 0 ? 1.0f / grounded : 0.0f;
            float surfaceBlend = 1.0f - Mathf.Exp(-dt / 0.08f);
            if (grounded > 0)
            {
                OffRoadShare = Mathf.Lerp(OffRoadShare, offRoadRays * share, surfaceBlend);
                WaterShare = Mathf.Lerp(WaterShare, waterRays * share, surfaceBlend);
                SandShare = Mathf.Lerp(SandShare, sandRays * share, surfaceBlend);
                float asRun = FellFromPipe ? 0.0f : pipeRays * (1.0f - PipeShare); // where a pipe closes it still drives like a bowl
                UpdateIce(iceRays + asRun, runRays + asRun, share, surfaceBlend);
            }
            SpeedKmh = linearVelocity.Length() * 3.6f;
            _yawRate = angularVelocity.Dot(up);
            UpdateVisualBank(linearVelocity.Length(), dt);
            UpdateJetLights(dt); // shows what the jets did last tick, then starts this tick fresh
            for (int j = 0; j < 4; j++)
            {
                _jetTargets[j] = 0.0f;
            }

            if (_boostTimer > 0.0f)
            {
                _boostTimer = Mathf.Max(0.0f, _boostTimer - dt);
            }

            _padTimer = Mathf.Max(0.0f, _padTimer - dt);

            bool canBoost = !Held && (!IsOffRoad || t.Energy.OffRoadPush > 0.0f) && Controls.Brake < 0.3f;
            Energy.Step(t.Energy, Controls.Boost, canBoost, grounded > 0, SpeedKmh >= FillSpeedKmh, !Held, dt);

            if (grounded == 0)
            {
                Energy.Brake(t.Energy, 0.0f, 0.0f, dt);
                _prevPlanarSpeed = -1.0f; // skip the crash check on the landing tick
                SlipAngleDeg = 0.0f;
                AirControl(t, up, angularVelocity, dt);
                return; // No drive in the air.
            }

            // 2. Drive: work in the plane of the floor under the craft.
            Vector3 groundNormal = RoadNormal(normalSum);
            Vector3 fwd = (forward - groundNormal * forward.Dot(groundNormal)).Normalized();
            Vector3 right = fwd.Cross(groundNormal);
            float forwardSpeed = linearVelocity.Dot(fwd);
            float sideSpeed = linearVelocity.Dot(right);

            // Held on the start line during the countdown: no drive, brake or steering.
            float throttle = Held ? 0.0f : Controls.Throttle;
            float brake = Held ? 0.0f : Controls.Brake;
            float steer = Held ? 0.0f : Controls.Steer;

            float dv = 0.0f;
            // Headroom uses the craft's whole speed, so sliding sideways doesn't
            // earn extra push.
            float totalSpeed = new Vector2(forwardSpeed, sideSpeed).Length();
            float driveTime = dt;
            if (throttle > 0.0f && forwardSpeed < 0.0f)
            {
                // Throttle while rolling backward brakes as hard as the brake does
                // going forward. Whatever is left of the tick once stopped goes into
                // pulling away, so there is no dead spot at zero.
                float stopDv = t.BrakeDecel * throttle * dt;
                float used = Mathf.Min(stopDv, -forwardSpeed);
                dv += used;
                driveTime = dt * (1.0f - used / Mathf.Max(stopDv, 1e-6f));
                totalSpeed = Mathf.Abs(sideSpeed);
            }

            // Off the road, in a puddle or in drifted sand the craft is slower, pulls less
            // and grips less ([surface] in craft.cfg).
            var surface = SurfaceEffect(t);
            float topSpeed = CurrentTopSpeed * surface.top;
            float throttleGain = 0.0f;
            if (throttle > 0.0f && driveTime > 0.0f && totalSpeed < topSpeed)
            {
                float headroom = 1.0f - totalSpeed / topSpeed;
                throttleGain = t.Acceleration * surface.accel * throttle * headroom * driveTime;
                dv += throttleGain;
            }

            // A hard hit (a big drop in speed in one tick, like a wall) loses the
            // drift charge and any boost.
            float planarNow = new Vector2(forwardSpeed, sideSpeed).Length();
            if (_prevPlanarSpeed >= 0.0f && _prevPlanarSpeed - planarNow > t.BoostWallHitLoss)
            {
                CancelBoost();
                MomentumBonus *= t.MomentumCrashKeep;
            }

            // Boosts: a steady push along the nose, which ignores the throttle's
            // fall-off near top speed and may carry the craft past it. A drift boost
            // or a pad's runs for a short time, the energy boost while its button is held;
            // they add up. The push fades out as the craft nears the cap.
            float boostDv = 0.0f;
            bool energyPush = Energy.Boosting && !IsOffRoad; // off the road it works differently, below
            // Boost overspeed is added on top of momentum, so the two add up rather than multiply.
            float boostPush = (IsDriftBoosting ? _boostPush : 0.0f) + (energyPush ? t.Energy.Push * Energy.Strength : 0.0f) + (IsPadBoosting ? t.Pads.Push : 0.0f);
            float boostCap = topSpeed + (IsDriftBoosting ? BaseTopSpeed * t.BoostOverspeed : 0.0f) + (energyPush ? t.Energy.ExtraTopSpeed : 0.0f) + (IsPadBoosting ? t.Pads.ExtraTopSpeed : 0.0f);
            if (boostPush > 0.0f && forwardSpeed > (energyPush ? -1.0f : 0.0f) && planarNow < boostCap)
            {
                float fade = Mathf.Clamp((boostCap - planarNow) / (boostCap * 0.05f), 0.0f, 1.0f);
                // Off the road the boost has nothing to push against, so a drift boost
                // can't carry the craft across the grass at road speed.
                boostDv = boostPush * fade * (1.0f - OffRoadShare) * dt;
                dv += boostDv;
            }
            else if (!IsDriftBoosting && !energyPush && !IsPadBoosting && planarNow > topSpeed && forwardSpeed > 0.0f)
            {
                // Once the boost ends, speed above top speed fades away; on a slow
                // surface, at that surface's slowdown rate instead.
                float rate = surface.top < 0.999f ? Mathf.Max(surface.slowdown, 0.05f) : t.BoostOverspeedDrag;
                dv -= (planarNow - topSpeed) * rate * dt;
            }

            // Off the road the energy boost is a weak push that helps a slow or stuck craft
            // get going. Like the engine's, it fades to nothing at the surface's top speed, and
            // the slow-down above still works, so it can't carry a cut across the grass.
            if (Energy.Boosting && IsOffRoad && forwardSpeed > -1.0f && planarNow < topSpeed)
            {
                float offRoadDv = t.Energy.Push * Energy.Strength * t.Energy.OffRoadPush * (1.0f - planarNow / topSpeed) * dt;
                boostDv += offRoadDv;
                dv += offRoadDv;
            }

            float slowed = 0.0f; // by the brake, less what the throttle put back
            if (brake > 0.0f)
            {
                if (forwardSpeed > 1.0f)
                {
                    float taken = Mathf.Min(t.BrakeDecel * brake * dt, forwardSpeed);
                    dv -= taken;
                    slowed = Mathf.Max(0.0f, taken - throttleGain);
                }
                else if (forwardSpeed > -t.ReverseMaxSpeed)
                {
                    float headroom = 1.0f - Mathf.Max(-forwardSpeed, 0.0f) / Mathf.Max(t.ReverseMaxSpeed, 0.1f);
                    dv -= t.ReverseAcceleration * brake * headroom * dt;
                }
            }

            // Straight on, coast_share of the glide's slow-down counts. In a slide all of it does, so slides feel as they did.
            float coastShare = Mathf.Lerp(t.CoastShare, 1.0f, Mathf.SmoothStep(3.0f, 10.0f, Mathf.Abs(SlipAngleDeg)));
            if (throttle < 0.01f && brake < 0.01f)
            {
                // Coasting: a gentle glide, plus a small steady slow-down so it comes to rest.
                dv -= forwardSpeed * t.CoastDrag * coastShare * dt;
                dv -= Mathf.Sign(forwardSpeed) * Mathf.Min(t.CoastStop * coastShare * dt, Mathf.Abs(forwardSpeed + dv));
            }

            // Drift: hold the drift button while steering to kick into a slide (a
            // quick nose flick, a small hop and a visible bump). While the button is
            // held the craft has less grip and turns harder, and steering works
            // fully: more steer into the slide = wider angle, easing off = smaller,
            // steering hard the other way swings it through to a slide on the other
            // side. The kick and bump only happen on entry. Let go to straighten out.
            float kickYaw = 0.0f;
            bool driftHeld = !Held && Controls.Drift;
            float speedNow = new Vector2(forwardSpeed, sideSpeed).Length();
            if (_driftDirection == 0.0f && driftHeld && Mathf.Abs(steer) > 0.3f && forwardSpeed > t.DriftMinSpeed)
            {
                _driftDirection = Mathf.Sign(steer);
                kickYaw = -_driftDirection * t.DriftKick;
                linearVelocity += groundNormal * t.DriftHop;
                _bumpTimer = 0.0f;
                _bumpScale = 1.0f;
                FlashJetsForYaw(-_driftDirection);
            }
            else if (_driftDirection != 0.0f && (!driftHeld || speedNow < t.DriftMinSpeed * 0.5f))
            {
                _driftDirection = 0.0f;
            }

            bool drift = _driftDirection != 0.0f;
            IsDrifting = drift;

            // Drift boost charge: only time spent in a real slide on the road counts,
            // so sliding about off-road can't earn a way round the slowdown.
            if (drift)
            {
                if (Mathf.Abs(SlipAngleDeg) >= t.BoostMinSlide && OffRoadShare < 0.5f)
                {
                    _boostCharge += dt * ChargeRate(t, steer * _driftDirection);
                }
            }
            else if (_wasDrifting)
            {
                // Let go of drift: pay out whatever was charged.
                if (_boostCharge >= t.BoostChargeTime2)
                {
                    FireBoost(2, t.BoostPush2, t.BoostTime2);
                }
                else if (_boostCharge >= t.BoostChargeTime1)
                {
                    FireBoost(1, t.BoostPush1, t.BoostTime1);
                }

                _boostCharge = 0.0f;
            }

            _wasDrifting = drift;

            // Grip: the hover pads can only push sideways so hard (grip, in m/s^2).
            // Below that limit leftover slide fades at slide_recovery; above it the
            // craft slides. Part of the cancelled sideways speed is turned into
            // forward speed (slide_redirect), the rest is scrubbed off.
            // In a drift it only pulls the slide down to the held angle, not to zero, so
            // a drift stays a drift on a gentle line instead of straightening itself out.
            float slowInPipe = SlowInPipe;
            float gripLimit = (drift ? t.DriftGrip : t.Grip) * surface.grip * (1.0f - slowInPipe);
            float holdSlip = drift ? HeldSlip(t, steer, speedNow) : 0.0f;
            float excess = SlideBeyond(sideSpeed, Mathf.Tan(holdSlip) * Mathf.Max(forwardSpeed, 0.0f));
            float wanted = excess * (1.0f - Mathf.Exp(-t.SlideRecovery * (1.0f - slowInPipe) * dt));
            float correction = Mathf.Sign(excess) * Mathf.Min(Mathf.Abs(wanted), gripLimit * dt);
            float newSideSpeed = sideSpeed - correction;
            if (forwardSpeed > 1.0f)
            {
                // Grip turns the velocity toward the nose. slide_redirect is the
                // share of speed kept as it does (1 = none lost, 0 = all the
                // cancelled sideways speed is scrubbed). It can never add speed.
                float before = new Vector2(forwardSpeed, sideSpeed).Length();
                float after = new Vector2(forwardSpeed, newSideSpeed).Length();
                dv += t.SlideRedirect * Mathf.Max(0.0f, before - after);
            }

            if (throttle < 0.01f && brake < 0.01f)
            {
                // Coasting drag acts on sideways speed too, so turning off the
                // throttle never slows you less than coasting straight.
                newSideSpeed -= newSideSpeed * t.CoastDrag * coastShare * dt;
            }

            LinearVelocity = linearVelocity + fwd * dv + right * (newSideSpeed - sideSpeed);
            bool pays = OffRoadShare < 0.5f && planarNow > t.Energy.BrakeFrom;
            Vector3 was = linearVelocity - up * linearVelocity.Dot(up), now = LinearVelocity - up * LinearVelocity.Dot(up);
            float turnedBy = planarNow > 5.0f && now.LengthSquared() > 25.0f ? Mathf.RadToDeg(was.SignedAngleTo(now, up)) : 0.0f;
            Energy.Brake(t.Energy, pays ? slowed : 0.0f, turnedBy, dt);

            // Slip angle: how far the direction of travel is from the nose
            // (positive = sliding to the right of the nose).
            float newForwardSpeed = forwardSpeed + dv;
            float planarSpeed = new Vector2(newForwardSpeed, newSideSpeed).Length();
            float slip = planarSpeed > 1.0f ? Mathf.Atan2(newSideSpeed, Mathf.Abs(newForwardSpeed)) : 0.0f;
            SlipAngleDeg = Mathf.RadToDeg(slip);

            // Off-throttle slide drag: let off the throttle while sliding and the
            // craft slows faster than coasting straight, more so the wider the
            // slide. Eases in as an analog trigger comes off. No effect at full
            // throttle or when going straight.
            float offThrottle = 1.0f - throttle;
            if (offThrottle > 0.0f && planarSpeed > 1.0f && t.SlideCoastDrag > 0.0f)
            {
                // A few degrees of drift while driving nearly straight don't count as a slide.
                float k = t.SlideCoastDrag * offThrottle * Mathf.Max(Mathf.Abs(Mathf.Sin(slip)) - SlideDragDeadZone, 0.0f);
                Vector3 v = LinearVelocity;
                Vector3 planar = v - groundNormal * v.Dot(groundNormal);
                LinearVelocity = v - planar * (1.0f - Mathf.Exp(-k * dt));
            }

            // Slide speed hold: on the throttle a slide can't gain speed (the throttle
            // only makes up what the slide scrubs off), and loses slide_speed_loss
            // m/s^2. Blends in from slide_hold_start to slide_hold_full degrees.
            // Below slide_assist_speed the throttle still helps, so a slow slide
            // out of a hairpin doesn't feel stuck. Boosts are not held back.
            float slideHoldNow = 0.0f;
            if (throttle > 0.0f && forwardSpeed > 0.0f)
            {
                float slideHold = Mathf.SmoothStep(t.SlideHoldStart, Mathf.Max(t.SlideHoldFull, t.SlideHoldStart + 0.1f), Mathf.Abs(slip) * 57.29578f);
                float lowSpeedHelp = Mathf.Clamp(1.0f - planarNow / Mathf.Max(t.SlideAssistSpeed, 0.1f), 0.0f, 1.0f);
                float hold = slideHold * (1.0f - lowSpeedHelp);
                slideHoldNow = slideHold;
                if (hold > 0.0f)
                {
                    // Uphill the throttle also makes up what the climb takes, so a slide
                    // up a hill holds its speed like one on the flat.
                    float uphill = Mathf.Max(0.0f, linearVelocity.Normalized().Dot(Vector3.Up)) * (1.0f - PipeShare) * t.Gravity * dt;
                    float allowed = planarNow + throttleGain * (1.0f - hold) + Mathf.Min(uphill, throttleGain) * hold + boostDv - t.SlideSpeedLoss * hold * throttle * dt;
                    Vector3 v = LinearVelocity;
                    Vector3 planar = v - groundNormal * v.Dot(groundNormal);
                    float len = planar.Length();
                    if (len > allowed && len > 0.1f)
                    {
                        LinearVelocity = v - planar + planar * (Mathf.Max(allowed, 0.0f) / len);
                    }
                }
            }

            UpdateMomentum(t, throttle, brake, slideHoldNow, dt);

            // 3. Corner jets. They push the direction of travel round toward the
            // inside of the turn (no speed lost, the push only bends the path),
            // much harder while drifting, so a drift can whip the craft round a
            // tight corner. Steering the other way during a drift makes them swing
            // the slide through to the other side.
            bool swapping = drift && Mathf.Abs(steer) > 0.4f && Mathf.Abs(SlipAngleDeg) > 3.0f && Mathf.Sign(steer) == Mathf.Sign(slip);
            float turnPush = TurnPush(t, drift, steer, planarSpeed);
            if (planarSpeed > 3.0f && forwardSpeed > 0.0f && Mathf.Abs(turnPush) > 0.4f)
            {
                BendTravel(groundNormal, turnPush * dt);
                float level = Mathf.Clamp(Mathf.Abs(turnPush) / 40.0f, 0.0f, 1.0f);
                // Pushing right uses the left-side jets, and the reverse.
                _jetTargets[turnPush > 0.0f ? JetFL : JetFR] += level;
                _jetTargets[turnPush > 0.0f ? JetRL : JetRR] += level;
            }

            if (swapping && planarSpeed > 3.0f)
            {
                // Swing the travel direction back toward the nose to kill the old slide.
                Vector3 v = LinearVelocity;
                Vector3 planar = v - groundNormal * v.Dot(groundNormal);
                float angleToNose = planar.SignedAngleTo(fwd, groundNormal);
                float step = Mathf.Min(Mathf.Abs(angleToNose), t.JetSwapPush * dt / planarSpeed);
                LinearVelocity = v - planar + planar.Rotated(groundNormal, Mathf.Sign(angleToNose) * step);
                float level = Mathf.Clamp(t.JetSwapPush / 40.0f, 0.0f, 1.0f);
                _jetTargets[steer > 0.0f ? JetFR : JetFL] += level * 0.5f;
                _jetTargets[steer > 0.0f ? JetRR : JetRL] += level * 0.5f;
            }

            // When a swap carries the slide through to the other side, give it a
            // kick and a smaller bump so the new slide has a clear start.
            _swapKickCooldown -= dt;
            if (drift && _driftDirection != 0.0f && Mathf.Abs(steer) > 0.4f && Mathf.Sign(steer) != _driftDirection
                && Mathf.Sign(slip) != Mathf.Sign(_prevSlip) && _swapKickCooldown <= 0.0f)
            {
                _driftDirection = Mathf.Sign(steer);
                kickYaw += -_driftDirection * t.JetSwapKick;
                _bumpTimer = 0.0f;
                _bumpScale = 0.5f;
                _swapKickCooldown = 0.3f;
                _boostCharge = 0.0f; // a constant slide charges; swapping sides starts again
                FlashJetsForYaw(-_driftDirection);
            }

            _prevSlip = slip;

            // 4. Steering: chase a target yaw rate. The turn rate drops with speed
            // along a curve (turn_falloff below 1 drops it early).
            float speedFraction = Mathf.Clamp(planarSpeed / t.MaxSpeed, 0.0f, 1.0f);
            float curve = Mathf.Pow(speedFraction, t.TurnFalloff);
            float turnRate = Mathf.Lerp(t.TurnRate, t.TurnRateAtTopSpeed, curve);
            if (drift)
            {
                turnRate *= t.DriftTurnMultiplier;
            }

            // Steer flips when reversing, like a car. It blends over a small
            // band (-2.5 to -0.5 m/s) so the turn doesn't snap the other way when
            // the craft stops and pulls away.
            float direction = Mathf.Clamp((forwardSpeed + 1.5f) / 1.0f, -1.0f, 1.0f);
            float targetYawRate = -steer * turnRate * direction;

            // The nose turns extra to keep pace with the jets bending the path, so
            // a jet-tightened drift still slides instead of running on rails.
            if (forwardSpeed > 0.0f)
            {
                targetYawRate += -turnPush / Mathf.Max(planarSpeed, 8.0f);
            }

            // Slide alignment: like a weathervane, the nose is pulled back toward the
            // direction of travel in proportion to the slip, which keeps slides
            // catchable. Off when reversing or nearly stopped. A drift smaller than
            // its held angle is opened up to it (hold_response).
            if (forwardSpeed > 1.0f)
            {
                float align = t.SlideAlign * (drift ? t.DriftAlignMultiplier : 1.0f);
                float speedScale = Mathf.Clamp(planarSpeed / 10.0f, 0.0f, 1.0f);
                targetYawRate -= align * slip * speedScale;
                targetYawRate += FollowRun(t, fwd, groundNormal, drift) * speedScale + PipeNose(fwd, groundNormal, planarSpeed);
                float missing = holdSlip - slip;
                if (missing * holdSlip > 0.0f)
                {
                    targetYawRate += t.DriftHoldResponse * missing * speedScale;
                }
            }

            if (swapping)
            {
                targetYawRate *= t.JetSwapYawBoost;
            }

            float blend = 1.0f - Mathf.Exp(-t.SteerResponse * dt);
            float carried = _pipeBend * PipeShare; // the wall's own turn comes on top at once: nobody steered it
            float newYawRate = Mathf.Lerp(_yawRate - _pipeCarried, targetYawRate, blend) + carried * (1.0f + t.AngularDamp * dt);
            _pipeCarried = carried;
            AngularVelocity = angularVelocity + up * (newYawRate - _yawRate + kickYaw);

            LinearVelocity = KeepOffEdge(GoWithPipe(CarryAlong(t, LinearVelocity, groundNormal, dt), groundNormal, dt), dt);
            Vector3 vEnd = LinearVelocity;
            Vector3 planarEnd = vEnd - groundNormal * vEnd.Dot(groundNormal);
            _prevPlanarSpeed = planarEnd.Length();
            Vector3 planarStart = linearVelocity - groundNormal * linearVelocity.Dot(groundNormal);
            float turned = planarSpeed > 3.0f ? planarStart.SignedAngleTo(planarEnd, groundNormal) / dt : 0.0f;
            _pathTurnRate = Mathf.Lerp(_pathTurnRate, turned, 1.0f - Mathf.Exp(-dt / 0.12f));
            BoostChargeLevel = _boostCharge >= t.BoostChargeTime2 ? 2 : (_boostCharge >= t.BoostChargeTime1 ? 1 : 0);

            // Yaw jets: turning right fires front-left and rear-right, left the reverse.
            float yawAccel = (newYawRate - _yawRate) / dt;
            float yawLevel = Mathf.Clamp(Mathf.Abs(yawAccel) / 6.0f, 0.0f, 1.0f);
            _jetTargets[yawAccel < 0.0f ? JetFL : JetFR] += yawLevel;
            _jetTargets[yawAccel < 0.0f ? JetRR : JetRL] += yawLevel;
        }

        /// <summary>
        /// The slide angle a drift holds by itself (radians, signed like slip): hold_angle
        /// at top speed, widening to hold_angle_slow when slow. Steering in adds to it.
        /// Steering out keeps it until you are close to swapping sides, so a drift
        /// can be opened up onto a gentle line.
        /// </summary>
        private float HeldSlip(CraftTuning t, float steer, float speed)
        {
            float angle = Mathf.Lerp(t.DriftHoldAngleSlow, t.DriftHoldAngle, Mathf.Clamp(speed / t.MaxSpeed, 0.0f, 1.0f));
            float keep = Mathf.Clamp((steer * _driftDirection + 0.4f) / 0.15f, 0.0f, 1.0f);
            return -_driftDirection * angle * keep;
        }

        /// <summary>How much of a sideways speed goes past the held one (all of it when it is on the other side).</summary>
        private static float SlideBeyond(float side, float held)
        {
            if (side * held <= 0.0f)
            {
                return side;
            }

            return Mathf.Sign(side) * Mathf.Max(0.0f, Mathf.Abs(side) - Mathf.Abs(held));
        }

        /// <summary>
        /// How fast a slide charges the boost, 0 to 1: full rate when steering into the
        /// slide, wide_rate when it is held open on a wide line, and nothing while the
        /// path isn't really turning, so a slide down a straight earns no boost.
        /// </summary>
        private float ChargeRate(CraftTuning t, float steerIn)
        {
            float tight = Mathf.Clamp((steerIn - t.BoostWideSteer) / (t.BoostTightSteer - t.BoostWideSteer), 0.0f, 1.0f);
            float turning = -_pathTurnRate * _driftDirection; // positive = turning the way the drift points
            float gate = t.BoostMinTurn <= 0.0f ? 1.0f : Mathf.Clamp(turning / t.BoostMinTurn * 2.0f - 1.0f, 0.0f, 1.0f);
            return Mathf.Lerp(t.BoostWideRate, 1.0f, tight) * gate;
        }

        /// <summary>
        /// The jets' whole sideways push, positive = to the right: the steering's share,
        /// plus a small steady pull into the turn while drifting (lean), which is why a
        /// drift with the stick let go still curves gently. Steering out cancels it.
        /// </summary>
        private float TurnPush(CraftTuning t, bool drift, float steer, float planarSpeed)
        {
            float push = Mathf.Sign(steer) * JetPush(t, drift, steer, planarSpeed);
            if (drift && steer * _driftDirection > -0.4f)
            {
                push += _driftDirection * t.DriftLean * Mathf.Clamp((planarSpeed - 5.0f) / 20.0f, 0.25f, 1.0f);
            }

            return push;
        }

        /// <summary>
        /// Sideways jet push from the steering. The drift push fades out below about
        /// 90 km/h so slow drifts still slide instead of pivoting on the spot.
        /// </summary>
        private static float JetPush(CraftTuning t, bool drift, float steer, float planarSpeed)
        {
            if (!drift)
            {
                return t.JetTurnPush * Mathf.Abs(steer);
            }

            float fade = Mathf.Clamp((planarSpeed - 5.0f) / 20.0f, 0.25f, 1.0f);
            return t.JetDriftTurnPush * fade * Mathf.Abs(steer);
        }

        /// <summary>Rotate the travel direction (in the ground plane) by an angle that bends it by deltaV, keeping speed.</summary>
        private void BendTravel(Vector3 groundNormal, float signedDeltaV)
        {
            Vector3 v = LinearVelocity;
            Vector3 planar = v - groundNormal * v.Dot(groundNormal);
            float speed = planar.Length();
            if (speed < 0.1f)
            {
                return;
            }

            // Positive = toward the right of travel = clockwise seen from above.
            float angle = -signedDeltaV / speed;
            LinearVelocity = v - planar + planar.Rotated(groundNormal, angle);
        }

        /// <summary>
        /// Momentum top speed: flat out near your current top speed (and not
        /// sliding) it climbs, up to max_extra. Braking and lifting off lose it,
        /// and if you slow down for any reason it follows your speed down.
        /// </summary>
        private void UpdateMomentum(CraftTuning t, float throttle, float brake, float slideHold, float dt)
        {
            Vector3 v = LinearVelocity;
            float speed = PipeShare > 0.5f ? v.Length() : new Vector2(v.X, v.Z).Length();
            float bonus = MomentumBonus;
            if (throttle > 0.9f && brake < 0.05f && slideHold < 0.3f && speed >= CurrentTopSpeed - t.MomentumWindow)
            {
                bonus += t.MomentumClimb * dt;
            }

            bonus -= t.MomentumBrakeLoss * brake * dt;
            bonus -= t.MomentumLiftLoss * (1.0f - throttle) * dt;
            bonus = Mathf.Min(bonus, speed - BaseTopSpeed + t.MomentumFollowSlack);
            MomentumBonus = Mathf.Clamp(bonus, 0.0f, t.MomentumMax);
        }

        private void FireBoost(int level, float push, float length)
        {
            if (length <= 0.0f || push <= 0.0f)
            {
                return;
            }

            _boostFiredLevel = level;
            _boostPush = push;
            _boostLength = length;
            _boostTimer = length;
        }

        public override void _Notification(int what)
        {
            if (what == NotificationUnpaused)
            {
                Energy.WaitForRelease(); // A and Enter also pick Resume in the pause menu
            }
        }

        private void CancelBoost()
        {
            _boostCharge = 0.0f;
            _boostTimer = 0.0f;
            _padTimer = 0.0f;
            _wasDrifting = false;
            BoostChargeLevel = 0;
        }

        private void FlashJetsForYaw(float yawSign)
        {
            // yawSign < 0 = turning right.
            _flashTimer = 0.15f;
            _flashRight = yawSign < 0.0f;
        }

        private void UpdateJetLights(float dt)
        {
            if (_flashTimer > 0.0f)
            {
                _flashTimer -= dt;
                _jetTargets[_flashRight ? JetFL : JetFR] = 1.0f;
                _jetTargets[_flashRight ? JetRR : JetRL] = 1.0f;
            }

            // Drift charge shows in the jets' colour: orange at level 1, pink at
            // level 2, with a soft pulse on all four so the colour reads. A boost
            // flashes them bright and fades as it runs out.
            Color litColor = JetOn;
            float glow = 0.0f;
            float energy = 4.0f;
            if (_boostTimer > 0.0f)
            {
                float left = _boostTimer / Mathf.Max(_boostLength, 0.01f);
                // Starts white-hot and cools back to the level's colour.
                litColor = (_boostFiredLevel == 2 ? BoostColor2 : BoostColor1).Lerp(Colors.White, 0.7f * left * left);
                glow = 0.6f + 0.4f * left;
                energy = 1.5f + 3.0f * left;
            }
            else if (IsPadBoosting)
            {
                float left = _padTimer / Mathf.Max(Tuning.Pads.Time, 0.01f);
                litColor = PadColor.Lerp(Colors.White, 0.6f * left * left);
                glow = 0.6f + 0.4f * left;
                energy = 1.5f + 2.5f * left;
            }
            else if (Energy.Boosting)
            {
                litColor = EnergyColor;
                _pulse += dt * 40.0f;
                glow = 0.9f + 0.1f * Mathf.Sin(_pulse);
                energy = 2.2f;
            }
            else if (IsDrifting && BoostChargeLevel > 0)
            {
                litColor = BoostChargeLevel == 2 ? BoostColor2 : BoostColor1;
                _pulse += dt * 10.0f;
                glow = 0.75f + 0.15f * Mathf.Sin(_pulse);
                energy = 0.9f; // lower energy keeps the colour from washing out to white
            }

            for (int j = 0; j < 4; j++)
            {
                float target = Mathf.Clamp(Mathf.Max(_jetTargets[j], glow), 0.0f, 1.0f);
                // Light up fast, fade a little slower so short bursts are readable.
                float rate = target > JetLevels[j] ? 30.0f : 8.0f;
                JetLevels[j] = Mathf.Lerp(JetLevels[j], target, 1.0f - Mathf.Exp(-rate * dt));
                _model.SetJet(j, JetLevels[j], litColor, energy);
            }

            _engineThrottle = Mathf.Lerp(_engineThrottle, Controls.Throttle, 1.0f - Mathf.Exp(-10.0f * dt));
            float boost = _boostTimer > 0.0f ? _boostTimer / Mathf.Max(_boostLength, 0.01f) : 0.0f;
            _energyFlame = Mathf.MoveToward(_energyFlame, Energy.Boosting ? 1.0f : 0.0f, dt / (Energy.Boosting ? 0.08f : 0.25f));
            boost = Mathf.Max(Mathf.Max(boost, _energyFlame), _padTimer / Mathf.Max(Tuning.Pads.Time, 0.01f));
            // Light trails scale by the fastest the craft can go (top speed plus full momentum).
            _model.SetEngine(_engineThrottle, boost, SpeedKmh / 3.6f / Mathf.Max(BaseTopSpeed + Tuning.MomentumMax, 1.0f), IsDriftBoosting || IsPadBoosting || _energyFlame <= 0.0f ? litColor : EnergyColor);
            _model.KeepOffWalls(this, TrackBuilder.WallLayer, dt);
        }

        /// <summary>
        /// The road is flat strips joined edge to edge. If the hull touches down hard
        /// enough to sink into one, the physics can take the edge of the next strip for
        /// a wall and stop the craft dead on open road. A touch like that has no
        /// surface behind it facing the way it pushes, so check: if there is none, the
        /// craft keeps the speed it had and only loses its way down into the road.
        /// </summary>
        private void IgnoreRoadSeams()
        {
            Vector3 before = _velocityBefore, craftUp = GlobalTransform.Basis.Y;
            float speed = before.Length();
            PhysicsDirectBodyState3D state = PhysicsServer3D.BodyGetDirectState(GetRid());
            _sinceSeam++;
            for (int i = 0; speed > 8.0f && i < (state?.GetContactCount() ?? 0); i++)
            {
                if (state.GetContactColliderObject(i) is not Node body || !(body.IsInGroup(TrackBuilder.TrackGroup) || body.IsInGroup(TrackBuilder.OffRoadGroup)))
                {
                    _sinceSeam = 99; // something real as well: leave the hit as it is
                    break;
                }

                Vector3 normal = state.GetContactLocalNormal(i), at = state.GetContactColliderPosition(i);
                if (normal.Dot(before) > -0.2f * speed) continue; // not in the way
                var ray = PhysicsRayQueryParameters3D.Create(at + normal * 0.4f, at - normal * 0.4f, TrackBuilder.RoadLayer);
                var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
                if (hit.Count > 0 && Mathf.Abs(((Vector3)hit["normal"]).Dot(normal)) > 0.85f) continue; // a real slope
                _sinceSeam = 0;
            }

            // The contact shows up a tick or two before the speed goes.
            if (_sinceSeam < 4 && _hadGround && speed - LinearVelocity.Length() > 3.0f)
            {
                LinearVelocity = before - _smoothNormal * Mathf.Min(0.0f, before.Dot(_smoothNormal));
                AngularVelocity = craftUp * _spinBefore.Dot(craftUp); // and stop pitching further in
            }

            _velocityBefore = LinearVelocity;
            _spinBefore = AngularVelocity;
        }

        /// <summary>
        /// In the air the jets give a little steering (air_control) and gently
        /// level the craft so it lands flat.
        /// </summary>
        private void AirControl(CraftTuning t, Vector3 up, Vector3 angularVelocity, float dt)
        {
            Vector3 wayUp = WayUp;
            float steer = Held ? 0.0f : Controls.Steer;
            float yaw = angularVelocity.Dot(wayUp);
            float targetYaw = -steer * t.TurnRate * t.JetAirControl;
            float blend = 1.0f - Mathf.Exp(-t.SteerResponse * dt);
            float newYaw = Mathf.Lerp(yaw, targetYaw, blend);

            Vector3 tilt = angularVelocity - wayUp * yaw;
            Vector3 level = FellFromPipe || ThrownOff ? RollUpright(up, wayUp) : up.Cross(wayUp) * t.JetAirLevel;
            tilt = tilt.Lerp(level, 1.0f - Mathf.Exp(-6.0f * dt));
            AngularVelocity = tilt + wayUp * newYaw;
            _yawRate = newYaw;

            float lightLevel = Mathf.Clamp(Mathf.Abs(newYaw - yaw) / dt / 6.0f, 0.0f, 1.0f);
            _jetTargets[newYaw < yaw ? JetFL : JetFR] += lightLevel;
            _jetTargets[newYaw < yaw ? JetRR : JetRL] += lightLevel;
        }

        private void UpdateVisualBank(float speed, float dt)
        {
            // Cosmetic lean into turns, plus the drift-entry bump: the body pops up,
            // tips its nose up and leans into the drift, then settles. Updated on
            // the physics tick so physics interpolation keeps it smooth. The camera
            // follows the craft's physics body, not this, so the bump stays visible.
            float lateralAccel = _yawRate * speed;
            float targetBank = Mathf.Clamp(lateralAccel * VisualBankPerLateralG, -MaxVisualBank, MaxVisualBank);
            float bank = Mathf.Lerp(_visualBank, targetBank, 1.0f - Mathf.Exp(-8.0f * dt));
            _visualBank = bank;

            float bump = 0.0f;
            _bumpTimer += dt;
            float bumpTime = Mathf.Max(Tuning.DriftBumpTime, 0.05f);
            if (_bumpTimer < bumpTime)
            {
                bump = Mathf.Sin(Mathf.Pi * _bumpTimer / bumpTime);
            }

            float lift = bump * Tuning.DriftBumpHeight * _bumpScale;
            float pitch = bump * Tuning.DriftBumpHeight * 0.35f * _bumpScale;
            float lean = -_driftDirection * bump * Tuning.DriftBumpHeight * 0.3f * _bumpScale;
            _visual.Position = new Vector3(0.0f, lift, 0.0f);
            _visual.Rotation = new Vector3(pitch, 0.0f, bank + lean);
        }

        /// <summary>The car as drawn, leaning and hopping with the visual.</summary>
        public Node3D Model => _model;

        /// <summary>Make it this car, with its body and its handling (from CraftTuning.Load with the car's Id).</summary>
        public void SetCar(CarProfile car, CraftTuning tuning)
        {
            bool newBody = car != Profile;
            Profile = car;
            if (newBody && _visual != null)
            {
                _visual.RemoveChild(_model);
                _model.QueueFree();
                _model = new CraftModel(car.Shape);
                _visual.AddChild(_model);
            }

            ApplyTuning(tuning);
        }

        private void BuildVisual()
        {
            _visual = new Node3D { Name = "Visual" };
            AddChild(_visual);

            _model = new CraftModel(Profile.Shape);
            _visual.AddChild(_model);
            AddChild(new Headlights(this));
        }

        private void BuildRays()
        {
            float x = HullSize.X * 0.45f;
            float z = HullSize.Z * 0.42f;
            Vector3[] corners =
            {
                new Vector3(-x, 0.0f, -z), new Vector3(x, 0.0f, -z),
                new Vector3(-x, 0.0f, z), new Vector3(x, 0.0f, z),
            };

            for (int i = 0; i < corners.Length; i++)
            {
                var ray = new RayCast3D
                {
                    Name = $"HoverRay{i}",
                    Position = corners[i],
                    Enabled = true,
                    ExcludeParent = true,
                    CollisionMask = TrackBuilder.RoadLayer, // stand on roads and the floor, never on walls
                };
                AddChild(ray);
                _rays[i] = ray;
            }
        }
    }
}
