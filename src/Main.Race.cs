using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// The part of Main that runs races between several cars, on this PC alone or over a
    /// network. Time trial and the test space don't come through here.
    /// </summary>
    public partial class Main
    {
        private const double ResultsAfter = 1.5; // seconds from your finish to the results screen

        private Race _race;
        private double _sinceFinish;
        private bool _resultsShown;

        /// <summary>The race being run, or null in time trial and the test space.</summary>
        public Race CurrentRace => _race;

        /// <summary>Racing with other PCs. Off until the player hosts or joins.</summary>
        public NetSession Net { get; private set; }

        /// <summary>Modes a race can be on, in the menu's order.</summary>
        public static readonly int[] RaceTracks = { 1, 2, 4, 3, 5, 6, 7, PipeMode };
        public static bool IsRaceTrack(int mode) => System.Array.IndexOf(RaceTracks, mode) >= 0;
        public static string TrackName(int mode) => mode >= 0 && mode < ModeNames.Length ? ModeNames[mode] : "";

        /// <summary>Whether opening a menu may freeze the game: not while other PCs or computer drivers are still racing.</summary>
        public bool MenuPauses => _race == null || (!Net.On && !(_race.Player?.Finished ?? false));

        private void MakeNetwork()
        {
            Net = new NetSession { Name = "Net" };
            Net.NameTracks(TrackName);
            AddChild(Net);
            Net.SetUpRace += (setup, tuning) => Load(setup.Mode,
                () => StartRace(setup, false, car => TuningNumbers.With(TuningFor(car), car, tuning)),
                () => Net.Loaded(_race));
            Net.BackToLobby += () =>
            {
                CancelLoad();
                EndRace();
                _menu.Show(MainMenu.Screen.Lobby);
            };
            Net.Ended += why =>
            {
                CancelLoad();
                EndRace();
                _menu.NetEnded(why);
            };
            Net.Notice += what =>
            {
                _hud.ShowNotice(what);
                _menu.NetNotice(what);
            };
        }

        /// <summary>
        /// Set up a race and count it down. At most one entrant is Driver.Player, and
        /// that one gets the car the camera and the HUD already follow.
        /// </summary>
        public Race StartRace(RaceSetup setup, bool countdown = true, System.Func<CarProfile, CraftTuning> tuningFor = null)
        {
            EndRace();
            Light = setup.Light;
            SetMode(setup.Mode);
            _lapTimer = null;
            _ghost.Begin(null, null); // no ghost, and no lap records from a race
            _craft.TopSpeedOffset = 0.0f;
            _race = new Race(_track, setup, _craft, tuningFor ?? TuningFor);
            _hud.ApplyTuning(_craft.Tuning); // it may be another car than the one picked in the menu
            _audio.SetEngine(_craft.Profile.Engine.Voice);
            AddChild(_race);
            CrashTrail.Note($"race set up, {_race.Racers.Count} cars, {setup.Laps} laps, {_craft.Profile.Name}");
            _race.PlayerPutBack += why =>
            {
                _audio.PutBack(why.StartsWith("Splash"));
                CrashTrail.Note("put back: " + why);
                _hud.ShowNotice(why + "\nGhost until you're up to speed");
            };
            _race.PlayerSolid += () => _hud.ShowNotice("Solid again");
            _race.Knocked += (a, b, speed, at) =>
            {
                if (a == _race.Player || b == _race.Player) _audio.Knock(speed);
            };
            _sinceFinish = 0.0;
            _resultsShown = false;
            _hud.SetRace(_race);
            _loose?.PutBack();
            SwitchObstacles();
            _countdown.Stop();
            _startBoost.Begin();
            _startLights?.Show(0, false);
            if (countdown)
            {
                CountDown();
            }

            return _race;
        }

        /// <summary>This PC's handling numbers, for everyone in a race it hosts.</summary>
        public float[] SharedTuning()
        {
            return TuningNumbers.From(TuningFor);
        }

        /// <summary>Loaded, and waiting on the line for someone else to be.</summary>
        public void Waiting(string words)
        {
            _hud.ShowNotice(words);
        }

        /// <summary>A race on this PC against AI racers, with the player on the last starting spot.</summary>
        public void StartSoloRace(int mode, int laps, int cars, AiLevel level, bool catchUp, LightChoice light = default, int alternateLaps = 1, bool obstacles = false)
        {
            var you = new[] { new Entrant("You", Driver.Player, 0, CarProfile.Current.Id) };
            StartRace(new RaceSetup(mode, laps, AiRoster.FillGrid(you, cars)) { Level = level, CatchUp = catchUp, Light = light, AlternateLaps = alternateLaps, Obstacles = obstacles });
        }

        /// <summary>Snowmen and the like: in a race when it was set up with them, in a time trial only in DEBUG MODE.</summary>
        public void SwitchObstacles()
        {
            _obstacles?.Switch(_race != null ? _race.Setup.Obstacles : DebugMode.On);
        }

        /// <summary>The same race again, from the grid.</summary>
        public void Rematch()
        {
            if (Net.On)
            {
                Net.RaceAgain();
                return;
            }

            _sinceFinish = 0.0;
            _resultsShown = false;
            _race.ToTheGrid();
            _hud.SetRace(_race);
            CountDown();
        }

        private void CountDown()
        {
            _loose?.PutBack();
            _obstacles?.PutBack();
            _hud.WipeSnow();
            CraftTuning t = _craft.Tuning;
            _countdown.Begin(t.StartStepTime, t.StartGoTime, t.StartReadyTime);
            _startBoost.Begin();
            _startLights?.Show(_countdown.Lit, false);
        }

        /// <summary>Take the other cars away and go back to a time trial on the same track. Nothing happens if there is no race.</summary>
        public void EndRace()
        {
            if (_race == null)
            {
                return;
            }

            _race.QueueFree();
            _race = null;
            CarPaint.Apply(_craft, 0);
            _craft.SeeThrough(false, default);
            _craft.Visible = true;
            _craft.Controls = new PlayerControls();
            _craft.SetStartTransform(_track.SpawnTransform(-6));
            _craft.RequestReset();
            _lapTimer = new LapTimer(_track) { Explores = true };
            PutPlayerIn(CarProfile.Current);
            _ghost.Begin(MakeTrack(_mode), _lapTimer); // the track as defined: building it changed some walls
            _hud.SetWrongWay(false);
            _hud.SetRace(null);
            SwitchObstacles();
            BeginCountdown(false);
        }

        private void TickRace(double delta)
        {
            CraftTuning t = _craft.Tuning;
            if (_race.Player != null) TimeTheStart(_craft);
            bool go = Net.On && !_race.Started
                ? Net.Now == NetSession.Phase.Racing && _countdown.CountTo(Net.UntilGo, t.StartStepTime, t.StartGoTime, t.StartReadyTime)
                : _countdown.Update(delta);
            if (go)
            {
                _race.Go();
                _race.Player?.Craft.Energy.Earn(_startBoost.Go());
            }

            _startLights?.Show(_countdown.Lit, !_countdown.Counting && _countdown.Lit > 0);
            Racer me = _race.Player;
            if (me?.Craft.Controls is PlayerControls hands)
            {
                hands.HandsOff = _menu.Current != MainMenu.Screen.Hidden;
            }

            _race.Tick(delta);
            Net.RaceTick();
            _audio.Race(_mode, _countdown, _startBoost, me?.Laps, delta);
            _hud.SetWrongWay(_race.Started && me != null && !me.Finished && me.Laps.WrongWay);
            ShowLapBoard();
            _hud.SetTrouble(Net.Trouble ? "CONNECTION TROUBLE" : "");
            if (me != null)
            {
                _hud.SetLap(me.Lap, _race.LapCount);
                string best = me.BestLap > 0 ? FormatTime(me.BestLap) : "--";
                _hud.SetRaceText($"{_track.Name}\n{FormatTime(me.Finished ? me.FinishTime : _race.Clock)}\nLap {FormatTime(me.Laps.CurrentLapTime)}   Best {best}");
            }

            if (me != null && (me.Finished || _race.Over) && !_resultsShown)
            {
                _sinceFinish += delta;
                if (_sinceFinish > ResultsAfter)
                {
                    _resultsShown = true;
                    CrashTrail.Note("race finished");
                    _menu.Show(MainMenu.Screen.Results);
                }
            }
        }

        /// <summary>The board over the line shows the lap that the next car to cross it will start.</summary>
        private void ShowLapBoard()
        {
            int lap = 0;
            float nearest = float.MaxValue;
            float round = _track.Count * TrackPath.Step;
            foreach (Racer racer in _race.Racers)
            {
                float left = round - Mathf.PosMod(racer.Distance, round);
                if (racer.Distance > 0.0f && !racer.Finished && !racer.Left && left < Mathf.Min(nearest, 500.0f))
                {
                    nearest = left;
                    lap = racer.Lap + 1;
                }
            }

            _lapBoard?.Show(lap, _race.LapCount);
        }

        /// <summary>Keys that still work in a race. No track switching or top speed keys here.</summary>
        private void RaceKeys()
        {
            if (_menu.Current != MainMenu.Screen.Hidden)
            {
                return;
            }

            if (Input.IsActionJustPressed(InputSetup.Restart) && _race.Started && _race.Player is { Finished: false } me)
            {
                me.Laps.AskPutBack();
            }

            if (Input.IsActionJustPressed(InputSetup.ToggleMirror)) _hud.ToggleMirror();
        }
    }
}
