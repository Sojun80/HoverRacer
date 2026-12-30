using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Turns the left stick into single steps for the menus. A stick sends a stream of positions, and
    /// each one past halfway would count as another press. Here a push is one step, and holding it steps
    /// again at a calm pace. The D-pad and the keyboard don't come through here.
    /// </summary>
    public sealed class StickSteps
    {
        private const float Push = 0.5f, LetGo = 0.3f;         // how far over counts as pushed, and as let go again
        private const float FirstWait = 0.5f, NextWait = 0.25f; // seconds until a held stick steps again, and after that

        private readonly Dictionary<int, Vector2> _sticks = new Dictionary<int, Vector2>(); // by controller
        private Vector2 _way;  // the way it is being held, or zero
        private float _wait;   // seconds until the next step
        private bool _quiet;   // no steps until it has been let go

        /// <summary>Follow the stick. True if the event was about it.</summary>
        public bool Follow(InputEvent e)
        {
            if (e is not InputEventJoypadMotion { Axis: JoyAxis.LeftX or JoyAxis.LeftY } m) return false;
            Vector2 at = _sticks.GetValueOrDefault(m.Device);
            if (m.Axis == JoyAxis.LeftX) at.X = m.AxisValue;
            else at.Y = m.AxisValue;
            _sticks[m.Device] = at;
            return true;
        }

        /// <summary>Another screen: a stick still held from before (steering, say) does nothing until it's let go.</summary>
        public void Hush()
        {
            _quiet = true;
        }

        /// <summary>Call every frame a menu is open. The menu action to press now, or null.</summary>
        public string Tick(float dt)
        {
            Vector2 at = Vector2.Zero;
            foreach (Vector2 stick in _sticks.Values)
            {
                if (stick.LengthSquared() > at.LengthSquared()) at = stick;
            }

            if (_quiet)
            {
                _way = Vector2.Zero;
                if (Mathf.Max(Mathf.Abs(at.X), Mathf.Abs(at.Y)) >= LetGo) return null;
                _quiet = false;
            }

            // It keeps to the way it was pushed until that is let go, so a slightly crooked push doesn't go two ways.
            if (_way != Vector2.Zero && at.Dot(_way) >= LetGo)
            {
                _wait -= Mathf.Min(dt, 0.1f);
                if (_wait > 0.0f) return null;
                _wait += NextWait;
                return Action();
            }

            bool across = Mathf.Abs(at.X) >= Mathf.Abs(at.Y);
            float far = across ? at.X : at.Y;
            _way = Mathf.Abs(far) < Push ? Vector2.Zero : (across ? Vector2.Right : Vector2.Down) * Mathf.Sign(far);
            _wait = FirstWait;
            return _way == Vector2.Zero ? null : Action();
        }

        private string Action() => _way.X < 0.0f ? "ui_left" : (_way.X > 0.0f ? "ui_right" : (_way.Y < 0.0f ? "ui_up" : "ui_down"));
    }
}
