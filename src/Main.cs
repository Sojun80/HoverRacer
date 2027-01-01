using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Builds the game in code: a big checkered floor, then one of five
    /// places to drive (the test space with pillars and turn poles, the oval,
    /// the figure 8, the Riviera Keys island, or the Midnight Skyway night-city circuit), plus the craft, camera, HUD and
    /// main menu. The game opens on the menu; while driving, ` (test space), 1 oval, 2 figure 8, 3 Riviera Keys,
    /// 4 Midnight Skyway, or Tab (gamepad Y) also switch places. Also watches tuning/craft.cfg and
    /// reloads it when you save it.
    /// </summary>
    public partial class Main : Node3D
    {
        private const float FloorSize = 4000.0f;
        private const float PillarSpacing = 80.0f;
        private const int PillarsPerSide = 16;
        private const double TuningCheckInterval = 0.5;
        private const float PoleClearRadius = 140.0f;

        // Red turn poles straight ahead of the start, each in a big clear circle,
        // for practising tight 180s.
        private static readonly Vector3[] TurnPoles =
        {
            new Vector3(0.0f, 0.0f, -300.0f),
            new Vector3(0.0f, 0.0f, -650.0f),
        };

        private static readonly string[] ModeNames = { "Test space", "Oval", "Figure 8", "Midnight Skyway", "Riviera Keys", "Icefall Pass", "Redbark Hollow", "Rustfall Waste City", "Track file", "Pipe Oval" };
        /// <summary>Any track file that isn't in the menu, named with "-- track=NAME" when the game is started.</summary>
        public const int FileMode = 8;
        /// <summary>The test track for driving upside down.</summary>
        public const int PipeMode = 9;
        /// <summary>The oval, the figure 8 and the test space have only one way round.</summary>
        public static bool HasAlternateRoute(int mode) => mode >= 3 && mode != FileMode && mode != PipeMode;
        private static readonly int[] NextMode = { 1, 2, 4, 5, 3, 6, 7, 0, 0 }; // Tab order: test space, then the tracks as the menu lists them
        private const float TrackLift = 0.3f; // tracks sit just above the floor

        private HoverCraft _craft;
        private Node3D _world;
        private SpotMarker _spot;
        private int _mode = -1;
        private TrackPath _track;
        /// <summary>The map being driven or looked at: its number, its track (null in the test space) and all that stands on it.</summary>
        public int CurrentMode => _mode;
        public TrackPath CurrentTrack => _track;
        public Node3D World => _world;
        private LapTimer _lapTimer;
        private string _tuningPath;
        private Hud _hud;
        private Godot.Environment _dayEnvironment;
        private Godot.Environment _nightEnvironment;
        private Godot.Environment _coastEnvironment;
        private Godot.Environment _snowEnvironment;
        private Godot.Environment _forestEnvironment;
        private WorldEnvironment _worldEnvironment;
        private DirectionalLight3D _sun;
        private LightChoice _light = LightChoice.Load();
        private RoadLights _roadLights; // made the first time a track is driven at night
        private MeshInstance3D _floorMesh;
        private ulong _tuningModifiedTime;
        private double _tuningCheckTimer;
        private MainMenu _menu;
        private GameAudio _audio;
        private ChaseCamera _camera;
        private readonly StartCountdown _countdown = new StartCountdown();
        private readonly StartBoost _startBoost = new StartBoost();
        private Obstacles _obstacles; // what gets in the way on this track, or nothing
        private LooseItems _loose; // what cars can knock about on this track, or nothing
        private StartLights _startLights;
        private LapBoard _lapBoard;
        private readonly GhostRace _ghost = new GhostRace { Name = "Ghost" };
        private readonly double[] _bestLaps = { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1 };

        /// <summary>The track or test space being driven, for the pause menu.</summary>
        public string CurrentName => _mode >= 0 ? ModeNames[_mode] : "";

        /// <summary>Track name with the lap and times, for the pause menu.</summary>
        public string PauseSummary
        {
            get
            {
                if (_lapTimer == null)
                {
                    return CurrentName;
                }

                string best = _bestLaps[_mode] > 0 ? FormatTime(_bestLaps[_mode]) : "--";
                return $"{CurrentName}   ·   lap {_lapTimer.Lap}   ·   best {best}";
            }
        }

        /// <summary>Whether the see-through car replaying your best lap is shown. Kept between runs.</summary>
        public bool GhostOn
        {
            get => _ghost.On;
            set
            {
                _ghost.On = value;
                GameSettings.SaveGhost(value);
            }
        }

        /// <summary>Best lap on a track, saved ones included, or -1.</summary>
        public double BestLap(int mode) => mode >= 0 && mode < _bestLaps.Length ? _bestLaps[mode] : -1;

        public override void _Ready()
        {
            CrashTrail.Begin();
            // The detail slider: scenery, lighting, shadows and water all follow it.
            SceneryDetail.Level = GraphicsQuality.SliderEnabled ? GameSettings.LoadDetail() : 0.0f;
            SceneryDetail.Changed += OnDetailChanged;

            InputSetup.EnsureActions();
            FramePacing.Apply();
            CrashTrail.Note($"detail {SceneryDetail.Level:0.00}, {FramePacing.Now}, window {GetWindow().Size}, {GetWindow().Mode}, screen {DisplayServer.ScreenGetRefreshRate():0} Hz");
            BuildEnvironment();
            BuildFloor();

            _craft = new HoverCraft { Name = "HoverCraft", Position = new Vector3(0.0f, 2.0f, 0.0f) };
            AddChild(_craft);

            AddChild(_ghost);
            _ghost.Follow(_craft);
            _ghost.On = GameSettings.LoadGhost();
            LoadBestLaps();

            AddChild(_camera = new ChaseCamera { Name = "ChaseCamera", Target = _craft });

            _hud = new Hud { Name = "Hud", Craft = _craft };
            AddChild(_hud);
            AddChild(new BuildLabel { Name = "BuildLabel" });
            _spot = new SpotMarker { Name = "SpotMarker", Craft = _craft, Hud = _hud, Context = () => (_track, _lapTimer ?? _race?.Player?.Laps, _mode) };
            AddChild(_spot);
            AddChild(new HitchLog { Name = "HitchLog", Spot = _spot, Quiet = () => IsLoading || GetTree().Paused });
            AddChild(new CrashTrail { Name = "CrashTrail", Where = WhereNow });
            _hud.SetCountdown(_countdown, _startBoost);

            _audio = new GameAudio { Name = "Audio", Craft = _craft };
            AddChild(_audio);
            _craft.MaxContactsReported = 4; // lets the sound hear wall hits

            _tuningPath = CraftTuning.ResolvePath();
            ReloadTuning();

            MakeNetwork();

            // The game opens on the main menu, with Midnight Skyway behind it.
            SetMode(3);
            _menu = new MainMenu { Name = "MainMenu", Game = this };
            AddChild(_menu);
            _audio.Menu = _menu;
            // Time trial list in order of difficulty.
            _menu.SetTracks(new[]
            {
                new MainMenu.TrackEntry(1, "OVAL", "Short banked oval, flat out", 1),
                new MainMenu.TrackEntry(2, "FIGURE 8", "Jump over the crossing and a tight hairpin", 2),
                new MainMenu.TrackEntry(3, "RIVIERA KEYS", "Harbor town, a beach drop, a bridge jump and an undersea route, 4.3 km", 4),
                new MainMenu.TrackEntry(4, "MIDNIGHT SKYWAY", "Linked slides, a big jump and a high route over the roofs, 4.4 km", 3),
                new MainMenu.TrackEntry(5, "ICEFALL PASS", "Snow, slick ice and bobsled walls, with an ice cave route, 3.9 km", 5),
                new MainMenu.TrackEntry(6, "REDBARK HOLLOW", "Linked slides through giant trees, with a road in the treetops, 3.6 km", 6),
                new MainMenu.TrackEntry(7, "RUSTFALL WASTE CITY", "Heavy machines, steel bowls, four short cuts and three jumps, 6.0 km", 7),
                new MainMenu.TrackEntry(8, "PIPE OVAL", "Test track: two long pipes to drive upside down in, 4.6 km", PipeMode),
            });
            _menu.Show(MainMenu.Screen.Title);
            OpenAskedTrack();
        }

        /// <summary>Start driving a mode from the menu: from the line, even if it is the one already loaded.</summary>
        public void StartMode(int mode)
        {
            EndRace();
            Light = LightChoice.Load();
            if (mode == _mode)
            {
                RestartRun(false);
                return;
            }

            SetMode(mode);
        }

        /// <summary>To a map with its number key: nothing happens on the one you're on.</summary>
        private void GoTo(int mode)
        {
            if (mode != _mode) Load(mode, () => SetMode(mode));
        }

        /// <summary>The best laps for the menu, in the car being driven.</summary>
        private void LoadBestLaps()
        {
            for (int mode = 1; mode < _bestLaps.Length; mode++)
            {
                if (mode == FileMode && TrackFiles.Asked == "") continue;
                _bestLaps[mode] = _ghost.RecordFor(MakeTrack(mode)).Best;
            }
        }

        /// <summary>The player picks another car: body, handling, engine, best times and ghost. Whatever run was going starts again.</summary>
        public void SetCar(CarProfile car)
        {
            if (car == CarProfile.Current)
            {
                return;
            }

            CarProfile.Choose(car);
            EndRace();
            PutPlayerIn(car);
            LoadBestLaps();
            RestartRun(false);
        }

        /// <summary>Make the player's own car this one, and everything that goes with the car they're in.</summary>
        private void PutPlayerIn(CarProfile car)
        {
            _craft.SetCar(car, TuningFor(car));
            _hud.ApplyTuning(_craft.Tuning);
            _audio.SetEngine(car.Engine.Voice);
            _ghost.SwitchCar(_lapTimer);
        }

        /// <summary>The car the player is in now. In a race it can be another than the one picked in the menu.</summary>
        public CarProfile PlayersCar => _craft.Profile;

        /// <summary>A car's handling numbers: the shared ones in craft.cfg with its own on top.</summary>
        public CraftTuning TuningFor(CarProfile car)
        {
            var tuning = new CraftTuning();
            tuning.Load(_tuningPath, out _, car.TuningId);
            return tuning;
        }

        /// <summary>Back to the start line with a fresh lap. On a track this runs the
        /// countdown again: without GET READY for a quick restart, the full one otherwise.</summary>
        public void RestartRun(bool quick = true)
        {
            CrashTrail.Note($"time trial, back to the start line, {_craft.Profile.Name}");
            _craft.RequestReset();
            _lapTimer?.Restart();
            _ghost.Restart();
            BeginCountdown(quick);
        }

        /// <summary>Hold the craft on the line and count GET READY, 3, 2, 1, GO (time trial tracks only).</summary>
        private void BeginCountdown(bool quick)
        {
            _loose?.PutBack();
            _obstacles?.PutBack();
            _hud.WipeSnow();
            _startBoost.Begin();
            if (_lapTimer == null)
            {
                _countdown.Stop();
                _craft.Held = false;
                return;
            }

            CraftTuning t = _craft.Tuning;
            _countdown.Begin(quick ? t.StartRestartStepTime : t.StartStepTime, t.StartGoTime, quick ? t.StartRestartReadyTime : t.StartReadyTime);
            _craft.Held = true;
            _startLights?.Show(_countdown.Lit, false);
        }

        /// <summary>Judge the gas on the start line. Before the countdown moves on: the gas and the seconds left are then of the same tick.</summary>
        private void TimeTheStart(HoverCraft craft)
        {
            if (_countdown.Counting) _startBoost.Tick(craft.Tuning, craft.Controls.Throttle, (float)_countdown.SecondsLeft);
        }

        /// <summary>One line on what's going on, for the log that survives a crash.</summary>
        private string WhereNow()
        {
            string what = $"{(IsLoading ? "loading " : "")}{(_race != null ? "race" : "time trial")}, {CurrentName}, {_craft.Profile.Name}, {_menu.Current}";
            if (IsLoading || _menu.Current != MainMenu.Screen.Hidden) return what;
            SpotMarker.Spot spot = _spot.Where();
            Vector3 at = spot.Position;
            return $"{what}, {(spot.Sample < 0 ? "" : $"{spot.Route} route {spot.Distance:0} m, ")}x {at.X:0} y {at.Y:0} z {at.Z:0}, {_craft.LinearVelocity.Length() * 3.6f:0} km/h";
        }

        public void SetHudVisible(bool visible)
        {
            _hud.Visible = visible;
        }

        /// <summary>0 = open floor, 1 = oval, 2 = figure 8, 3 = Midnight Skyway, 4 = Riviera Keys, 5 = Icefall Pass, 6 = Redbark Hollow, 7 = Rustfall Waste City, 8 = a track file, 9 = Pipe Oval.</summary>
        public void SetMode(int mode)
        {
            EndRace();
            if (mode == _mode)
            {
                return;
            }

            CrashTrail.Note($"building {ModeNames[mode]}");
            _mode = mode;
            _world?.QueueFree();
            _world = new Node3D { Name = "World" };
            AddChild(_world);
            _lapTimer = null;
            _track = null;
            _loose = null;
            _obstacles = null;

            Transform3D start;
            if (mode == 0)
            {
                BuildPillars(_world);
                BuildTurnPoles(_world);
                _ghost.Begin(null, null);
                start = new Transform3D(Basis.Identity, new Vector3(0.0f, 2.0f, 0.0f));
            }
            else
            {
                _track = MakeTrack(mode);
                _trackModifiedTime = FileOf(mode) is string file && _track.File != null ? FileAccess.GetModifiedTime(TrackFiles.PathOf(file)) : 0;
                _lapTimer = new LapTimer(_track) { Explores = true };
                _ghost.Begin(_track, _lapTimer); // before building, which changes some walls

                Node3D circuit = TrackBuilder.Build(_track);
                _world.AddChild(circuit);
                _loose = circuit.FindChild("LooseItems", true, false) as LooseItems;
                if (_loose != null) _loose.Struck += (craft, speed) => { if (craft == _craft) _audio.Knock(speed); };
                foreach (Node node in circuit.FindChildren("*", "", true, false)) if (node is Obstacles found) _obstacles = found;
                if (_obstacles != null)
                {
                    _obstacles.RaceClock = () => _race?.Clock;
                    _obstacles.Struck += craft =>
                    {
                        if (craft != _craft) return;
                        _hud.Snow();
                        _audio.Snowman(craft.LinearVelocity.Length());
                        _camera.Jolt();
                    };
                    SwitchObstacles();
                }

                _startLights = StartLights.Build(_track);
                _world.AddChild(_startLights);
                _lapBoard = LapBoard.Build(_track);
                _world.AddChild(_lapBoard);
                start = _track.SpawnTransform(-6);
            }

            _roadLights = null;
            SetLight();
            _hud.SetTrack(_track);
            _craft.SetStartTransform(start);
            _craft.RequestReset();
            if (_track == null)
            {
                _startLights = null;
            }

            BeginCountdown(false);
            _hud.ShowStatus($"{_track?.Name ?? ModeNames[mode]}" + (_track != null ? $"  ({_track.Length:0} m lap)" : ""));
        }

        private static TrackPath MakeTrack(int mode)
        {
            TrackPath track = FileOf(mode) is string file ? TrackFiles.Make(file, mode == 1 ? TrackDefinitions.Oval : (mode == 6 ? TrackDefinitions.RedbarkHollow : TrackDefinitions.MissingTrack), out _) : mode switch
            {
                2 => TrackDefinitions.Figure8(),
                4 => TrackDefinitions.RivieraKeys(),
                5 => TrackDefinitions.IcefallPass(),
                6 => TrackDefinitions.RedbarkHollow(),
                _ => TrackDefinitions.MidnightSkyway()
            };
            track.Lift(TrackLift);
            return track;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (IsLoading) return; // the countdown waits for the map

            if (_race != null)
            {
                TickRace(delta);
                return;
            }

            if (_lapTimer == null)
            {
                _audio.Race(_mode, _countdown, _startBoost, null, delta);
                _hud.SetRaceText("");
                _hud.SetLap(0);
                _hud.SetWrongWay(false);
                return;
            }

            // Start countdown: the craft is held and the lap clock waits for GO.
            // Nothing else runs meanwhile, so the wall rescue can't fire either.
            bool counting = _countdown.Counting;
            TimeTheStart(_craft);
            if (_countdown.Update(delta))
            {
                _craft.Held = false;
                _craft.Energy.Earn(_startBoost.Go());
                _lapTimer.StartClock();
            }

            _startLights?.Show(_countdown.Lit, !_countdown.Counting && _countdown.Lit > 0);
            Transform3D? respawn = counting ? null : _lapTimer.Update(_craft, delta);
            _hud.SetWrongWay(!counting && _lapTimer.WrongWay);
            if (!counting) _ghost.Tick(_lapTimer);
            if (respawn.HasValue)
            {
                _craft.RequestTeleport(respawn.Value);
                _audio.PutBack(_lapTimer.LastEvent.StartsWith("Splash"));
                _hud.ShowStatus(_lapTimer.LastEvent);
                CrashTrail.Note("put back: " + _lapTimer.LastEvent);
            }

            _audio.Race(_mode, _countdown, _startBoost, _lapTimer, delta);
            if (_lapTimer.BestLapTime > 0 && (_bestLaps[_mode] < 0 || _lapTimer.BestLapTime < _bestLaps[_mode]))
            {
                _bestLaps[_mode] = _lapTimer.BestLapTime;
            }

            _hud.SetLap(_lapTimer.Lap);
            // The board over the line: the lap you're about to start, once lap 1 is nearly done.
            _lapBoard.Show(_lapTimer.ComingToLine ? _lapTimer.Lap + 1 : (_lapTimer.Lap > 1 ? _lapTimer.Lap : 0));
            string last = _lapTimer.LastLapTime < 0 ? "--" : FormatTime(_lapTimer.LastLapTime);
            string best = _lapTimer.BestLapTime < 0 ? "--" : FormatTime(_lapTimer.BestLapTime);
            _hud.SetRaceText($"{_track.Name}\n{FormatTime(_lapTimer.CurrentLapTime)}\nLast {last}   Best {best}{RouteText()}");
        }

        /// <summary>Best lap by each route, on tracks with an alternate route.</summary>
        private string RouteText()
        {
            if (_track.Branch == null)
            {
                return "";
            }

            string main = _lapTimer.BestMainTime < 0 ? "--" : FormatTime(_lapTimer.BestMainTime);
            string alternate = _lapTimer.BestAlternateTime < 0 ? "--" : FormatTime(_lapTimer.BestAlternateTime);
            return $"\nMain {main}   Alt {alternate}" + (_lapTimer.OnAlternateRoute ? "\nALTERNATE ROUTE" : "");
        }

        public static string FormatTime(double seconds)
        {
            int minutes = (int)(seconds / 60.0);
            return $"{minutes}:{seconds - minutes * 60.0:00.000}";
        }

        public override void _Process(double delta)
        {
            if (IsLoading) return;

            if (_race != null)
            {
                RaceKeys();
                return;
            }

            if (Input.IsActionJustPressed(InputSetup.Restart))
            {
                RestartRun();
            }

            // Number keys follow the menu's track list (1 oval, 2 figure 8, 3 Riviera Keys, 4 Midnight Skyway);
            // the key left of 1 is the test space. Tab goes through them in that order.
            if (Input.IsActionJustPressed(InputSetup.TestSpace)) GoTo(0);
            if (Input.IsActionJustPressed(InputSetup.Track1)) GoTo(1);
            if (Input.IsActionJustPressed(InputSetup.Track2)) GoTo(2);
            if (Input.IsActionJustPressed(InputSetup.Track3)) GoTo(4);
            if (Input.IsActionJustPressed(InputSetup.Track4)) GoTo(3);
            if (Input.IsActionJustPressed(InputSetup.Track5)) GoTo(5);
            if (Input.IsActionJustPressed(InputSetup.Track6)) GoTo(6);
            if (Input.IsActionJustPressed(InputSetup.Track7)) GoTo(7);
            if (Input.IsActionJustPressed(InputSetup.Track8)) GoTo(PipeMode);
            if (Input.IsActionJustPressed(InputSetup.NextTrack)) GoTo(NextMode[_mode]);

            // Top speed keys: = and - change it by 10 km/h, 0 goes back to craft.cfg.
            // Only for this session; put the number in max_speed to keep it.
            if (Input.IsActionJustPressed(InputSetup.TopSpeedUp)) ChangeTopSpeed(10.0f);
            if (Input.IsActionJustPressed(InputSetup.TopSpeedDown)) ChangeTopSpeed(-10.0f);
            if (Input.IsActionJustPressed(InputSetup.TopSpeedReset)) ChangeTopSpeed(0.0f);

            if (Input.IsActionJustPressed(InputSetup.ReloadTuning))
            {
                ReloadTuning();
            }

            if (Input.IsActionJustPressed(InputSetup.ToggleMirror))
            {
                _hud.ToggleMirror();
            }

            if (Input.IsActionJustPressed(InputSetup.NextEngine))
            {
                NextEngine();
                _hud.ShowNotice($"Engine: {_craft.Profile.Engine.Label}");
            }

            if (Input.IsActionJustPressed(InputSetup.ToggleHelp))
            {
                _hud.ToggleHelp();
            }

            CheckTuningFile(delta);
            WatchTrackFile(delta);
        }

        /// <summary>Hot reload: reload the tuning file whenever it changes on disk.</summary>
        private void CheckTuningFile(double delta)
        {
            _tuningCheckTimer -= delta;
            if (_tuningCheckTimer <= 0.0)
            {
                _tuningCheckTimer = TuningCheckInterval;
                ulong modified = FileAccess.GetModifiedTime(_tuningPath);
                if (modified != 0 && modified != _tuningModifiedTime)
                {
                    ReloadTuning();
                }
            }
        }

        /// <summary>Switch the car to its other engine sound.</summary>
        public void NextEngine(int direction = 1)
        {
            _craft.Profile.StepEngine(direction);
            _audio.SetEngine(_craft.Profile.Engine.Voice);
        }

        private void ChangeTopSpeed(float stepKmh)
        {
            float baseKmh = _craft.Tuning.MaxSpeed * 3.6f;
            if (stepKmh == 0.0f)
            {
                _craft.TopSpeedOffset = 0.0f;
            }
            else
            {
                float kmh = Mathf.Clamp(Mathf.Round((baseKmh + _craft.TopSpeedOffset * 3.6f + stepKmh) / 10.0f) * 10.0f, 150.0f, 300.0f);
                _craft.TopSpeedOffset = (kmh - baseKmh) / 3.6f;
            }

            float now = _craft.BaseTopSpeed;
            _hud.ShowStatus($"Top speed {now * 3.6f:0} km/h (craft.cfg {baseKmh:0}). To keep it, set max_speed={now:0.0} in craft.cfg.");
        }

        private void ReloadTuning()
        {
            _tuningModifiedTime = FileAccess.GetModifiedTime(_tuningPath);
            var tuning = new CraftTuning();
            bool ok = tuning.Load(_tuningPath, out string message, _craft.Profile.TuningId);
            if (ok)
            {
                _craft.ApplyTuning(tuning);
                _hud.ApplyTuning(tuning);
                _audio.LoadLevels(_tuningPath);
                foreach (Racer racer in _race?.Racers ?? System.Array.Empty<Racer>())
                {
                    if (racer.Craft != _craft) racer.Craft.ApplyTuning(TuningFor(racer.Craft.Profile));
                }
            }

            _hud.ShowStatus(message, !ok);
            GD.Print(message);
        }

        private void BuildEnvironment()
        {
            var sky = new Sky
            {
                SkyMaterial = new ProceduralSkyMaterial
                {
                    SkyTopColor = new Color(0.18f, 0.32f, 0.6f),
                    SkyHorizonColor = new Color(0.65f, 0.72f, 0.82f),
                    GroundBottomColor = new Color(0.1f, 0.1f, 0.12f),
                    GroundHorizonColor = new Color(0.65f, 0.72f, 0.82f),
                },
            };

            var environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky,
                Sky = sky,
                AmbientLightSource = Godot.Environment.AmbientSource.Sky,
                TonemapMode = Godot.Environment.ToneMapper.Filmic,
                FogEnabled = true,
                FogDensity = 0.0006f,
                FogLightColor = new Color(0.65f, 0.72f, 0.82f),
            };
            _dayEnvironment = environment;
            _nightEnvironment = MakeNightEnvironment();
            _coastEnvironment = CoastScenery.MakeEnvironment();
            _snowEnvironment = SnowScenery.MakeEnvironment();
            _forestEnvironment = ForestScenery.MakeEnvironment();
            _worldEnvironment = new WorldEnvironment { Environment = environment };
            AddChild(_worldEnvironment);

            var sun = _sun = new DirectionalLight3D
            {
                ShadowEnabled = true,
                DirectionalShadowMaxDistance = 250.0f,
                LightEnergy = 1.2f,
            };
            AddChild(sun);
            sun.RotationDegrees = new Vector3(-50.0f, -30.0f, 0.0f);
        }

        /// <summary>A purple night sky over the city's glow, with matching haze and bloom for the neon.</summary>
        private static Godot.Environment MakeNightEnvironment()
        {
            return new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky,
                Sky = new Sky { SkyMaterial = CityScenery.SkyMaterial(), RadianceSize = Sky.RadianceSizeEnum.Size32 },
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.58f, 0.55f, 0.88f),
                AmbientLightEnergy = 0.75f,
                TonemapMode = Godot.Environment.ToneMapper.Filmic,
                FogEnabled = true,
                FogDensity = 0.0007f,
                FogLightColor = CityScenery.HazeColor,
                FogSkyAffect = 0.0f,
                GlowEnabled = true,
                GlowIntensity = 0.6f,
                GlowBloom = 0.02f,
                GlowHdrThreshold = 1.0f,
            };
        }

        /// <summary>Sky, haze and sunlight for the place being driven: plain day, night city or sunny coast.</summary>
        private void OnDetailChanged(float level)
        {
            GameSettings.SaveDetail(level);
            SetLight();
        }

        public override void _ExitTree()
        {
            SceneryDetail.Changed -= OnDetailChanged;
        }

        private void ApplyQuality()
        {
            GraphicsQuality.Apply(SceneryDetail.Level, _sun, GetViewport(), _dayEnvironment, _nightEnvironment, _coastEnvironment, _snowEnvironment, _forestEnvironment);
        }

        /// <summary>The time of day and fog being driven in. Setting it lights the map again at once.</summary>
        public LightChoice Light
        {
            get => _light;
            set
            {
                if (value == _light) return;
                _light = value;
                if (_mode >= 0) SetLight();
            }
        }

        private void SetLight()
        {
            _warm = -1; // new light or DETAIL: the graphics card has more to get ready before the next start
            bool night = _track is { NightCity: true }, coast = _track is { Coast: true }, snow = _track is { Snow: true }, forest = _track is { Forest: true };
            Godot.Environment own = night ? _nightEnvironment : (coast ? _coastEnvironment : (snow ? _snowEnvironment : (forest ? _forestEnvironment : _dayEnvironment)));
            _sun.LightEnergy = night ? 0.55f : (coast ? CoastScenery.SunEnergy : (snow ? SnowScenery.SunEnergy : (forest ? ForestScenery.SunEnergy : 1.2f)));
            _sun.LightColor = night ? new Color(0.7f, 0.78f, 1.0f) : (coast ? CoastScenery.SunColor : (snow ? SnowScenery.SunColor : (forest ? ForestScenery.SunColor : Colors.White)));
            _sun.RotationDegrees = coast ? CoastScenery.SunAngle : (snow ? SnowScenery.SunAngle : (forest ? ForestScenery.SunAngle : new Vector3(-50.0f, -30.0f, 0.0f)));
            _floorMesh.Visible = !night && !coast && !snow && !forest; // the city and the coast draw their own ground
            ApplyQuality();
            if (_track is { Scrap: true })
            {
                _floorMesh.Visible = false;
                own = ScrapScenery.BlueHour(own, _sun);
            }
            _worldEnvironment.Environment = DayLight.Dress(own, _sun, _track, _light);
            if (DayLight.RoadLamps && _roadLights == null) _world.AddChild(_roadLights = RoadLights.Build(_track));
            if (_roadLights != null) _roadLights.Visible = DayLight.RoadLamps;
        }

        private void BuildFloor()
        {
            var floor = new StaticBody3D { Name = "Floor" };
            floor.AddChild(new CollisionShape3D
            {
                Shape = new BoxShape3D { Size = new Vector3(FloorSize, 1.0f, FloorSize) },
                Position = new Vector3(0.0f, -0.5f, 0.0f),
            });

            // 8 m checker tiles give a strong sense of speed.
            var material = new StandardMaterial3D
            {
                AlbedoTexture = MakeCheckerTexture(),
                Uv1Scale = new Vector3(FloorSize / 8.0f, FloorSize / 8.0f, 1.0f),
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
                Roughness = 0.9f,
            };
            floor.AddChild(_floorMesh = new MeshInstance3D
            {
                Mesh = new PlaneMesh { Size = new Vector2(FloorSize, FloorSize) },
                MaterialOverride = material,
            });
            AddChild(floor);
        }

        private void BuildPillars(Node3D parent)
        {
            // A grid of pillars to steer around, keeping the start area clear.
            var mesh = new BoxMesh { Size = new Vector3(1.5f, 8.0f, 1.5f) };
            var shape = new BoxShape3D { Size = mesh.Size };
            var orange = new StandardMaterial3D { AlbedoColor = new Color(1.0f, 0.5f, 0.15f) };
            var white = new StandardMaterial3D { AlbedoColor = new Color(0.9f, 0.9f, 0.92f) };
            // With an even count, no pillar sits on the lines through the start,
            // which leaves a clear runway straight ahead.
            float half = (PillarsPerSide - 1) * PillarSpacing * 0.5f;

            for (int ix = 0; ix < PillarsPerSide; ix++)
            {
                for (int iz = 0; iz < PillarsPerSide; iz++)
                {
                    var position = new Vector3(ix * PillarSpacing - half, 4.0f, iz * PillarSpacing - half);
                    if (new Vector2(position.X, position.Z).Length() < 30.0f || NearTurnPole(position))
                    {
                        continue;
                    }

                    var pillar = new StaticBody3D { Position = position };
                    pillar.AddChild(new CollisionShape3D { Shape = shape });
                    pillar.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = (ix + iz) % 2 == 0 ? orange : white });
                    parent.AddChild(pillar);
                }
            }
        }

        private static bool NearTurnPole(Vector3 position)
        {
            foreach (Vector3 pole in TurnPoles)
            {
                if (new Vector2(position.X - pole.X, position.Z - pole.Z).Length() < PoleClearRadius)
                {
                    return true;
                }
            }

            return false;
        }

        private void BuildTurnPoles(Node3D parent)
        {
            var poleMesh = new CylinderMesh { TopRadius = 0.6f, BottomRadius = 0.6f, Height = 14.0f };
            var capMesh = new CylinderMesh { TopRadius = 0.75f, BottomRadius = 0.75f, Height = 1.2f };
            var red = new StandardMaterial3D { AlbedoColor = new Color(0.9f, 0.1f, 0.1f) };
            var glow = new StandardMaterial3D { AlbedoColor = new Color(1.0f, 1.0f, 1.0f), EmissionEnabled = true, Emission = new Color(1.0f, 0.9f, 0.6f), EmissionEnergyMultiplier = 2.0f };

            for (int i = 0; i < TurnPoles.Length; i++)
            {
                var pole = new StaticBody3D { Name = $"TurnPole{i}", Position = TurnPoles[i] + new Vector3(0.0f, 7.0f, 0.0f) };
                pole.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.6f, Height = 14.0f } });
                pole.AddChild(new MeshInstance3D { Mesh = poleMesh, MaterialOverride = red });
                pole.AddChild(new MeshInstance3D { Mesh = capMesh, MaterialOverride = glow, Position = new Vector3(0.0f, 7.6f, 0.0f) });
                parent.AddChild(pole);
            }
        }

        private static ImageTexture MakeCheckerTexture()
        {
            const int size = 64;
            var image = Image.CreateEmpty(size, size, false, Image.Format.Rgb8);
            var dark = new Color(0.22f, 0.23f, 0.26f);
            var light = new Color(0.32f, 0.33f, 0.37f);
            var line = new Color(0.55f, 0.57f, 0.62f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isLine = x == 0 || y == 0;
                    bool isLight = (x < size / 2) ^ (y < size / 2);
                    image.SetPixel(x, y, isLine ? line : (isLight ? light : dark));
                }
            }

            image.GenerateMipmaps();
            return ImageTexture.CreateFromImage(image);
        }
    }
}
