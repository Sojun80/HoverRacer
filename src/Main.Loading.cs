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
        private const int Stops = 28;               // places round the track it's looked at from, down the road
        private const int BackStops = 7;            // of those, looked at back up the road too
        private const int RoofStopsAtMost = 32;     // inside logs, tunnels, caves and undersea runs, both ways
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
        private readonly System.Collections.Generic.List<(TrackPath road, int i, bool back)> _stops = new();

        /// <summary>True while a map is being made ready: nothing counts down and no key does anything.</summary>
        public bool IsLoading => _loadStep != LoadStep.None;

        public string LoadingName => _loadMode == 0 ? "the test space" : TrackName(_loadMode);

        /// <summary>0 to 1, for the bar on the loading screen.</summary>
        public float LoadProgress => _loadStep switch
        {
            LoadStep.Look => 0.4f + 0.5f * _loadCount / Mathf.Max(_stops.Count, 1),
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
            CrashTrail.Note($"loading {ModeNames[mode]}");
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
                    _stops.Clear();
                    if (known || _track == null) Settle();
                    break;

                case LoadStep.Look:
                    if (_stops.Count == 0) PlanStops(); // a frame after the map is built, so its solid parts are in place
                    if (_loadCount >= _stops.Count) { Settle(); break; }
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
                    CrashTrail.Note("loaded");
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

        /// <summary>
        /// Where to look from: down the road from stops all round the main road and the alternate route, back up
        /// it from some of them, and both ways from inside every stretch with a roof over the road (a hollow log,
        /// a tunnel, a cave, an undersea tube, a covered passage). Things seen only from in there, like the log's
        /// own bark, would otherwise first be drawn in the race, and the first drawing of a new look can stall.
        /// </summary>
        private void PlanStops()
        {
            int onBranch = _track.Branch != null ? Stops / 4 : 0, onMain = Stops - onBranch;
            for (int stop = 0; stop < Stops; stop++)
            {
                TrackPath road = stop < onMain ? _track : _track.Branch;
                int i = stop < onMain ? stop * road.Count / onMain : (stop - onMain) * (road.Count - 2) / onBranch;
                _stops.Add((road, i, false));
                if (stop % (Stops / BackStops) == 0) _stops.Add((road, i, true));
            }

            var roofed = new System.Collections.Generic.List<(TrackPath road, int i, bool back)>();
            PhysicsDirectSpaceState3D space = GetViewport().World3D.DirectSpaceState;
            foreach (TrackPath road in new[] { _track, _track.Branch })
            {
                if (road == null) continue;
                int from = -1, last = -10;
                for (int i = 0; i <= road.Count; i += 2)
                {
                    bool roof = i < road.Count && Roofed(space, road, i);
                    if (roof) { if (from < 0 || i - last > 6) { AddRun(roofed, road, from, last); from = i; } last = i; }
                }

                AddRun(roofed, road, from, last);

                // The city's covered passages have no solid roof to find, and its food court and tower have looks of their own.
                foreach (CityFeature f in road.Features)
                {
                    if (f.Kind == CityFeatureKind.Passage) AddRun(roofed, road, f.From, f.To);
                    else if (f.Kind is CityFeatureKind.FoodCourt or CityFeatureKind.Tower) AddRun(roofed, road, f.From, f.From + 4);
                }
            }

            // A map with very many: an even spread of them.
            for (int k = 0; k < roofed.Count && k < RoofStopsAtMost; k++)
            {
                _stops.Add(roofed[roofed.Count <= RoofStopsAtMost ? k : k * roofed.Count / RoofStopsAtMost]);
            }
        }

        /// <summary>Something solid not far over the road: a ceiling, not the open sky or a tree's crown far up.</summary>
        private static bool Roofed(PhysicsDirectSpaceState3D space, TrackPath road, int i)
        {
            Vector3 at = road.Points[i] + Vector3.Up * 2.5f;
            return SolidRay.Cast(space, at, at + Vector3.Up * 30.0f).Hit;
        }

        /// <summary>One roofed stretch: looked at both ways from its middle, and from near each end on a long one.</summary>
        private static void AddRun(System.Collections.Generic.List<(TrackPath road, int i, bool back)> into, TrackPath road, int from, int to)
        {
            if (from < 0 || to - from < 4) return; // under a bridge or a sign: seen well enough from outside
            to = Mathf.Min(to, road.Count - 1);
            int mid = (from + to) / 2;
            into.Add((road, mid, false));
            into.Add((road, mid, true));
            if (to - from > 60)
            {
                into.Add((road, from + 4, false));
                into.Add((road, to - 4, true));
            }
        }

        /// <summary>Look along the road from one of the stops.</summary>
        private void Scout(int stop)
        {
            if (_scout == null)
            {
                AddChild(_scout = new Camera3D { Name = "Scout", Near = 0.1f, Far = 4000.0f, Fov = 95.0f, ProcessMode = ProcessModeEnum.Always, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
                _scout.MakeCurrent();
            }

            (TrackPath road, int i, bool back) = _stops[stop];
            Vector3 at = road.Points[i] + Vector3.Up * 3.0f;
            _scout.GlobalTransform = new Transform3D(Basis.Identity, at).LookingAt(at + road.Tangents[i] * (back ? -10.0f : 10.0f), Vector3.Up);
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
