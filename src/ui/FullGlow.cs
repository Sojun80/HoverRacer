using Godot;

namespace HoverRacer
{
    /// <summary>
    /// The look of a full energy bar, shared by the bar and the bands beside the car: colours that run
    /// along it like an aurora, which nothing else in the game does, so it stands out on every map, day
    /// or night. It comes on quickly, stays on until energy is spent, and goes out at once then.
    /// </summary>
    public sealed class FullGlow
    {
        private static readonly Color[] Run = { new Color(1.0f, 0.82f, 0.15f), new Color(1.0f, 0.25f, 0.55f), new Color(0.62f, 0.3f, 1.0f), new Color(0.1f, 0.9f, 1.0f) };
        private const float RunTime = 1.6f;  // seconds for the colours to move on by a full set
        private const float BeatTime = 0.8f; // seconds from one beat to the next

        /// <summary>0 = not full, 1 = fully lit.</summary>
        public float Lit { get; private set; }

        /// <summary>0 to 1 through each beat.</summary>
        public float Beat { get; private set; }

        /// <summary>Brightest as each beat starts, 0 to 1.</summary>
        public float Pulse => 0.5f + 0.5f * Mathf.Cos(Beat * Mathf.Tau);

        private float _run;

        /// <summary>The colour at a place along the bar, 0 to 1. Whiter at the top of each beat.</summary>
        public Color At(float place)
        {
            float t = Mathf.PosMod(place - _run, 1.0f) * Run.Length;
            int k = (int)t % Run.Length;
            return Run[k].Lerp(Run[(k + 1) % Run.Length], t - (int)t).Lerp(Colors.White, 0.35f * Pulse);
        }

        public void Update(bool full, float dt)
        {
            if (full && Lit <= 0.0f)
            {
                Beat = 0.0f; // the moment it fills is always a bright one
            }

            Lit = Mathf.MoveToward(Lit, full ? 1.0f : 0.0f, dt / 0.12f);
            Beat = (Beat + dt / BeatTime) % 1.0f;
            _run = (_run + dt / RunTime) % 1.0f;
        }
    }
}
