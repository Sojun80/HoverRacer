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

        /// <summary>
        /// In a network race: seconds since GO on the clock all the PCs share, below 0 before it.
        /// Null in a race on this PC alone.
        /// </summary>
        public Func<double> SharedClock { get; set; }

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
                    if (!racer.RunHere) racer.Craft.BecomePuppet();
                    AddChild(racer.Craft);
                    racer.Craft.AddChild(NameTag(racer));
                }

                if (racer.RunHere) racer.Craft.Controls = ControlsFor(racer);
                if (player) Computers.LinesFor(racer.Craft); // for the drive after the finish: worked out now, not at the line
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

        /// <summary>A name floating over a car. A person's can be read from far off, a computer's only from close by.</summary>
        private static Label3D NameTag(Racer racer)
        {
            bool person = !racer.Entrant.Computer;
            return new Label3D
            {
                Name = "NameTag",
                Text = racer.Name,
                Modulate = racer.Color.Lerp(Colors.White, 0.35f),
                OutlineModulate = new Color(0, 0, 0, 0.75f),
                FontSize = 64,
                OutlineSize = 18,
                PixelSize = person ? 0.0007f : 0.0085f,
                FixedSize = person,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                Position = new Vector3(0.0f, 1.9f, 0.0f),
                VisibilityRangeEnd = person ? 0.0f : 90.0f,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
        }

        /// <summary>The one place that decides what drives a car.</summary>
        private CarControls ControlsFor(Racer racer) => racer.Driver switch
        {
            Driver.Player => new PlayerControls(),
            Driver.Computer => new ComputerDriver(this, racer),
            _ => throw new InvalidOperationException("Another PC drives that one."),
        };

        /// <summary>Everyone back to their starting spot, held there, with nothing raced yet.</summary>
        public void ToTheGrid()
        {
            Clock = 0.0;
            Started = Over = false;
            _passed.Clear();
            foreach (Racer racer in _racers)
            {
                Transform3D spot = StartGrid.Place(Track, racer.Index);
                racer.Craft.Held = true;
                if (racer.RunHere)
                {
                    racer.Craft.SetStartTransform(spot);
                    racer.Craft.RequestReset();
                    racer.Craft.Controls = ControlsFor(racer);
                }
                else
                {
                    racer.Craft.ResetPuppet(spot);
                }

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
            foreach (Racer racer in _racers)
            {
                if (!racer.RunHere) racer.Craft.SetRaceTime(Started ? Clock + delta : Math.Min(0.0, SharedClock?.Invoke() ?? 0.0));
            }

            if (!Started)
            {
                return;
            }

            Clock += delta;
            if (SharedClock != null)
            {
                // Follow the shared clock smoothly, so times from different PCs can be compared.
                double off = SharedClock() - Clock;
                Clock += Math.Abs(off) > 0.1 ? off : off * 0.05;
            }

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
            if (!Over && _racers.All(r => r.Finished || r.Left || r.Entrant.Computer))
            {
                Over = true;
            }
        }

        /// <summary>Laps, put-backs and the finish, for a car this PC runs.</summary>
        private void Follow(Racer racer, double delta)
        {
            racer.Untouchable = Math.Max(0.0, racer.Untouchable - delta);
            Transform3D? putBack = racer.Laps.Update(racer.Craft, delta);
            if (putBack.HasValue)
            {
                racer.Craft.RequestTeleport(Clear(racer, putBack.Value));
                racer.Untouchable = UntouchableTime;
                if (racer == Player && !racer.Finished) PlayerPutBack?.Invoke(racer.Laps.LastEvent);
            }

            if (racer.Finished)
            {
                return; // just rolling on: its result stands
            }

            racer.BestLap = racer.Laps.BestLapTime;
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

        /// <summary>Word from the PC that runs a car, true at that race time.</summary>
        public void Hear(CarState state, double raceTime)
        {
            Racer racer = _racers[state.Car];
            if (racer.RunHere || racer.Left)
            {
                return;
            }

            racer.Craft.Tell(state, raceTime);
            racer.Laps.Show(state.Index, (state.Flags & CarState.FlagBranch) != 0, state.BranchIndex);
            racer.Untouchable = (state.Flags & CarState.FlagUntouchable) != 0 ? 1.0 : 0.0;
            if (!racer.Finished)
            {
                racer.Distance = state.Distance;
                racer.Lap = Math.Clamp((int)state.Lap, 1, LapCount);
            }
        }

        /// <summary>A car leaves the race for good: its player has gone.</summary>
        public void TakeOut(Racer racer)
        {
            if (racer.Finished)
            {
                racer.Craft.Visible = false;
                return;
            }

            racer.Left = true;
            racer.Craft.Visible = false;
            Rank();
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
            if (racer.Driver == Driver.Player)
            {
                racer.Craft.Controls = new ComputerDriver(this, racer); // the race is over for them: it drives itself on round the track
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
