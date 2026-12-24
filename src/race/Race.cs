using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HoverRacer
{
    /// <summary>
    /// A race: up to eight cars on a grid, a number of laps, places all the way round and
    /// a finish. Main makes one, adds it to the scene and calls Tick every physics tick.
    /// It makes every car but the player's own, which Main keeps between races.
    /// </summary>
    public partial class Race : Node3D
    {
        private const double UntouchableTime = 2.0; // after being put back on the road
        private const float PutBackRoom = 9.0f;     // metres kept clear of other cars when putting one back

        public TrackPath Track { get; }
        public RaceSetup Setup { get; }
        /// <summary>What the AI racers share: racing lines and where every car is.</summary>
        public AiField Computers { get; }
        public int LapCount => Setup.Laps;
        /// <summary>Every car, in grid order.</summary>
        public IReadOnlyList<Racer> Racers => _racers;
        /// <summary>Every car, first place first.</summary>
        public IReadOnlyList<Racer> Standings => _standings;
        /// <summary>The person at this PC's own car, or null when only watching.</summary>
        public Racer Player { get; }
        /// <summary>Seconds since GO. 0 until then.</summary>
        public double Clock { get; private set; }
        public bool Started { get; private set; }
        /// <summary>True once every person has finished or left.</summary>
        public bool Over { get; private set; }

        /// <summary>The player's car was put back on the road. The text says why.</summary>
        public event Action<string> PlayerPutBack;
        /// <summary>A car crossed the line for the last time.</summary>
        public event Action<Racer> CarFinished;
        /// <summary>Two cars knocked together: how fast in m/s, and where.</summary>
        public event Action<Racer, Racer, float, Vector3> Knocked;

        private readonly List<Racer> _racers = new List<Racer>();
        private readonly List<Racer> _standings;
        private readonly List<double> _passed = new List<double>(); // when the first car reached each 2 m of the race

        /// <summary>tuningFor gives each car's own handling numbers.</summary>
        public Race(TrackPath track, RaceSetup setup, HoverCraft playersCar, Func<CarProfile, CraftTuning> tuningFor)
        {
            Name = "Race";
            Track = track;
            Setup = setup;
            Computers = new AiField(this);
            for (int spot = 0; spot < setup.Grid.Count; spot++)
            {
                Entrant entrant = setup.Grid[spot];
                bool player = entrant.Driver == Driver.Player;
                var racer = new Racer
                {
                    Index = spot,
                    Entrant = entrant,
                    Craft = player ? playersCar : new HoverCraft { Name = $"Car{spot + 1}" },
                    Laps = new LapTimer(track),
                    Place = spot + 1,
                };
                _racers.Add(racer);
                racer.Craft.SetCar(entrant.Profile, tuningFor(entrant.Profile));
                if (player)
                {
                    Player = racer;
                }
                else
                {
                    AddChild(racer.Craft);
                }

                racer.Craft.Controls = ControlsFor(racer);
            }

            _standings = new List<Racer>(_racers);
            AddChild(StartGrid.Build(track, setup.Grid.Count));
        }

        public override void _Ready()
        {
            foreach (Racer racer in _racers)
            {
                CarPaint.Apply(racer.Craft, racer.Entrant.Paint);
            }

            ToTheGrid();
        }

        /// <summary>The one place that decides what drives a car.</summary>
        private CarControls ControlsFor(Racer racer) => racer.Driver switch
        {
            Driver.Player => new PlayerControls(),
            Driver.Computer => new ComputerDriver(this, racer),
            _ => new ParkControls(), // run by another PC: these are never asked
        };

        /// <summary>Everyone back to their starting spot, held there, with nothing raced yet.</summary>
        public void ToTheGrid()
        {
            Clock = 0.0;
            Started = Over = false;
            _passed.Clear();
            foreach (Racer racer in _racers)
            {
                racer.Craft.SetStartTransform(StartGrid.Place(Track, racer.Index));
                racer.Craft.RequestReset();
                racer.Craft.Held = true;
                racer.Craft.Controls = ControlsFor(racer);
                racer.Laps.LoadBests(-1, -1, -1);
                racer.Laps.Restart(StartGrid.Sample(racer.Index));
                racer.Finished = false;
                racer.FinishTime = racer.BestLap = -1;
                racer.Lap = 1;
                racer.Untouchable = 0.0;
                racer.Distance = StartGrid.Sample(racer.Index) * TrackPath.Step;
            }

            Rank();
        }

        /// <summary>GO.</summary>
        public void Go()
        {
            Started = true;
            foreach (Racer racer in _racers)
            {
                racer.Craft.Held = false;
                racer.Laps.StartClock();
            }
        }

        /// <summary>One physics tick of the race, from Main.</summary>
        public void Tick(double delta)
        {
            if (!Started)
            {
                return;
            }

            Clock += delta;
            foreach (Racer racer in _racers)
            {
                if (racer.RunHere && !racer.Left)
                {
                    Follow(racer, delta);
                }
            }

            CarBumps.Tick(Track, _racers, (float)delta, (a, b, speed, at) => Knocked?.Invoke(a, b, speed, at));
            Rank();
            NotePassing();
            if (!Over && _racers.All(r => r.Finished || r.Left || r.Entrant.Driver == Driver.Computer))
            {
                Over = true;
            }
        }

        /// <summary>Laps, put-backs and the finish, for a car this PC runs.</summary>
        private void Follow(Racer racer, double delta)
        {
            racer.Untouchable = Math.Max(0.0, racer.Untouchable - delta);
            Transform3D? putBack = racer.Laps.Update(racer.Craft, delta);
            if (putBack.HasValue && (!racer.Finished || racer.Driver == Driver.Computer))
            {
                racer.Craft.RequestTeleport(Clear(racer, putBack.Value));
                racer.Untouchable = UntouchableTime;
                if (racer == Player) PlayerPutBack?.Invoke(racer.Laps.LastEvent);
            }

            racer.BestLap = racer.Laps.BestLapTime;
            if (racer.Finished)
            {
                return;
            }

            racer.Distance = racer.Laps.Distance;
            racer.Lap = Math.Min(racer.Laps.Lap, LapCount);
            if (racer.Laps.Lap > LapCount)
            {
                Finish(racer, Clock - PastTheLine(racer));
            }
        }

        /// <summary>Seconds since the nose of the car's middle crossed the line, for a finer finish time than one tick.</summary>
        private double PastTheLine(Racer racer)
        {
            float along = (racer.Craft.GlobalPosition - Track.Points[0]).Dot(Track.Tangents[0]);
            float speed = racer.Craft.LinearVelocity.Dot(Track.Tangents[0]);
            return speed > 1.0f ? Math.Clamp(along / speed, -0.1, 0.1) : 0.0;
        }

        /// <summary>A car has finished, here or (for a car another PC runs) by that PC's word.</summary>
        public void Finish(Racer racer, double time)
        {
            if (racer.Finished)
            {
                return;
            }

            racer.Finished = true;
            racer.FinishTime = time;
            racer.Lap = LapCount;
            racer.Distance = LapCount * Track.Count * TrackPath.Step;
            if (racer.RunHere && racer.Driver != Driver.Computer) // those roll on round the track by themselves
            {
                racer.Craft.Controls = new ParkControls();
            }

            Rank();
            CarFinished?.Invoke(racer);
        }

        /// <summary>The put-back spot, moved across the road if another car is on it.</summary>
        private Transform3D Clear(Racer racer, Transform3D spot)
        {
            foreach (float across in new[] { 0.0f, 4.5f, -4.5f, 7.0f, -7.0f })
            {
                Vector3 at = spot.Origin + spot.Basis.X * across;
                if (_racers.All(o => o == racer || o.Left || o.Craft.GlobalPosition.DistanceTo(at) > (across == 0.0f ? PutBackRoom : 4.0f)))
                {
                    return new Transform3D(spot.Basis, at);
                }
            }

            return spot;
        }

        /// <summary>Finished cars by time, then the rest by how far they've come, then any that left.</summary>
        private void Rank()
        {
            _standings.Sort((a, b) =>
            {
                if (a.Left != b.Left) return a.Left ? 1 : -1;
                if (a.Finished != b.Finished) return a.Finished ? -1 : 1;
                int by = a.Finished ? a.FinishTime.CompareTo(b.FinishTime) : b.Distance.CompareTo(a.Distance);
                return by != 0 ? by : a.Index.CompareTo(b.Index);
            });
            for (int i = 0; i < _standings.Count; i++)
            {
                _standings[i].Place = i + 1;
            }
        }

        private void NotePassing()
        {
            float front = _standings.Where(r => !r.Left).Select(r => r.Distance).DefaultIfEmpty(0.0f).Max();
            while (_passed.Count * TrackPath.Step <= front)
            {
                _passed.Add(Clock);
            }
        }

        /// <summary>How many seconds a car is behind the front of the race.</summary>
        public double Behind(Racer racer)
        {
            int i = Mathf.FloorToInt(racer.Distance / TrackPath.Step);
            return racer.Place == 1 || i < 0 || i >= _passed.Count ? 0.0 : Math.Max(0.0, Clock - _passed[i]);
        }

        /// <summary>1ST, 2ND, 3RD, 4TH...</summary>
        public static string Ordinal(int place) => place + (place == 1 ? "ST" : (place == 2 ? "ND" : (place == 3 ? "RD" : "TH")));
    }
}
