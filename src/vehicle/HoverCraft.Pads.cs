using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The push from a >>> strip (BoostPads). It adds to a drift boost and to the energy
    /// boost, costs nothing, and each strip starts it afresh, so a run of them keeps it going.
    /// </summary>
    public partial class HoverCraft
    {
        private static readonly Color PadColor = new Color(1.0f, 0.62f, 0.05f); // the strips' own amber
        private float _padTimer;
        private Node _lastPad;

        /// <summary>True while a boost pad is pushing.</summary>
        public bool IsPadBoosting => _padTimer > 0.0f;

        /// <summary>Goes up with each pad crossed, for tests and for a sound later.</summary>
        public int PadsCrossed { get; private set; }

        /// <summary>The craft has just run over a pad that points along `way`. Backwards over it does nothing.</summary>
        public void CrossPad(Node pad, Vector3 way)
        {
            if (_puppet || Held || Tuning.Pads.Time <= 0.0f || LinearVelocity.Dot(way) <= 0.0f)
            {
                return;
            }

            if (IsPadBoosting && pad == _lastPad)
            {
                return; // bobbed off it and back on
            }

            _lastPad = pad;

            _padTimer = Tuning.Pads.Time;
            PadsCrossed++;
        }
    }
}
