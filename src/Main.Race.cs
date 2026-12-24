using Godot;
using System.Linq;

namespace HoverRacer
{
    /// <summary>The part of Main that runs races between several cars. Time trial and the test space don't come through here.</summary>
    public partial class Main
    {
        private Race _race;

        /// <summary>The race being run, or null in time trial and the test space.</summary>
        public Race CurrentRace => _race;

        /// <summary>
        /// Set up a race and count it down. Exactly one entrant at most is Driver.Player, and
        /// that one gets the car the camera and the HUD already follow.
        /// </summary>
        public Race StartRace(RaceSetup setup, bool countdown = true)
        {
            EndRace();
            SetMode(setup.Mode);
            _lapTimer = null;
            _ghost.Begin(null, null); // no ghost, and no lap records from a race
            _race = new Race(_track, setup, _craft, TuningFor);
            _hud.ApplyTuning(_craft.Tuning); // it may be another car than the one picked in the menu
            _audio.SetEngine(_craft.Profile.Engine.Voice);
            AddChild(_race);
            _audio.SetRivals(_race.Racers.Where(r => r != _race.Player).Select(r => r.Craft).ToList());
            _race.PlayerPutBack += why =>
            {
                _audio.PutBack(why.StartsWith("Splash"));
                _hud.ShowStatus(why);
            };
            if (countdown)
            {
                CountDown();
            }

            return _race;
        }

        /// <summary>The same race again, from the grid.</summary>
        public void Rematch()
        {
            _race.ToTheGrid();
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

            _audio.SetRivals(null);
            _race.QueueFree();
            _race = null;
            CarPaint.Apply(_craft, 0);
            _craft.Controls = new PlayerControls();
            _craft.SetStartTransform(_track.SpawnTransform(-6));
            _craft.RequestReset();
            _lapTimer = new LapTimer(_track);
            PutPlayerIn(CarProfile.Current);
            _ghost.Begin(MakeTrack(_mode), _lapTimer); // the track as defined: building it changed some walls
            _hud.SetWrongWay(false);
            BeginCountdown(false);
        }

        private void TickRace(double delta)
        {
            if (_countdown.Update(delta))
            {
                _race.Go();
            }

            _startLights?.Show(_countdown.Lit, !_countdown.Counting && _countdown.Lit > 0);
            _race.Tick(delta);
            Racer me = _race.Player;
            _audio.Race(_mode, _countdown, me?.Laps, delta);
            _hud.SetWrongWay(_race.Started && me != null && !me.Finished && me.Laps.WrongWay);
            if (me != null)
            {
                _hud.SetLap(me.Lap);
                _hud.SetRaceText($"{_track.Name}\n{FormatTime(me.Finished ? me.FinishTime : _race.Clock)}\n{Race.Ordinal(me.Place)} of {_race.Racers.Count}");
            }
        }

        /// <summary>Keys that still work in a race. No track switching or top speed keys here.</summary>
        private void RaceKeys()
        {
            if (Input.IsActionJustPressed(InputSetup.Restart) && _race.Started)
            {
                _race.Player?.Laps.AskPutBack();
            }

            if (Input.IsActionJustPressed(InputSetup.ToggleMirror)) _hud.ToggleMirror();
            if (Input.IsActionJustPressed(InputSetup.ToggleHelp)) _hud.ToggleHelp();
        }
    }
}
