using Godot;
using System;

namespace HoverRacer
{
    /// <summary>
    /// Things that get in the way on a track and move by themselves, like the snowmen on Icefall Pass. They are for races:
    /// OBSTACLES in the race menu switches them. A time trial never has them, so times stay fair, unless DEBUG MODE is on.
    /// Everyone in a race sees them at the same spots, because where they are comes from the race's own clock alone.
    /// To add a kind: derive from this, put it in the track's scenery, and Main finds it and does the switching.
    /// </summary>
    public abstract partial class Obstacles : Node3D
    {
        /// <summary>A car ran into one.</summary>
        public event Action<HoverCraft> Struck;

        /// <summary>Seconds since GO in a race, or null in a time trial, where they keep their own time.</summary>
        public Func<double?> RaceClock { get; set; }

        public bool On { get; private set; }

        private double _own;

        /// <summary>Seconds they have been moving for.</summary>
        protected double Now => RaceClock?.Invoke() ?? _own;

        /// <summary>Show them and let them be hit, or take them away.</summary>
        public void Switch(bool on)
        {
            On = Visible = on;
            PutBack();
        }

        /// <summary>As at the start, for a new race or time trial.</summary>
        public virtual void PutBack() { _own = 0.0; }

        public override void _Ready() { if (!On) Visible = false; }

        public override void _PhysicsProcess(double delta)
        {
            if (!On) return;
            _own += delta;
            Tick((float)delta);
        }

        protected abstract void Tick(float delta);

        protected void Hit(HoverCraft car) => Struck?.Invoke(car);
    }

    /// <summary>DEBUG MODE, under DEVELOPER in the main menu and in the pause menu: things a time trial leaves out are in it too.</summary>
    public static class DebugMode
    {
        private static bool? _on;

        public static bool On
        {
            get => _on ??= GameSettings.LoadNumber("developer", "debug", 0) > 0;
            set
            {
                _on = value;
                GameSettings.SaveNumber("developer", "debug", value ? 1 : 0);
            }
        }
    }
}
