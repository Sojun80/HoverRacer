using Godot;

namespace HoverRacer
{
    /// <summary>
    /// All tunable numbers for the craft and camera, read from tuning/craft.cfg.
    /// The defaults below are only used if the file is missing a value.
    /// </summary>
    public class CraftTuning
    {
        public const string DefaultPath = "res://tuning/craft.cfg";

        // [hover]
        public float HoverHeight = 1.2f;
        public float RayLength = 3.0f;
        public float Spring = 60.0f;
        public float Damping = 9.0f;
        public float Gravity = 25.0f;
        public float AngularDamp = 3.0f;
        public float CurveSupport = 1.0f;
        public float BumpStop = 600.0f;
        public float MaxTiltRate = 2.5f;
        public float Mass = 1000.0f;

        // [drive]
        public float Acceleration = 28.0f;
        public float MaxSpeed = 75.0f;
        public float CoastDrag = 0.10f;
        public float CoastStop = 1.0f;
        public float CoastShare = 0.85f;
        public float BrakeDecel = 45.0f;
        public float ReverseAcceleration = 12.0f;
        public float ReverseMaxSpeed = 15.0f;

        // [steering] (turn rates are stored in radians per second)
        public float TurnRate = Mathf.DegToRad(140.0f);
        public float TurnRateAtTopSpeed = Mathf.DegToRad(70.0f);
        public float TurnFalloff = 0.5f;
        public float SteerResponse = 8.0f;
        public float Grip = 28.0f;
        public float SlideRecovery = 12.0f;
        public float SlideAlign = 2.0f;
        public float SlideRedirect = 0.8f;
        public float SlideCoastDrag = 0.6f;
        public float SlideHoldStart = 3.0f;
        public float SlideHoldFull = 10.0f;
        public float SlideAssistSpeed = 33.0f;
        public float SlideSpeedLoss = 0.6f;

        // [drift]
        public float DriftGrip = 22.0f;
        public float DriftTurnMultiplier = 1.6f;
        public float DriftAlignMultiplier = 0.85f;
        public float DriftKick = Mathf.DegToRad(70.0f);
        public float DriftHop = 1.25f;
        public float DriftMinSpeed = 10.0f;
        public float DriftHoldAngle = Mathf.DegToRad(12.0f);
        public float DriftHoldAngleSlow = Mathf.DegToRad(20.0f);
        public float DriftHoldResponse = 10.0f;
        public float DriftLean = 6.0f;
        public float DriftBumpHeight = 0.22f;
        public float DriftBumpTime = 0.35f;

        // [jets]
        public float JetTurnPush = 8.0f;
        public float JetDriftTurnPush = 45.0f;
        public float JetSwapPush = 40.0f;
        public float JetSwapYawBoost = 1.4f;
        public float JetSwapKick = Mathf.DegToRad(50.0f);
        public float JetAirControl = 0.35f;
        public float JetAirLevel = 3.0f;
        public float JetLandLevel = 7.0f;

        // [momentum]
        public float MomentumMax = 14.0f;
        public float MomentumClimb = 0.55f;
        public float MomentumWindow = 4.0f;
        public float MomentumBrakeLoss = 12.0f;
        public float MomentumLiftLoss = 1.0f;
        public float MomentumFollowSlack = 4.0f;
        public float MomentumCrashKeep = 0.5f;

        // [boost]
        public float BoostWideRate = 0.4f;
        public float BoostWideSteer = 0.1f;
        public float BoostTightSteer = 0.5f;
        public float BoostMinTurn = Mathf.DegToRad(5.0f);
        public float BoostMinSlide = 8.0f;
        public float BoostChargeTime1 = 0.47f;
        public float BoostChargeTime2 = 1.8f;
        public float BoostPush1 = 9.4f;
        public float BoostTime1 = 0.5f;
        public float BoostPush2 = 16.0f;
        public float BoostTime2 = 1.1f;
        public float BoostOverspeed = 0.08f;
        public float BoostOverspeedDrag = 1.5f;
        public float BoostWallHitLoss = 6.0f;

        // [energy]
        public EnergyTuning Energy { get; } = new EnergyTuning();

        // [pads]
        public PadTuning Pads { get; } = new PadTuning();

