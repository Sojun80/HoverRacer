using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>Who drives a car in a race.</summary>
    public enum Driver
    {
        /// <summary>The person at this PC.</summary>
        Player,
        /// <summary>A computer driver, run by this PC.</summary>
        Computer,
        /// <summary>A car another PC runs (its person's, or the host's computer drivers). Only shown here.</summary>
        Remote,
    }

    /// <summary>
    /// One line of the grid: who is in it, and in what. Paint is an index into CarPaint.Colors, Car a
    /// CarProfile Id. Leave Car out for the car picked in the menu (the player) or the Kingfisher (anyone else).
    /// </summary>
    public sealed record Entrant(string Name, Driver Driver, int Paint, string Car = "", bool RemoteComputer = false)
    {
        public CarProfile Profile => CarProfile.Find(Car) ?? (Driver == Driver.Player ? CarProfile.Current : CarProfile.First);
        /// <summary>A computer driver, whichever PC runs it.</summary>
        public bool Computer => Driver == Driver.Computer || RemoteComputer;
    }

    /// <summary>Everything needed to set up a race. Grid is in order of starting spots, front first.</summary>
    public sealed record RaceSetup(int Mode, int Laps, IReadOnlyList<Entrant> Grid)
    {
        public const int MaxCars = 8;
        public const int DefaultLaps = 4;

        /// <summary>How hard the AI racers are to beat.</summary>
        public AiLevel Level { get; init; } = AiLevel.Medium;
        /// <summary>AI racers far ahead of the people ease off and ones far behind try harder. False = a straight race.</summary>
        public bool CatchUp { get; init; } = true;
        /// <summary>Things that get in the way, on a track that has some (Obstacles).</summary>
        public bool Obstacles { get; init; }
        /// <summary>Time of day and fog.</summary>
        public LightChoice Light { get; init; }
        /// <summary>How many of the laps have to go by the alternate route, on a track that has one. At most one less than the laps.</summary>
        public int AlternateLaps { get; init; } = 1;

        /// <summary>The most laps that a race can ask for by the alternate route: 0 where there is none, and in a race of one lap.</summary>
        public static int MostAlternate(int mode, int laps) => Main.HasAlternateRoute(mode) ? laps - 1 : 0;
        /// <summary>The number picked, kept within what this track and number of laps allow.</summary>
        public static int FitAlternate(int mode, int laps, int picked)
        {
            int most = MostAlternate(mode, laps);
            return Mathf.Clamp(picked, Mathf.Min(1, most), most);
        }
    }

    /// <summary>One car in a race and how it is doing.</summary>
    public sealed class Racer
    {
        public int Index { get; init; }           // place on the starting grid, 0 = pole
        public Entrant Entrant { get; init; }
        public string Name => Entrant.Name;
        public Driver Driver => Entrant.Driver;
        public Color Color => CarPaint.Colors[Entrant.Paint % CarPaint.Colors.Length];
        public HoverCraft Craft { get; init; }
        /// <summary>Its laps and checkpoints. Also where it is on the track: Laps.Index, Laps.BranchIndex, Laps.OnAlternateRoute.</summary>
        public LapTimer Laps { get; init; }

        /// <summary>1 = leading. Kept up to date all through the race.</summary>
        public int Place { get; set; }
        /// <summary>Metres raced since the start line. Below 0 on the grid.</summary>
        public float Distance { get; set; }
        /// <summary>The lap it is on, from 1. Stops at the last one.</summary>
        public int Lap { get; set; } = 1;
        public bool Finished { get; set; }
        /// <summary>Race time over the line at the end, seconds from GO, or -1.</summary>
        public double FinishTime { get; set; } = -1;
        public double BestLap { get; set; } = -1;
        /// <summary>Out of the race: its player left.</summary>
        public bool Left { get; set; }
        /// <summary>Just put back on the road and not up to speed yet: see-through, and nothing can bump it. See Comeback.</summary>
        public bool Ghost { get; set; }
        /// <summary>Seconds it has been one.</summary>
        public double GhostTime { get; set; }

        /// <summary>Whether this PC works out how the car moves.</summary>
        public bool RunHere => Driver != Driver.Remote;
        /// <summary>Whether other cars can bump it now.</summary>
        public bool Solid => !Finished && !Left && !Ghost && !Craft.Held && (RunHere || Craft.WordAge < 0.3);
    }
}
