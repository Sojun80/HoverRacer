using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The other cars' engines in a race, heard from where they are: louder when close, to the
    /// left or right, and a touch higher coming at you than going away. All of them together are never
    /// louder than one car right alongside, so a full grid can't bury your own engine.
    /// GameAudio makes one of these and says which cars to follow.
    /// </summary>
    public partial class RivalCars : Node
    {
        public const string Bus = "Rivals";
        private const float Alongside = 9.0f;    // metres from the camera at which a car is at full level
        private const float Farthest = 130.0f;   // metres, silent beyond this
        private const int MostLoops = 3;         // an engine's first three loops: the last is only soft air
        private const float SpeedOfSound = 343.0f;

        /// <summary>A little off your own engine's note each, so two of the same car don't blur into one.</summary>
        private static readonly float[] Tune = { 0.95f, 1.045f, 0.915f, 1.08f, 0.97f, 1.03f, 0.935f, 1.06f };

        private sealed class Rival
        {
            public HoverCraft Craft;
            public EngineVoice Voice;
            public AudioStreamPlayer3D[] Loops;
            public float[] Levels;
            public float Rev = 0.1f, Load, Boost, Tune, Near, Pitch = 1.0f;
        }

        private readonly List<Rival> _rivals = new List<Rival>();
        private bool _run;

        /// <summary>Follow these cars, or none (null). Cars that share your own car's node are left out by the caller.</summary>
        public void Follow(IReadOnlyList<HoverCraft> cars)
        {
            Silence();
            foreach (Rival rival in _rivals)
            {
                foreach (AudioStreamPlayer3D loop in rival.Loops) loop.QueueFree();
            }

            _rivals.Clear();
            for (int i = 0; cars != null && i < cars.Count; i++)
            {
                EngineVoice voice = cars[i].Profile.Engine.Voice;
                int count = Math.Min(voice.Layers.Length, MostLoops);
                var rival = new Rival { Craft = cars[i], Voice = voice, Tune = Tune[i % Tune.Length], Loops = new AudioStreamPlayer3D[count], Levels = new float[count] };
                for (int k = 0; k < count; k++)
                {
                    rival.Loops[k] = new AudioStreamPlayer3D
                    {
                        Stream = GameAudio.LoadLoop(voice.Layers[k].Sound),
                        Bus = Bus,
                        VolumeDb = -80.0f,
                        UnitSize = Alongside,
                        MaxDistance = Farthest,
                        MaxDb = 0.0f, // no louder for being closer than alongside
                        AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance,
                        AttenuationFilterCutoffHz = 4000.0f,
                        PanningStrength = 0.8f,
                    };
                    AddChild(rival.Loops[k]);
                }

                _rivals.Add(rival);
            }

            _run = false;
        }

        /// <summary>Stop every loop at once, for the game closing.</summary>
        public void Silence()
        {
            foreach (Rival rival in _rivals)
            {
                foreach (AudioStreamPlayer3D loop in rival.Loops) loop.Stop();
            }
        }

        /// <summary>Hold the loops where they are under a menu, and carry on after it.</summary>
        public void Run(bool run)
        {
            if (run == _run) return;
            _run = run;
            for (int i = 0; i < _rivals.Count; i++)
            {
                foreach (AudioStreamPlayer3D loop in _rivals[i].Loops)
                {
                    // Each starts from its own spot, or cars revving together would sound like one.
                    if (run && !loop.Playing && loop.Stream != null) loop.Play((float)loop.Stream.GetLength() * (0.13f + 0.29f * i) % (float)loop.Stream.GetLength());
                    loop.StreamPaused = !run;
                }
            }
        }

        /// <summary>Move and set every engine from what its car is doing now.</summary>
        public void Tick(Vector3 myVelocity, float level, float dt)
        {
            Camera3D ear = GetViewport().GetCamera3D();
            if (_rivals.Count == 0 || ear == null) return;

            float crowd = 0.0f;
            foreach (Rival rival in _rivals)
            {
                float near = !rival.Craft.IsVisibleInTree() ? 0.0f : Alongside / Mathf.Max(ear.GlobalPosition.DistanceTo(rival.Craft.GlobalPosition), Alongside);
                rival.Near = near;
                crowd += near * near;
            }

            float share = level / Mathf.Sqrt(Mathf.Max(1.0f, crowd));
            foreach (Rival rival in _rivals)
            {
                HoverCraft craft = rival.Craft;
                float throttle = craft.Controls.Throttle;
                rival.Load = Mathf.Lerp(rival.Load, throttle, 1.0f - Mathf.Exp(-dt / 0.07f));
                rival.Boost = craft.IsBoosting ? 1.0f : Mathf.Max(0.0f, rival.Boost - dt / 0.35f);
                float rev = GameAudio.Revs(craft, throttle, rival.Boost);
                rival.Rev = Mathf.Lerp(rival.Rev, rev, 1.0f - Mathf.Exp(-dt / (rev > rival.Rev ? 0.12f : 0.22f)));

                // How fast it is coming nearer: higher then, lower as it goes away.
                Vector3 to = (craft.GlobalPosition - ear.GlobalPosition).Normalized();
                float closing = Mathf.Clamp((myVelocity - craft.LinearVelocity).Dot(to), -80.0f, 80.0f);
                rival.Pitch = Mathf.Lerp(rival.Pitch, SpeedOfSound / (SpeedOfSound - closing), 1.0f - Mathf.Exp(-dt / 0.05f));

                var now = new EngineNow(rival.Rev, rival.Load, rival.Boost);
                for (int k = 0; k < rival.Loops.Length; k++)
                {
                    EngineLayer layer = rival.Voice.Layers[k];
                    rival.Levels[k] = Mathf.Lerp(rival.Levels[k], rival.Near > 0.0f ? layer.Level(now) * share : 0.0f, 1.0f - Mathf.Exp(-dt / layer.Attack));
                    rival.Loops[k].GlobalPosition = craft.GlobalPosition;
                    rival.Loops[k].VolumeDb = rival.Levels[k] > 0.0001f ? Mathf.LinearToDb(rival.Levels[k]) : -80.0f;
                    rival.Loops[k].PitchScale = Mathf.Clamp(layer.Pitch(now) * rival.Tune * rival.Pitch, 0.2f, 4.0f);
                }
            }
        }
    }
}
