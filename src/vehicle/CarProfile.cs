using System;

namespace HoverRacer
{
    /// <summary>One of a car's engine sounds, with the name shown for it.</summary>
    public sealed record EngineChoice(string Label, EngineVoice Voice);

    /// <summary>
    /// What makes a car itself: its name and its engine sounds. Add a second car as another
    /// entry here. Id is what saved settings go by, so a car can be renamed without losing them.
    /// </summary>
    public sealed record CarProfile(string Id, string Name, params EngineChoice[] Engines)
    {
        // To rename the car, change "Kingfisher" on the next line. Nothing else uses the name.
        public static readonly CarProfile First = new CarProfile("car_1", "Kingfisher",
            new EngineChoice("Less hiss", EngineVoice.Classic),
            new EngineChoice("Even less hiss", EngineVoice.ClassicSoft));

        /// <summary>The car being driven.</summary>
        public static CarProfile Current { get; } = First;

        /// <summary>Which of its engine sounds is on, kept between runs.</summary>
        public int EngineIndex { get; private set; } = Math.Clamp(GameSettings.LoadEngine(Id), 0, Engines.Length - 1);
        public EngineChoice Engine => Engines[EngineIndex];

        /// <summary>Switch to the car's next (or previous) engine sound, round and round.</summary>
        public void StepEngine(int direction = 1)
        {
            EngineIndex = (EngineIndex + direction + Engines.Length) % Engines.Length;
            GameSettings.SaveEngine(Id, EngineIndex);
        }
    }
}