        // [camera]
        public float CameraDistance = 6.5f;
        public float CameraHeight = 2.4f;
        public float CameraLookAhead = 6.0f;
        public float CameraFollowSharpness = 10.0f;
        public float CameraFov = 75.0f;
        public float CameraVelocityFollow = 0.35f;
        public float CameraTurnSharpness = 6.0f;
        public float CameraSpeedCatchUp = 0.6f;
        public float CameraRunTilt = 0.6f;
        public float CameraPipeRoll = 9.0f;
        public float CameraBoostBack = 3.0f;
        public float CameraBoostDrop = 0.45f;
        public float CameraBoostShake = 0.05f;
        public float CameraHitShake = 0.22f;
        public float SnowmanCost = 0.25f, SnowmanMost = 0.35f;
        public float CameraBoostStreaks = 0.5f;

        // [surface]
        public float OffRoadTopSpeed = 0.55f;
        public float OffRoadAccel = 0.6f;
        public float OffRoadGrip = 0.55f;
        public float OffRoadSlowdown = 1.6f;
        public float WaterTopSpeed = 0.95f;
        public float WaterAccel = 0.8f;
        public float WaterGrip = 0.3f;
        public float WaterSlowdown = 0.3f;
        public float SandTopSpeed = 0.72f;
        public float SandAccel = 0.75f;
        public float SandGrip = 0.8f;
        public float SandSlowdown = 1.2f;
        public float IceAccel = 0.85f;
        public float IceGrip = 0.28f;
        public float RunGrip = 0.35f;
        public float RunFollow = 4.0f;
        public float RunCarry = 4.0f;
        public float RunLetGo = 0.6f;     // share of it lost while steering up the wall of an ice run that is open at the top
        public float RunHold = 14.0f;
        public float PipeHoldSpeed = 30.0f;
        public float PipeHold = 40.0f;

        // [start]
        public float StartStepTime = 1.0f;
        public float StartRestartStepTime = 1.0f;
        public float StartReadyTime = 1.0f;
        public float StartRestartReadyTime = 0.0f;
        public float StartGoTime = 0.8f;
        public float StartBoostEnergy = 0.3f;
        public float StartBoostAt = 1.5f;
        public float StartBoostWindow = 0.5f;
        public float StartBoostEdge = 0.05f;

        // [hud]
        public bool HudMirror = true;
        public int HudMirrorWidth = 960;
        public int HudMirrorEvery = 1;
        public float HudGaugeSize = 1.0f;
        public float HudGaugeOpacity = 0.6f;
        public float HudMapOpacity = 0.85f;

        /// <summary>
        /// Where to read tuning from. In the editor that's the project's own file.
        /// In an exported game it's craft.cfg next to the .exe (copied there on
        /// first run if missing), so the numbers can still be edited live.
        /// </summary>
        public static string ResolvePath()
        {
            if (OS.HasFeature("editor"))
            {
                return DefaultPath;
            }

            string external = OS.GetExecutablePath().GetBaseDir().PathJoin("craft.cfg");
            if (FileAccess.FileExists(external))
            {
                return external;
            }

            string defaults = FileAccess.GetFileAsString(DefaultPath);
            using FileAccess file = FileAccess.Open(external, FileAccess.ModeFlags.Write);
            if (file == null || string.IsNullOrEmpty(defaults))
            {
                return DefaultPath; // Folder not writable: fall back to the built-in copy.
            }

            file.StoreString(defaults);
            return external;
        }

