using Godot;
using System;

namespace HoverRacer
{
    /// <summary>
    /// The part of Main that gets a map ready behind the loading screen. A map is built, looked at once
    /// from all round the track so the graphics card has everything, and then run until it's smooth.
    /// Only then does the loading screen go and the countdown start.
    /// </summary>
    public partial class Main
    {
        private const int Stops = 28;               // places round the track it's looked at from
        private const int SmoothFrames = 12;        // in a row, before it counts as running smoothly
        private const double SmoothFrame = 0.045;   // seconds
        private const double SettleAtMost = 4.0;    // a slow PC never gets that smooth, so it doesn't wait for ever

        private enum LoadStep { None, Words, Look, Settle }

        private LoadStep _loadStep;
        private int _loadMode, _loadCount, _smooth;
        private int _warm = -1;                     // the mode that has been looked at all round, at this DETAIL level
        private double _settled;
        private ulong _lastFrame;
        private Action _loadStart, _loadDone;
        private Camera3D _scout;

        /// <summary>True while a map is being made ready: nothing counts down and no key does anything.</summary>
        public bool IsLoading => _loadStep != LoadStep.None;

        public string LoadingName => _loadMode == 0 ? "the test space" : TrackName(_loadMode);

        /// <summary>0 to 1, for the bar on the loading screen.</summary>
        public float LoadProgress => _loadStep switch
        {
            LoadStep.Look => 0.4f + 0.5f * _loadCount / Stops,
            LoadStep.Settle => 0.9f + 0.1f * Mathf.Clamp(_smooth / (float)SmoothFrames, 0.0f, 1.0f),
            _ => 0.1f,
        };

        /// <summary>
        /// Show the loading screen, then do `start`, which builds the map and gets the run ready, then get the
        /// map running smoothly. `done` is called as the loading screen goes.
        /// </summary>
        public void Load(int mode, Action start, Action done = null)
        {
            CancelLoad();
            _loadMode = mode;
            _loadStart = start;
            _loadDone = done;
            _loadCount = 3; // frames, so the loading words are on screen first
            _loadStep = LoadStep.Words;
            _menu.Show(MainMenu.Screen.Loading);
        }

        private void CancelLoad()
        {
            _loadStep = LoadStep.None;
            _loadStart = _loadDone = null;
            EndScout();
        }

        /// <summary>Called every frame, paused or not.</summary>
        public void LoadTick()
        {
            ulong now = Time.GetTicksUsec();
            double frame = (now - _lastFrame) * 1e-6;
            _lastFrame = now;
            switch (_loadStep)
            {
                case LoadStep.Words:
                    if (--_loadCount > 0) return;
                    bool known = _warm == _loadMode && _mode == _loadMode;
                    _loadStart();
                    _loadCount = 0;
                    _loadStep = LoadStep.Look;
                    if (known || _track == null) Settle();
                    break;

                case LoadStep.Look:
                    if (_loadCount >= Stops) { Settle(); break; }
                    Scout(_loadCount++);
                    break;

                case LoadStep.Settle:
                    // The real view now, with the display and the mirror, behind the loading screen.
                    _settled += frame;
                    _smooth = frame < SmoothFrame ? _smooth + 1 : 0;
                    if (_smooth < SmoothFrames && _settled < SettleAtMost) return;
                    _warm = _mode;
                    Action done = _loadDone;
                    CancelLoad();
                    _menu.Show(MainMenu.Screen.Hidden);
                    done?.Invoke();
                    break;
            }
        }

        private void Settle()
        {
            EndScout();
            _loadStep = LoadStep.Settle;
            _settled = 0.0;
            _smooth = 0;
            SetHudVisible(true);
            GetTree().Paused = false; // the cars are held on the line, and the countdown waits: see _PhysicsProcess
        }

        /// <summary>Look down the road from one of the stops, on the main road and then the alternate route.</summary>
        private void Scout(int stop)
        {
            if (_scout == null)
            {
                AddChild(_scout = new Camera3D { Name = "Scout", Near = 0.1f, Far = 4000.0f, Fov = 95.0f, ProcessMode = ProcessModeEnum.Always, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
                _scout.MakeCurrent();
            }

            int onBranch = _track.Branch != null ? Stops / 4 : 0, onMain = Stops - onBranch;
            TrackPath road = stop < onMain ? _track : _track.Branch;
            int i = stop < onMain ? stop * road.Count / onMain : (stop - onMain) * (road.Count - 2) / onBranch;
            Vector3 at = road.Points[i] + Vector3.Up * 3.0f;
            _scout.GlobalTransform = new Transform3D(Basis.Identity, at).LookingAt(at + road.Tangents[i] * 10.0f, Vector3.Up);
        }

        private void EndScout()
        {
            if (_scout == null) return;
            _scout.ClearCurrent();
            _scout.QueueFree();
            _scout = null;
            GetNode<ChaseCamera>("ChaseCamera").MakeCurrent();
        }
    }
}
