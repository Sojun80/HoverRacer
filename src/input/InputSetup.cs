using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Creates the input actions in code so the project works without editing
    /// Project Settings. You can still rebind them later in Project > Project Settings > Input Map.
    /// </summary>
    public static class InputSetup
    {
        public const string Throttle = "throttle";
        public const string Brake = "brake";
        public const string SteerLeft = "steer_left";
        public const string SteerRight = "steer_right";
        public const string Drift = "drift";
        public const string Boost = "boost";
        public const string Restart = "restart";
        public const string ReloadTuning = "reload_tuning";
        public const string ToggleHelp = "toggle_help";
        public const string ToggleMirror = "toggle_mirror";
        public const string NextEngine = "next_engine";
        public const string MarkSpot = "mark_spot";
        // Number keys match the menu's track list; the test space is on the key left of 1.
        public const string TestSpace = "track_test_space";
        public const string Track1 = "track_1_oval";
        public const string Track2 = "track_2_figure8";
        public const string Track3 = "track_3_empty";
        public const string Track4 = "track_4_midnight_skyway";
        public const string Track5 = "track_5_icefall_pass";
        public const string Track6 = "track_6_redbark_hollow";
        public const string Track7 = "track_7_rustfall_canyon";
        public const string Track8 = "track_8_pipe_oval";
        public const string NextTrack = "next_track";
        public const string Pause = "pause_menu";
        public const string TopSpeedUp = "top_speed_up";
        public const string TopSpeedDown = "top_speed_down";
        public const string TopSpeedReset = "top_speed_reset";

        private static float _lastSteerDirection = 1.0f;

        /// <summary>
        /// Steering from -1 (left) to +1 (right). If both steer keys are held, the
        /// one pressed most recently wins, so rolling from D to A (or A to D)
        /// steers the new way straight away instead of cancelling out. Call once
        /// per physics tick.
        /// </summary>
        public static float GetSteer()
        {
            if (Input.IsActionJustPressed(SteerLeft))
            {
                _lastSteerDirection = -1.0f;
            }

            if (Input.IsActionJustPressed(SteerRight))
            {
                _lastSteerDirection = 1.0f;
            }

            float left = Input.GetActionStrength(SteerLeft);
            float right = Input.GetActionStrength(SteerRight);
            if (left > 0.5f && right > 0.5f)
            {
                return _lastSteerDirection * Mathf.Max(left, right);
            }

            return Input.GetAxis(SteerLeft, SteerRight);
        }

        public static void EnsureActions()
        {
            AddMenuButtons();
            AddAction(Throttle, 0.1f, Key(Godot.Key.W), Key(Godot.Key.Up), Axis(JoyAxis.TriggerRight, 1.0f));
            AddAction(Brake, 0.1f, Key(Godot.Key.S), Key(Godot.Key.Down), Axis(JoyAxis.TriggerLeft, 1.0f));
            AddAction(SteerLeft, 0.15f, Key(Godot.Key.A), Key(Godot.Key.Left), Axis(JoyAxis.LeftX, -1.0f));
            AddAction(SteerRight, 0.15f, Key(Godot.Key.D), Key(Godot.Key.Right), Axis(JoyAxis.LeftX, 1.0f));
            AddAction(Drift, 0.5f, Key(Godot.Key.Space), Key(Godot.Key.Shift), Button(JoyButton.RightShoulder), Button(JoyButton.LeftShoulder));
            // Ctrl sits by Shift and Space for one hand, Enter is for the other; A is under the free thumb.
            AddAction(Boost, 0.5f, Key(Godot.Key.Ctrl), Key(Godot.Key.Enter), Button(JoyButton.A));
            AddAction(Restart, 0.5f, Key(Godot.Key.R), Button(JoyButton.Back));
            AddAction(ReloadTuning, 0.5f, Key(Godot.Key.T));
            AddAction(ToggleHelp, 0.5f, Key(Godot.Key.H));
            AddAction(ToggleMirror, 0.5f, Key(Godot.Key.M));
            AddAction(NextEngine, 0.5f, Key(Godot.Key.E), Button(JoyButton.DpadRight));
            AddAction(MarkSpot, 0.5f, Key(Godot.Key.F9), Button(JoyButton.RightStick));
            AddAction(TestSpace, 0.5f, Key(Godot.Key.Quoteleft));
            AddAction(Track1, 0.5f, Key(Godot.Key.Key1));
            AddAction(Track2, 0.5f, Key(Godot.Key.Key2));
            AddAction(Track3, 0.5f, Key(Godot.Key.Key3));
            AddAction(Track4, 0.5f, Key(Godot.Key.Key4));
            AddAction(Track5, 0.5f, Key(Godot.Key.Key5));
            AddAction(Track6, 0.5f, Key(Godot.Key.Key6));
            AddAction(Track7, 0.5f, Key(Godot.Key.Key7));
            AddAction(Track8, 0.5f, Key(Godot.Key.Key8));
            AddAction(Pause, 0.5f, Key(Godot.Key.Escape), Key(Godot.Key.P), Button(JoyButton.Start));
            AddAction(NextTrack, 0.5f, Key(Godot.Key.Tab), Button(JoyButton.Y));
            AddAction(TopSpeedUp, 0.5f, Key(Godot.Key.Equal), Key(Godot.Key.KpAdd), Button(JoyButton.DpadUp));
            AddAction(TopSpeedDown, 0.5f, Key(Godot.Key.Minus), Key(Godot.Key.KpSubtract), Button(JoyButton.DpadDown));
            AddAction(TopSpeedReset, 0.5f, Key(Godot.Key.Key0), Key(Godot.Key.Kp0), Button(JoyButton.DpadLeft));
        }

        /// <summary>
        /// Godot's own menu actions have no controller buttons for pick and back,
        /// so add A to ui_accept and B to ui_cancel.
        /// </summary>
        private static void AddMenuButtons()
        {
            AddEventOnce("ui_accept", Button(JoyButton.A));
            AddEventOnce("ui_cancel", Button(JoyButton.B));
        }

        private static void AddEventOnce(string action, InputEvent e)
        {
            if (InputMap.HasAction(action) && !InputMap.ActionHasEvent(action, e))
            {
                InputMap.ActionAddEvent(action, e);
            }
        }

        private static void AddAction(string name, float deadzone, params InputEvent[] events)
        {
            if (InputMap.HasAction(name))
            {
                return;
            }

            InputMap.AddAction(name, deadzone);
            foreach (InputEvent e in events)
            {
                InputMap.ActionAddEvent(name, e);
            }
        }

        private static InputEvent Key(Key key)
        {
            return new InputEventKey { PhysicalKeycode = key };
        }

        private static InputEvent Axis(JoyAxis axis, float direction)
        {
            return new InputEventJoypadMotion { Axis = axis, AxisValue = direction };
        }

        private static InputEvent Button(JoyButton button)
        {
            return new InputEventJoypadButton { ButtonIndex = button };
        }
    }
}
