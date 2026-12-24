using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Records every lap and replays the best one as a ghost. The first lap,
    /// from the countdown, races your best standing start; every lap after that
    /// races your best lap of all, by whichever route it took. Each car has its own
    /// best times and ghosts, so you always race the car you are in. It only watches the
    /// lap timer and the car, so laps and times are the same with it on or off.
    /// </summary>
    public partial class GhostRace : Node3D
    {
        private const double FadeAfterFinish = 0.7; // seconds the ghost carries on over the line

        private readonly Dictionary<string, TrackRecord> _records = new Dictionary<string, TrackRecord>();
        private HoverCraft _craft;
        private Node3D _body; // the car as drawn, so the ghost leans and hops the way it did
        private GhostCar _car;
        private bool _on = true;
        private string _name;
        private float[] _layout;
        private TrackRecord _record;
        private GhostLap _recording;
        private int _lap;

        /// <summary>Whether the ghost is shown. Laps are recorded either way.</summary>
        public bool On
        {
            get => _on;
            set
            {
                _on = value;
                if (!value)
                {
                    _car.Visible = false;
                }
            }
        }

        /// <summary>The lap the ghost is replaying now, or null.</summary>
        public GhostLap Racing => _record == null ? null : (_lap <= 1 ? _record.BestStart : _record.BestLap);

        public void Follow(HoverCraft craft)
        {
            _craft = craft;
            _body = craft.Model;
            _car = new GhostCar { Name = "GhostCar", Player = craft };
            AddChild(_car);
        }

        /// <summary>What a record is kept under: the track's name for the first car, as it was when
        /// there was only one, and the name with the car's Id for the others.</summary>
        private string Key(string trackName)
        {
            return _craft.Profile == CarProfile.First ? trackName : $"{trackName}-{_craft.Profile.Id}";
        }

        /// <summary>A track's saved record in the car being driven. Pass the track before it is built, as defined.</summary>
        public TrackRecord RecordFor(TrackPath track)
        {
            return RecordFor(track.Name, GhostStore.LayoutOf(track));
        }

        private TrackRecord RecordFor(string trackName, float[] layout)
        {
            string key = Key(trackName);
            if (!_records.TryGetValue(key, out TrackRecord record))
            {
                record = GhostStore.Load(key, layout);
                _records[key] = record;
            }

            return record;
        }

        /// <summary>The car has changed: look like it, and use its own records on the track being driven.</summary>
        public void SwitchCar(LapTimer timer)
        {
            _body = _craft.Model;
            _car.SetShape(_craft.Profile.Shape);
            if (timer != null && _name != null)
            {
                _record = RecordFor(_name, _layout);
                timer.LoadBests(_record.Best, _record.BestMain, _record.BestAlternate);
            }

            Restart();
        }

        /// <summary>Start on a track, or null for the open floor. Gives the lap timer its saved best times.</summary>
        public void Begin(TrackPath track, LapTimer timer)
        {
            _record = track == null ? null : RecordFor(track);
            _name = track?.Name;
            _layout = track == null ? null : GhostStore.LayoutOf(track);
            timer?.LoadBests(_record.Best, _record.BestMain, _record.BestAlternate);
            Restart();
        }

        /// <summary>Back to the start line: drop the lap being recorded.</summary>
        public void Restart()
        {
            _recording = null;
            _lap = 0;
            _car.Visible = false;
        }

        /// <summary>Call every physics tick after the lap timer, except during the countdown.</summary>
        public void Tick(LapTimer timer)
        {
            Transform3D here = _body.GlobalTransform;
            if (_recording != null && timer.Lap == _lap + 1)
            {
                FinishLap(timer, here);
                _recording = null;
            }

            if (_recording == null || timer.Lap != _lap)
            {
                _recording = new GhostLap();
                _lap = timer.Lap;
            }

            double time = timer.CurrentLapTime;
            _recording.Record(time, here);

            GhostLap ghost = Racing;
            if (!_on || ghost == null || time > ghost.LapTime + FadeAfterFinish)
            {
                _car.Visible = false;
                return;
            }

            _car.Strength = 1.0f - Mathf.Clamp((float)((time - ghost.LapTime) / FadeAfterFinish), 0.0f, 1.0f);
            _car.Place(ghost.At(time));
        }

        private void FinishLap(LapTimer timer, Transform3D here)
        {
            double time = timer.LastLapTime;
            _recording.Finish(time, here);
            bool changed = timer.BestMainTime != _record.BestMain || timer.BestAlternateTime != _record.BestAlternate;
            _record.BestMain = timer.BestMainTime;
            _record.BestAlternate = timer.BestAlternateTime;
            if (_record.Best < 0.0 || time < _record.Best)
            {
                _record.Best = time;
                _record.BestLap = _recording.Complete ? _recording : null;
                changed = true;
            }

            if (_lap == 1 && _recording.Complete && (_record.BestStart == null || time < _record.BestStart.LapTime))
            {
                _record.BestStart = _recording;
                changed = true;
            }

            if (changed)
            {
                GhostStore.Save(Key(_name), _layout, _record);
            }
        }

        public override void _ExitTree()
        {
            GhostStore.Finish();
            // Let .NET finish tidying up before Godot closes, or it can complain on the way out,
            // or crash: a big map leaves thousands of small objects behind.
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
        }
    }
}
