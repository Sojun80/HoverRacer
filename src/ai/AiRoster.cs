using System.Collections.Generic;
using System.Linq;

namespace HoverRacer
{
    /// <summary>How hard the AI racers are to beat.</summary>
    public enum AiLevel
    {
        Easy,   // for a younger player
        Medium, // a fair race
        Hard,
    }

    /// <summary>One AI racer: who it is, its colour (an index into CarPaint.Colors), and how it likes to drive.</summary>
    public sealed record AiRacer(string Name, int Paint)
    {
        /// <summary>Pace against the rest of the field, -1 (slowest) to +1 (quickest).</summary>
        public float Form { get; init; }
        /// <summary>How tightly it fits through a gap, and how late it backs out of one, 0 to 1.</summary>
        public float Bold { get; init; } = 0.5f;
        /// <summary>How much it covers its line when someone is right behind, 0 to 1.</summary>
        public float Defend { get; init; } = 0.5f;
        /// <summary>How often it gets a corner a bit wrong, 1 = average.</summary>
        public float Slips { get; init; } = 1.0f;
        /// <summary>Share of laps on which it takes a track's alternate route.</summary>
        public float Explorer { get; init; } = 0.3f;
        /// <summary>The car it drives, by CarProfile Id.</summary>
        public string Car { get; init; } = "car_1";
        /// <summary>Metres it likes to run to the right (+) or left (-) of the usual line.</summary>
        public float Side { get; init; }
    }

    /// <summary>The AI racers, in the order they join a grid. Add or rename them here.</summary>
    public static class AiRoster
    {
        public static readonly AiRacer[] Racers =
        {
            new AiRacer("Vesper", 5) { Form = 1.0f, Bold = 0.7f, Defend = 0.6f, Slips = 0.6f, Explorer = 0.25f, Side = 0.4f },
            new AiRacer("Rook", 6) { Car = "heavy", Form = 0.65f, Bold = 0.8f, Defend = 1.0f, Slips = 1.0f, Explorer = 0.1f, Side = -0.6f },
            new AiRacer("Juno", 4) { Car = "light", Form = 0.35f, Bold = 0.6f, Defend = 0.4f, Slips = 0.8f, Explorer = 0.5f, Side = 0.9f },
            new AiRacer("Pike", 2) { Form = 0.0f, Bold = 1.0f, Defend = 0.5f, Slips = 1.6f, Explorer = 0.35f, Side = -1.1f },
            new AiRacer("Tansy", 3) { Car = "light", Form = -0.3f, Bold = 0.3f, Defend = 0.2f, Slips = 0.7f, Explorer = 0.7f, Side = 1.4f },
            new AiRacer("Brick", 1) { Car = "heavy", Form = -0.65f, Bold = 0.5f, Defend = 0.9f, Slips = 1.2f, Explorer = 0.15f, Side = -0.2f },
            new AiRacer("Dot", 7) { Form = -1.0f, Bold = 0.2f, Defend = 0.1f, Slips = 1.3f, Explorer = 0.45f, Side = 0.2f },
        };

        /// <summary>The racer with that name, or one of them by number for a car with some other name.</summary>
        public static AiRacer Find(string name, int index)
        {
            return Racers.FirstOrDefault(r => r.Name == name) ?? Racers[index % Racers.Length];
        }

        /// <summary>
        /// A starting grid with the people on it and AI racers in the free spots: quickest AI
        /// in front, people at the back, so there is a pack to come through. An AI racer whose
        /// colour a person has already takes one that is free.
        /// </summary>
        public static List<Entrant> FillGrid(IReadOnlyList<Entrant> people, int cars = RaceSetup.MaxCars)
        {
            var free = Enumerable.Range(0, CarPaint.Colors.Length).Except(people.Select(p => p.Paint)).ToList();
            int count = System.Math.Clamp(cars - people.Count, 0, Racers.Length);
            // With fewer spots than racers, leave some out evenly, so there is still a quick one and a slow one.
            var chosen = Enumerable.Range(0, count).Select(k => Racers[count == 1 ? Racers.Length / 2 : k * (Racers.Length - 1) / (count - 1)]).ToList();
            foreach (AiRacer r in chosen) free.Remove(r.Paint);
            var taken = new HashSet<int>(people.Select(p => p.Paint));
            var grid = new List<Entrant>();
            foreach (AiRacer r in chosen)
            {
                int paint = r.Paint;
                if (!taken.Add(paint) && free.Count > 0)
                {
                    paint = free[0];
                    free.RemoveAt(0);
                    taken.Add(paint);
                }

                grid.Add(new Entrant(r.Name, Driver.Computer, paint, r.Car));
            }

            grid.AddRange(people);
            return grid;
        }
    }

    /// <summary>The numbers behind each level. All of them only change how the car is driven, never the car.</summary>
    public sealed record AiSkill
    {
        // Corner and Straight are for the middle of the field. Spread then sets how good the best
        // racer is and how poor the worst: raise it and first place is harder and last place easier.

        /// <summary>Share of the quickest corner speed the driver dares.</summary>
        public float Corner { get; init; }
        /// <summary>Share of the car's top speed (before momentum) it drives up to; 1 or more = flat out.</summary>
        public float Straight { get; init; }
        /// <summary>How far apart the quickest and slowest racer are (a share of pace either way).</summary>
        public float Spread { get; init; }
        /// <summary>Small mistakes per lap-minute for an average racer.</summary>
        public float Slips { get; init; }
        /// <summary>Slowest reaction to GO, in seconds.</summary>
        public float Reaction { get; init; }
        /// <summary>Whether it uses the energy boost, and how freely (0 to 1). The slowest racers use it less.</summary>
        public float Boost { get; init; }
        /// <summary>Catch-up: most pace given away when far ahead of the players, and most added when far behind. The best racers give away less, and only they and the middle ones are pushed.</summary>
        public float Ease { get; init; }
        public float Push { get; init; }
        /// <summary>Catch-up: metres between where racers with different form settle around a person. Higher = easier to beat.</summary>
        public float Yield { get; init; }

        public static AiSkill For(AiLevel level) => level switch
        {
            AiLevel.Easy => new AiSkill { Corner = 0.75f, Straight = 0.74f, Spread = 0.16f, Slips = 1.6f, Reaction = 0.8f, Boost = 0.0f, Ease = 0.20f, Push = 0.05f, Yield = 110.0f },
            AiLevel.Hard => new AiSkill { Corner = 0.95f, Straight = 1.10f, Spread = 0.10f, Slips = 0.35f, Reaction = 0.2f, Boost = 1.0f, Ease = 0.04f, Push = 0.02f },
            _ => new AiSkill { Corner = 0.88f, Straight = 0.92f, Spread = 0.12f, Slips = 0.8f, Reaction = 0.45f, Boost = 0.6f, Ease = 0.12f, Push = 0.05f, Yield = 60.0f },
        };
    }
}
