using Godot;

namespace HoverRacer
{
    /// <summary>
    /// What drives a car: a person at this PC, a computer driver, or nobody. The car
    /// calls Update once per physics tick, before it moves, and then reads the values.
    /// Give a car its driver with HoverCraft.Controls. (A car driven on another PC has
    /// no controls here at all: it is shown where that PC says it is.)
    /// </summary>
    public abstract class CarControls
    {
        /// <summary>0 to 1.</summary>
        public float Throttle { get; protected set; }
        /// <summary>0 to 1. Brakes, then reverses.</summary>
        public float Brake { get; protected set; }
        /// <summary>-1 (left) to +1 (right).</summary>
        public float Steer { get; protected set; }
        /// <summary>Held to drift. Let go to be paid the boost.</summary>
        public bool Drift { get; protected set; }
        /// <summary>Held to spend energy on speed.</summary>
        public bool Boost { get; protected set; }

        /// <summary>
        /// Work out this tick's values. Called during the start countdown too, when the
        /// car ignores everything but the throttle's sound and glow.
        /// </summary>
        public abstract void Update(HoverCraft craft, double delta);
    }

    /// <summary>The person at this PC: keyboard or controller, through the actions in InputSetup.</summary>
    public sealed class PlayerControls : CarControls
    {
        /// <summary>Set while a menu is open over a race that can't pause: the car just glides.</summary>
        public bool HandsOff { get; set; }

        public override void Update(HoverCraft craft, double delta)
        {
            float steer = InputSetup.GetSteer(); // every tick, so it knows which key came last
            Throttle = HandsOff ? 0.0f : Input.GetActionStrength(InputSetup.Throttle);
            Brake = HandsOff ? 0.0f : Input.GetActionStrength(InputSetup.Brake);
            Steer = HandsOff ? 0.0f : steer;
            Drift = !HandsOff && Input.IsActionPressed(InputSetup.Drift);
            Boost = !HandsOff && Input.IsActionPressed(InputSetup.Boost);
        }
    }

    /// <summary>Nobody: brakes gently to a stop. Only tests use it now: a car that has finished its race drives itself on.</summary>
    public sealed class ParkControls : CarControls
    {
        public override void Update(HoverCraft craft, double delta)
        {
            float forward = craft.LinearVelocity.Dot(-craft.GlobalTransform.Basis.Z);
            Brake = forward > 3.0f ? 0.35f : 0.0f;
        }
    }
}
