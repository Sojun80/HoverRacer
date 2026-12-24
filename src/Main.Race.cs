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
        private const double ResultsAfter = 2.5; // seconds from your finish to the results screen

        private Race _race;
        private double _sinceFinish;
        private bool _resultsShown;
        private (RaceSetup Setup, float[] Tuning)? _toLoad; // a network race to load once "loading" is on screen
        private int _loadIn;

        /// <summary>The race being run, or null in time trial and the test space.</summary>
        public Race CurrentRace => _race;

        /// <summary>Racing with other PCs. Off until the player hosts or joins.</summary>
        public NetSession Net { get; private set; }

        /// <summary>Modes a race can be on, in the menu's order.</summary>
        public static readonly int[] RaceTracks = { 1, 2, 4, 3 };
        public static bool IsRaceTrack(int mode) => System.Array.IndexOf(RaceTracks, mode) >= 0;
        public static string TrackName(int mode) => mode >= 0 && mode < ModeNames.Length ? ModeNames[mode] : "";

        /// <summary>Whether opening a menu may freeze the game: not while other PCs or computer drivers are still racing.</summary>
        public bool MenuPauses => _race == null || (!Net.On && !(_race.Player?.Finished ?? false));

        private void MakeNetwork()
        {
            Net = new NetSession { Name = "Net" };
            Net.NameTracks(TrackName);
            AddChild(Net);
            Net.SetUpRace += (setup, tuning) =>
            {
                _toLoad = (setup, tuning);
                _loadIn = 3; // frames, so the loading words are on screen first
                _menu.Show(MainMenu.Screen.Loading);
            };
            Net.BackToLobby += () =>
            {
                EndRace();
                _menu.Show(MainMenu.Screen.Lobby);
            };
            Net.Ended += why =>
            {
                _toLoad = null;
                EndRace();
                _menu.NetEnded(why);
            };
            Net.Notice += what =>
            {
                _hud.ShowNotice(what);
                _menu.NetNotice(what);
            };
        }

        /// <summary>Called every frame, paused or not: loads a network race once the loading words have been drawn.</summary>
        public void LoadNetworkRace()
        {
            if (_toLoad == null || --_loadIn > 0)
            {
                return;
            }

            (RaceSetup setup, float[] tuning) = _toLoad.Value;
            _toLoad = null;
            CraftTuning own = _craft.Tuning;
            StartRace(setup, false);
            CraftTuning shared = TuningNumbers.With(own, tuning);
            foreach (Racer racer in _race.Racers) racer.Craft.ApplyTuning(shared);
            _menu.Show(MainMenu.Screen.Hidden);
            Net.Loaded(_race);
        }

        /// <summary>
        /// Set up a race and count it down. At most one entrant is Driver.Player, and
        /// that one gets the car the camera and the HUD already follow.
        /// </summary>
        public Race StartRace(RaceSetup setup, bool countdown = true)
        {
            EndRace();
            SetMode(setup.Mode);
            _lapTimer = null;
            _ghost.Begin(null, null); // no ghost, and no lap records from a race
            _craft.TopSpeedOffset = 0.0f;
            _race = new Race(_track, setup, _craft);
            AddChild(_race);
            _race.PlayerPutBack += why =>
            {
                _audio.PutBack(why.StartsWith("Splash"));
                _hud.ShowNotice(why);
            };
            _race.Knocked += (a, b, speed, at) =>
            {
                if (a == _race.Player || b == _race.Player) _audio.Knock(speed);
            };
            _sinceFinish = 0.0;
            _resultsShown = false;
            _hud.SetRace(_race);
            _countdown.Stop();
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
            if (_race == null) return TuningNumbers.From(_craft.Tuning);
            var own = new CraftTuning();
            return TuningNumbers.From(own.Load(_tuningPath, out _) ? own : _craft.Tuning);
        }

        /// <summary>Loaded, and waiting on the line for someone else to be.</summary>
        public void Waiting(string words)
        {
            _hud.ShowNotice(words);
        }

        /// <summary>A race on this PC against computer drivers, with the player on the last starting spot.</summary>
        public void StartSoloRace(int mode, int laps, int cars)
        {
            var grid = new List<Entrant>();
            for (int i = 0; i < cars - 1; i++)
            {
                grid.Add(new Entrant(ComputerNames.For(i), Driver.Computer, i + 1));
            }

            grid.Add(new Entrant("YOU", Driver.Player, 0));
            StartRace(new RaceSetup(mode, laps, grid));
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
            CraftTuning t = _craft.Tuning;
            _countdown.Begin(t.StartStepTime, t.StartGoTime);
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
            _craft.Visible = true;
            _craft.Controls = new PlayerControls();
            _craft.SetStartTransform(_track.SpawnTransform(-6));
            _craft.RequestReset();
            ReloadTuning(); // a network race may have used the host's
            _lapTimer = new LapTimer(_track);
            _ghost.Begin(MakeTrack(_mode), _lapTimer); // the track as defined: building it changed some walls
            _hud.SetWrongWay(false);
            _hud.SetRace(null);
            BeginCountdown(false);
        }

        private void TickRace(double delta)
        {
            CraftTuning t = _craft.Tuning;
            bool go = Net.On && !_race.Started
                ? Net.Now == NetSession.Phase.Racing && _countdown.CountTo(Net.UntilGo, t.StartStepTime, t.StartGoTime)
                : _countdown.Update(delta);
            if (go)
            {
                _race.Go();
            }

            _startLights?.Show(_countdown.Lit, !_countdown.Counting && _countdown.Lit > 0);
            Racer me = _race.Player;
            if (me?.Craft.Controls is PlayerControls hands)
            {
                hands.HandsOff = _menu.Current != MainMenu.Screen.Hidden;
            }

            _race.Tick(delta);
            Net.RaceTick();
            _audio.Race(_mode, _countdown, me?.Laps, delta);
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
