using System;

namespace HoverRacer
{
    /// <summary>One of a car's engine sounds, with the name shown for it.</summary>
    public sealed record EngineChoice(string Label, EngineVoice Voice);

    /// <summary>
    /// What makes a car itself: its name, its shape and its engine sounds. Add another car as
    /// another entry here and in All. Id is what saved settings, best times and craft.cfg go by
    /// (a car's own handling is in the [Id.xxx] sections there), so a car can be renamed without
    /// losing them.
    /// </summary>
    public sealed record CarProfile(string Id, string Name, string About, CarShape Shape, params EngineChoice[] Engines)
    {
        // To rename a car, change its name below. Nothing else uses the names.
        public static readonly CarProfile First = new CarProfile("car_1", "Kingfisher", "The all-rounder. Good at everything, best at nothing.", CarShape.Kingfisher,
            new EngineChoice("Less hiss", EngineVoice.Classic),
            new EngineChoice("Even less hiss", EngineVoice.ClassicSoft));

        public static readonly CarProfile Light = new CarProfile("light", "Swift", "The one to start with. Quick off the line, sharp in turns. Wall hits hurt it more.", CarHulls.Kite,
            new EngineChoice("Glide", EngineVoice.Glide));

        public static readonly CarProfile Heavy = new CarProfile("heavy", "Condor", "Heavy and hard to handle. Slow to get going and to turn, then the fastest of all.", CarHulls.Barrels,
            new EngineChoice("Deep", EngineVoice.Deep));

        public static readonly CarProfile Kestrel = new CarProfile("kestrel", "Kestrel", "Quick exits. Release on orange and set up the next turn.", RaptorHulls.Kestrel,
            new EngineChoice("Glide", EngineVoice.Glide));

        public static readonly CarProfile Osprey = new CarProfile("osprey", "Osprey", "Holds speed in long slides. Commit early and wait for pink.", RaptorHulls.Osprey,
            new EngineChoice("Deep", EngineVoice.Deep));

        /// <summary>Every car, in the order the menu goes through them.</summary>
        public static readonly CarProfile[] All = { Light, Kestrel, First, Osprey, Heavy };

        /// <summary>
        /// The car picked in this PC's menu, kept between runs. Only for the menus and for setting up
        /// the player's own car: every car on the track has its own HoverCraft.Profile.
        /// </summary>
        public static CarProfile Current { get; private set; } = Find(GameSettings.LoadCar()) ?? Light; // a new player starts in the Swift; a car picked before stays picked

        /// <summary>The car with this Id, or null.</summary>
        public static CarProfile Find(string id) => Array.Find(All, c => c.Id == id);

        /// <summary>Remember this as the car picked in the menu. Main.SetCar does the rest.</summary>
        public static void Choose(CarProfile car)
        {
            Current = car;
            GameSettings.SaveCar(car.Id);
        }

        /// <summary>The car a step along the list from this one, round and round.</summary>
        public CarProfile Next(int direction = 1) => All[(Array.IndexOf(All, this) + direction + All.Length) % All.Length];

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