        /// <summary>
        /// Reads the file into this object. Returns false (and keeps the old values)
        /// if the file can't be read. A car's own sections (such as [light.drive]) win over
        /// the shared ones, which are the Kingfisher's.
        /// </summary>
        public bool Load(string path, out string message, string car = null)
        {
            var file = new ConfigFile();
            Error err = file.Load(path);
            if (err != Error.Ok)
            {
                message = $"Could not read {path} ({err}). Kept previous values.";
                return false;
            }

            UseCarNumbers(file, car);

            HoverHeight = Get(file, "hover", "hover_height", HoverHeight);
            RayLength = Get(file, "hover", "ray_length", RayLength);
            Spring = Get(file, "hover", "spring", Spring);
            Damping = Get(file, "hover", "damping", Damping);
            Gravity = Get(file, "hover", "gravity", Gravity);
            AngularDamp = Get(file, "hover", "angular_damp", AngularDamp);
            CurveSupport = Mathf.Clamp(Get(file, "hover", "curve_support", CurveSupport), 0.0f, 2.0f);
            MaxTiltRate = Mathf.Max(0.5f, Get(file, "hover", "max_tilt_rate", MaxTiltRate));
            BumpStop = Mathf.Max(0.0f, Get(file, "hover", "bump_stop", BumpStop));
            Mass = Mathf.Clamp(Get(file, "hover", "mass", Mass), 100.0f, 10000.0f);

            Acceleration = Get(file, "drive", "acceleration", Acceleration);
            MaxSpeed = Mathf.Max(1.0f, Get(file, "drive", "max_speed", MaxSpeed));
            CoastDrag = Get(file, "drive", "coast_drag", CoastDrag);
            CoastStop = Mathf.Clamp(Get(file, "drive", "coast_stop", CoastStop), 0.0f, 20.0f);
            CoastShare = Mathf.Clamp(Get(file, "drive", "coast_share", CoastShare), 0.0f, 2.0f);
            BrakeDecel = Get(file, "drive", "brake_decel", BrakeDecel);
            ReverseAcceleration = Get(file, "drive", "reverse_acceleration", ReverseAcceleration);
            ReverseMaxSpeed = Get(file, "drive", "reverse_max_speed", ReverseMaxSpeed);

            TurnRate = Mathf.DegToRad(Get(file, "steering", "turn_rate", Mathf.RadToDeg(TurnRate)));
            TurnRateAtTopSpeed = Mathf.DegToRad(Get(file, "steering", "turn_rate_at_top_speed", Mathf.RadToDeg(TurnRateAtTopSpeed)));
            TurnFalloff = Mathf.Max(0.05f, Get(file, "steering", "turn_falloff", TurnFalloff));
            SteerResponse = Get(file, "steering", "steer_response", SteerResponse);
            Grip = Get(file, "steering", "grip", Grip);
            SlideRecovery = Get(file, "steering", "slide_recovery", SlideRecovery);
            SlideAlign = Get(file, "steering", "slide_align", SlideAlign);
            SlideRedirect = Mathf.Clamp(Get(file, "steering", "slide_redirect", SlideRedirect), 0.0f, 1.0f);
            SlideCoastDrag = Mathf.Max(0.0f, Get(file, "steering", "slide_coast_drag", SlideCoastDrag));
            SlideHoldStart = Mathf.Max(0.0f, Get(file, "steering", "slide_hold_start", SlideHoldStart));
            SlideHoldFull = Mathf.Max(SlideHoldStart, Get(file, "steering", "slide_hold_full", SlideHoldFull));
            SlideAssistSpeed = Mathf.Max(0.0f, Get(file, "steering", "slide_assist_speed", SlideAssistSpeed));
            SlideSpeedLoss = Mathf.Max(0.0f, Get(file, "steering", "slide_speed_loss", SlideSpeedLoss));

            DriftGrip = Get(file, "drift", "grip", DriftGrip);
            DriftTurnMultiplier = Get(file, "drift", "turn_multiplier", DriftTurnMultiplier);
            DriftAlignMultiplier = Get(file, "drift", "align_multiplier", DriftAlignMultiplier);
            DriftKick = Mathf.DegToRad(Get(file, "drift", "kick", Mathf.RadToDeg(DriftKick)));
            DriftHop = Get(file, "drift", "hop", DriftHop);
            DriftMinSpeed = Get(file, "drift", "min_speed", DriftMinSpeed);
            DriftHoldAngle = Mathf.DegToRad(Mathf.Clamp(Get(file, "drift", "hold_angle", Mathf.RadToDeg(DriftHoldAngle)), 0.0f, 40.0f));
            DriftHoldAngleSlow = Mathf.DegToRad(Mathf.Clamp(Get(file, "drift", "hold_angle_slow", Mathf.RadToDeg(DriftHoldAngleSlow)), 0.0f, 40.0f));
            DriftHoldResponse = Mathf.Max(0.0f, Get(file, "drift", "hold_response", DriftHoldResponse));
            DriftLean = Mathf.Max(0.0f, Get(file, "drift", "lean", DriftLean));
            DriftBumpHeight = Get(file, "drift", "bump_height", DriftBumpHeight);
            DriftBumpTime = Get(file, "drift", "bump_time", DriftBumpTime);

            JetTurnPush = Get(file, "jets", "turn_push", JetTurnPush);
            JetDriftTurnPush = Get(file, "jets", "drift_turn_push", JetDriftTurnPush);
            JetSwapPush = Get(file, "jets", "swap_push", JetSwapPush);
            JetSwapYawBoost = Get(file, "jets", "swap_yaw_boost", JetSwapYawBoost);
            JetSwapKick = Mathf.DegToRad(Get(file, "jets", "swap_kick", Mathf.RadToDeg(JetSwapKick)));
            JetAirControl = Mathf.Clamp(Get(file, "jets", "air_control", JetAirControl), 0.0f, 1.0f);
            JetAirLevel = Get(file, "jets", "air_level", JetAirLevel);
            JetLandLevel = Get(file, "jets", "land_level", JetLandLevel);

            MomentumMax = Mathf.Max(0.0f, Get(file, "momentum", "max_extra", MomentumMax));
            MomentumClimb = Mathf.Max(0.0f, Get(file, "momentum", "climb_rate", MomentumClimb));
            MomentumWindow = Mathf.Max(0.5f, Get(file, "momentum", "climb_window", MomentumWindow));
            MomentumBrakeLoss = Mathf.Max(0.0f, Get(file, "momentum", "brake_loss", MomentumBrakeLoss));
            MomentumLiftLoss = Mathf.Max(0.0f, Get(file, "momentum", "lift_loss", MomentumLiftLoss));
            MomentumFollowSlack = Mathf.Max(0.0f, Get(file, "momentum", "follow_slack", MomentumFollowSlack));
            MomentumCrashKeep = Mathf.Clamp(Get(file, "momentum", "crash_keep", MomentumCrashKeep), 0.0f, 1.0f);

            BoostMinSlide = Mathf.Max(0.0f, Get(file, "boost", "min_slide", BoostMinSlide));
            BoostWideRate = Mathf.Clamp(Get(file, "boost", "wide_rate", BoostWideRate), 0.0f, 1.0f);
            BoostWideSteer = Mathf.Clamp(Get(file, "boost", "wide_steer", BoostWideSteer), -0.4f, 0.9f);
            BoostTightSteer = Mathf.Clamp(Get(file, "boost", "tight_steer", BoostTightSteer), BoostWideSteer + 0.05f, 1.0f);
            BoostMinTurn = Mathf.DegToRad(Mathf.Max(0.0f, Get(file, "boost", "min_turn", Mathf.RadToDeg(BoostMinTurn))));
            BoostChargeTime1 = Mathf.Max(0.05f, Get(file, "boost", "charge_time_1", BoostChargeTime1));
            BoostChargeTime2 = Mathf.Max(BoostChargeTime1, Get(file, "boost", "charge_time_2", BoostChargeTime2));
            BoostPush1 = Mathf.Max(0.0f, Get(file, "boost", "push_1", BoostPush1));
            BoostTime1 = Mathf.Max(0.0f, Get(file, "boost", "time_1", BoostTime1));
            BoostPush2 = Mathf.Max(0.0f, Get(file, "boost", "push_2", BoostPush2));
            BoostTime2 = Mathf.Max(0.0f, Get(file, "boost", "time_2", BoostTime2));
            BoostOverspeed = Mathf.Clamp(Get(file, "boost", "overspeed", BoostOverspeed), 0.0f, 0.5f);
            BoostOverspeedDrag = Mathf.Max(0.0f, Get(file, "boost", "overspeed_drag", BoostOverspeedDrag));
            BoostWallHitLoss = Mathf.Max(1.0f, Get(file, "boost", "wall_hit_loss", BoostWallHitLoss));

            Energy.Load(file);
            Pads.Load(file);

            CameraDistance = Get(file, "camera", "distance", CameraDistance);
            CameraHeight = Get(file, "camera", "height", CameraHeight);
            CameraLookAhead = Get(file, "camera", "look_ahead", CameraLookAhead);
            CameraFollowSharpness = Get(file, "camera", "follow_sharpness", CameraFollowSharpness);
            CameraFov = Mathf.Clamp(Get(file, "camera", "fov", CameraFov), 30.0f, 120.0f);
            CameraVelocityFollow = Mathf.Clamp(Get(file, "camera", "velocity_follow", CameraVelocityFollow), 0.0f, 1.0f);
            CameraTurnSharpness = Get(file, "camera", "turn_sharpness", CameraTurnSharpness);
            CameraSpeedCatchUp = Mathf.Clamp(Get(file, "camera", "speed_catch_up", CameraSpeedCatchUp), 0.0f, 1.0f);

            CameraRunTilt = Mathf.Clamp(Get(file, "camera", "run_tilt", CameraRunTilt), 0.0f, 1.0f);
            CameraPipeRoll = Mathf.Clamp(Get(file, "camera", "pipe_roll", CameraPipeRoll), 1.0f, 40.0f);
            CameraBoostBack = Mathf.Clamp(Get(file, "camera", "boost_back", CameraBoostBack), 0.0f, 10.0f);
            CameraBoostDrop = Mathf.Clamp(Get(file, "camera", "boost_drop", CameraBoostDrop), 0.0f, 1.5f);
            CameraBoostShake = Mathf.Clamp(Get(file, "camera", "boost_shake", CameraBoostShake), 0.0f, 0.5f);
            CameraHitShake = Mathf.Clamp(Get(file, "camera", "hit_shake", CameraHitShake), 0.0f, 1.0f);
            SnowmanCost = Mathf.Clamp(Get(file, "surface", "snowman_cost", SnowmanCost), 0.0f, 0.9f);
            SnowmanMost = Mathf.Clamp(Get(file, "surface", "snowman_most", SnowmanMost), 0.0f, 0.9f);
            CameraBoostStreaks = Mathf.Clamp(Get(file, "camera", "boost_streaks", CameraBoostStreaks), 0.0f, 1.0f);

            OffRoadTopSpeed = Mathf.Clamp(Get(file, "surface", "offroad_top_speed", OffRoadTopSpeed), 0.1f, 1.0f);
            OffRoadAccel = Mathf.Clamp(Get(file, "surface", "offroad_accel", OffRoadAccel), 0.1f, 1.0f);
            OffRoadGrip = Mathf.Clamp(Get(file, "surface", "offroad_grip", OffRoadGrip), 0.05f, 1.0f);
            OffRoadSlowdown = Mathf.Clamp(Get(file, "surface", "offroad_slowdown", OffRoadSlowdown), 0.0f, 10.0f);
            WaterTopSpeed = Mathf.Clamp(Get(file, "surface", "water_top_speed", WaterTopSpeed), 0.1f, 1.0f);
            WaterAccel = Mathf.Clamp(Get(file, "surface", "water_accel", WaterAccel), 0.1f, 1.0f);
            WaterGrip = Mathf.Clamp(Get(file, "surface", "water_grip", WaterGrip), 0.05f, 1.0f);
            WaterSlowdown = Mathf.Clamp(Get(file, "surface", "water_slowdown", WaterSlowdown), 0.0f, 10.0f);
            SandTopSpeed = Mathf.Clamp(Get(file, "surface", "sand_top_speed", SandTopSpeed), 0.1f, 1.0f);
            SandAccel = Mathf.Clamp(Get(file, "surface", "sand_accel", SandAccel), 0.1f, 1.0f);
            SandGrip = Mathf.Clamp(Get(file, "surface", "sand_grip", SandGrip), 0.05f, 1.0f);
            SandSlowdown = Mathf.Clamp(Get(file, "surface", "sand_slowdown", SandSlowdown), 0.0f, 10.0f);

            IceAccel = Mathf.Clamp(Get(file, "surface", "ice_accel", IceAccel), 0.1f, 1.0f);
            IceGrip = Mathf.Clamp(Get(file, "surface", "ice_grip", IceGrip), 0.05f, 1.0f);
            RunGrip = Mathf.Clamp(Get(file, "surface", "run_grip", RunGrip), 0.05f, 1.0f);
            RunCarry = Mathf.Clamp(Get(file, "surface", "run_carry", RunCarry), 0.0f, 20.0f);
            RunLetGo = Mathf.Clamp(Get(file, "surface", "run_let_go", RunLetGo), 0.0f, 1.0f);
            RunHold = Mathf.Clamp(Get(file, "surface", "run_hold", RunHold), 0.0f, 60.0f);
            RunFollow = Mathf.Clamp(Get(file, "surface", "run_follow", RunFollow), 0.0f, 20.0f);
            PipeHoldSpeed = Mathf.Clamp(Get(file, "surface", "pipe_hold_speed", PipeHoldSpeed), 1.0f, 80.0f);
            PipeHold = Mathf.Clamp(Get(file, "surface", "pipe_hold", PipeHold), 0.0f, 200.0f);

            StartStepTime = Mathf.Clamp(Get(file, "start", "step_time", StartStepTime), 0.1f, 3.0f);
            StartRestartStepTime = Mathf.Clamp(Get(file, "start", "restart_step_time", StartRestartStepTime), 0.1f, 3.0f);
            StartReadyTime = Mathf.Clamp(Get(file, "start", "ready_time", StartReadyTime), 0.0f, 5.0f);
            StartRestartReadyTime = Mathf.Clamp(Get(file, "start", "restart_ready_time", StartRestartReadyTime), 0.0f, 5.0f);
            StartGoTime = Mathf.Clamp(Get(file, "start", "go_time", StartGoTime), 0.0f, 3.0f);
            StartBoostEnergy = Mathf.Clamp(Get(file, "start", "boost_energy", StartBoostEnergy), 0.0f, 1.0f);
            StartBoostAt = Mathf.Clamp(Get(file, "start", "boost_at", StartBoostAt), 0.0f, 9.0f);
            StartBoostWindow = Mathf.Clamp(Get(file, "start", "boost_window", StartBoostWindow), 0.02f, 3.0f);
            StartBoostEdge = Mathf.Clamp(Get(file, "start", "boost_edge", StartBoostEdge), 0.0f, 1.0f);

            HudMirror = Get(file, "hud", "mirror", HudMirror ? 1.0f : 0.0f) > 0.5f;
            HudMirrorWidth = Mathf.RoundToInt(Get(file, "hud", "mirror_resolution", HudMirrorWidth));
            HudMirrorEvery = Mathf.RoundToInt(Get(file, "hud", "mirror_every", HudMirrorEvery));
            HudGaugeSize = Mathf.Clamp(Get(file, "hud", "gauge_size", HudGaugeSize), 0.5f, 1.6f);
            HudGaugeOpacity = Mathf.Clamp(Get(file, "hud", "gauge_opacity", HudGaugeOpacity), 0.05f, 1.0f);
            HudMapOpacity = Mathf.Clamp(Get(file, "hud", "map_opacity", HudMapOpacity), 0.1f, 1.0f);

            message = "Tuning loaded.";
            return true;
        }

        /// <summary>
        /// Lay a car's own sections over the shared ones: [light.drive] over [drive], and so on.
        /// Everything that reads the file afterwards gets that car's numbers.
        /// </summary>
        private static void UseCarNumbers(ConfigFile file, string car)
        {
            string start = car + ".";
            ConfigFile own = file;
            if (car != null && !System.Array.Exists(file.GetSections(), s => s.StartsWith(start)))
            {
                // A craft.cfg kept from before this car existed: use the numbers it was built with.
                own = new ConfigFile();
                own.Load(DefaultPath);
            }

            foreach (string section in own.GetSections())
            {
                if (car != null && section.StartsWith(start))
                {
                    foreach (string key in own.GetSectionKeys(section))
                    {
                        file.SetValue(section.Substring(start.Length), key, own.GetValue(section, key));
                    }
                }
            }
        }

        internal static float Get(ConfigFile file, string section, string key, float fallback)
        {
            Variant value = file.GetValue(section, key, fallback);
            if (value.VariantType == Variant.Type.Float || value.VariantType == Variant.Type.Int)
            {
                return value.AsSingle();
            }

            GD.PushWarning($"craft.cfg: [{section}] {key} is not a number, using {fallback}.");
            return fallback;
        }
    }
}
