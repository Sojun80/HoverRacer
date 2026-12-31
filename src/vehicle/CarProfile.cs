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
        public static readonly CarProfile First = new CarProfile("car_1", "Kingfisher", "The all-rounder. Good at everything, best at nothing.", CarShape.Kingfisher, EngineBrand.Kingfisher);

        public static readonly CarProfile Light = new CarProfile("light", "Swift", "The one to start with. Quick off the line, sharp in turns. Wall hits hurt it more.", CarHulls.Kite,
            EngineBrand.Ilumeen.Of(EngineSize.Small));

        public static readonly CarProfile Heavy = new CarProfile("heavy", "Condor", "Heavy and hard to handle. Slow to get going and to turn, then the fastest of all.", CarHulls.Barrels,
            EngineBrand.Ilumeen.Of(EngineSize.Big));

        public static readonly CarProfile Kestrel = new CarProfile("kestrel", "Kestrel", "Quick exits. Release on orange and set up the next turn.", RaptorHulls.Kestrel,
            EngineBrand.Drumlok.Of(EngineSize.Small));

        public static readonly CarProfile Osprey = new CarProfile("osprey", "Osprey", "Holds speed in long slides. Commit early and wait for pink.", RaptorHulls.Osprey,
            EngineBrand.Drumlok.Of(EngineSize.Big));

        public static readonly CarProfile MagpieO = new CarProfile("magpie_o", "Magpie O",
            "Quick launch. A short, fierce energy boost for the exit.", FlightHulls.MagpieO,
            EngineBrand.Varrow.Of(EngineSize.Small));

        public static readonly CarProfile MagpieU = new CarProfile("magpie_u", "Magpie U",
            "Brakes late and changes direction fast. Keep your slides short.", FlightHulls.MagpieU,
            EngineBrand.Drumlok.Of(EngineSize.Small, tune: 0.93f, bright: 0.6f));

        public static readonly CarProfile MagpieX2 = new CarProfile("magpie_x2", "Magpie X2",
            "Heavy twin turbines. Slow to turn, strong on rough ground.", FlightHulls.MagpieX2,
            EngineBrand.Varrow.Of(EngineSize.Big));

        public static readonly CarProfile Magpie = new CarProfile("magpie", "Magpie",
            "Sidecar prototype. Lively steering, little protection in a bump.", FlightHulls.Magpie,
            EngineBrand.Drumlok.Of(EngineSize.Medium));

        public static readonly CarProfile MagpieOffset = new CarProfile("magpie_offset", "Magpie Offset",
            "Outboard booster. Smooth slides and a quick second charge.", FlightHulls.MagpieOffset,
            EngineBrand.Varrow.Of(EngineSize.Medium, tune: 0.94f, bright: 1.3f));

        public static readonly CarProfile Lyrebird = new CarProfile("lyrebird", "Lyrebird",
            "Holds a clean line at speed. Easy on energy, modest drift boosts.", FlightHulls.Lyrebird,
            EngineBrand.Ilumeen.Of(EngineSize.Medium));

        public static readonly CarProfile Chickadee = new CarProfile("chickadee", "Chickadee",
            "Jumps off the line and darts through tight turns. Short legs on the straights.", PastelHulls.Chickadee,
            EngineBrand.Ilumeen.Of(EngineSize.Small, tune: 1.06f));

        public static readonly CarProfile Flamingo = new CarProfile("flamingo", "Flamingo",
            "Balanced speed and steering. Smooth through bends, with a little extra braking bite.", PastelHulls.Flamingo,
            EngineBrand.Drumlok.Of(EngineSize.Medium, tune: 1.04f));

        public static readonly CarProfile Starling = new CarProfile("starling", "Starling",
            "Slow launch, big top speed. Turn in early and let the triple jets run.", PastelHulls.Starling,
            EngineBrand.Varrow.Of(EngineSize.Big, tune: 1.04f));

        // Variants have their own saved selection and ghosts but follow the original car's tuning.
        public string TuningId { get; init; } = Id;

        private static CarProfile Variant(CarProfile original, string id, string name, string about, CarShape shape)
        {
            return new CarProfile(id, name, about, shape, original.Engines) { TuningId = original.TuningId };
        }

        public static readonly CarProfile Twinkle = Variant(Starling, "twinkle", "Twinkle",
            "Starling with swept fins and three little stars. Turn in early.", PastelHulls.Twinkle);
        public static readonly CarProfile Butterfly = Variant(Starling, "butterfly", "Butterfly",
            "Pastel wings and one bright star. The same long turns and top speed as Starling.", PastelHulls.Butterfly);
        public static readonly CarProfile MoonBunny = Variant(Starling, "moon_bunny", "Moon Bunny",
            "Bunny ears and twin stars. Give this Starling room to run.", PastelHulls.MoonBunny);
        public static readonly CarProfile Ladybug = Variant(Chickadee, "ladybug", "Ladybug",
            "Spots, lashes and a smile. Quick off the line and nimble like Chickadee.", PastelHulls.Ladybug);

        /// <summary>Every car, in the order the menu goes through them.</summary>
        public static readonly CarProfile[] All =
        {
            Light, Kestrel, First, Osprey, Heavy,
            MagpieO, MagpieU, MagpieX2,
            Lyrebird,
            Magpie, MagpieOffset,
            Chickadee, Flamingo, Starling,
            Twinkle, Butterfly, MoonBunny, Ladybug
        };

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
