using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// All the game's sound. It watches the craft, the lap timer, the countdown and the
    /// menu and plays to match, so none of them need to know about sound. Buses:
    /// Master (with a limiter, so nothing can clip) > Music, and Effects > Car and Rivals
    /// (the other cars in a race, see RivalCars).
    /// The car's loops run all the time and only their level and pitch move, so nothing
    /// clicks on or off. Balance is in [sound] in craft.cfg, volumes are in the menus.
    /// The sounds and music are made by the scripts in tools/sound (nothing sampled).
    /// </summary>
    public partial class GameAudio : Node
    {
        private const string SfxFolder = "res://audio/sfx/";
        private const string MusicFolder = "res://audio/music/";
        private const int LoopPad = 64;              // samples of run-up and run-on in every loop's file
        private const float CarTrimDb = -5.0f;       // the whole car against everything else
        private const float RivalsTrimDb = -6.5f;    // one other car right alongside, on the same scale
        private const float PausedMusicDb = -7.0f;
        private const float PausedMusicCutoff = 900.0f;

        public HoverCraft Craft { get; set; }
        public MainMenu Menu { get; set; }
        /// <summary>The ground off this track's road is deep snow.</summary>
        public bool Snow { get; set; }

        private static GameAudio _current;
        private bool _quitting; // set by QuitGame: no new sound starts after that

        /// <summary>One looping sound whose level and pitch follow the car.</summary>
        private sealed class Loop
        {
            public AudioStreamPlayer Player;
            public float Level, Target, Pitch = 1.0f, TargetPitch = 1.0f;
            public float Attack, Release; // seconds
            public AudioStreamPlayer Leaving; // the version it is blending from, after an engine switch
            public float Blend = 1.0f;
        }

        private readonly List<Loop> _loops = new List<Loop>();
        private readonly Loop[] _engine = new Loop[4];
        private EngineVoice _voice;
        private Loop _wind, _slide, _jets, _charge1, _charge2, _brake, _scrape, _water, _sand, _ground, _snow, _ice, _iceSlide, _tube;
        private readonly Dictionary<string, AudioStreamPlayer> _shots = new Dictionary<string, AudioStreamPlayer>();
        private readonly Dictionary<string, ulong> _lastPlayed = new Dictionary<string, ulong>();
        private readonly RandomNumberGenerator _random = new RandomNumberGenerator();

        // [sound] in craft.cfg, 1 = as made.
        private float _engineLevel = 1, _windLevel = 1, _slideLevel = 1, _chargeLevel = 1, _boostLevel = 1, _brakeLevel = 1, _hitLevel = 1, _surfaceLevel = 1, _raceLevel = 1, _rivalsLevel = 1;

        private int _musicBus, _effectsBus, _carBus, _rivalsBus;
        private AudioEffectReverb _tubeEcho;
        private RivalCars _rivals;
        private float _echo;
        private AudioEffectLowPassFilter _musicFilter;
        private readonly AudioStreamPlayer[] _music = new AudioStreamPlayer[2];
        private readonly float[] _musicFade = new float[2];
        private int _musicNow;
        private string _musicName = "";
        private bool _atTitle = true;
        private float _pausedBlend = 1.0f;
        private float _carFade;

        // What the car was doing last tick, to notice changes.
        private Vector3 _velocity, _position;
        private bool _wasDrifting, _wasBoosting, _wasWet, _wasInSnow, _wasOnIce;
        private int _refusals;
        private int _chargeWas;
        private float _chargeAmount;
        private float _slipWas, _sinceSwap, _sinceWall = 1.0f, _sinceSplash = 9.0f, _sinceSnow = 9.0f, _sinceIce = 9.0f;
        private float _airTime, _fallSpeed, _landing;
        private float _load, _rev = 0.1f, _boost;
        private bool _skip = true;
        private int _tick;

        // What the race was doing last tick.
        private int _mode = -1, _lit, _lap = 1;
        private bool _counting;
        private float _wrongWayTimer;

        public override void _Ready()
        {
            _current = this;
            ProcessMode = ProcessModeEnum.Always;
            GetTree().AutoAcceptQuit = false; // closing the window goes through QuitGame, so the music stops first
            MakeBuses();

            for (int i = 0; i < _engine.Length; i++)
            {
                _engine[i] = AddLoop(null, 0.08f, 0.16f);
            }

            _wind = AddLoop(null, 0.15f, 0.25f);
            SetEngine(Craft.Profile.Engine.Voice);
            _slide = AddLoop("slide", 0.05f, 0.12f);
            _jets = AddLoop("jets", 0.02f, 0.10f);
            _charge1 = AddLoop("charge_1", 0.08f, 0.05f);
            _charge2 = AddLoop("charge_2", 0.05f, 0.05f);
            _brake = AddLoop("brake", 0.04f, 0.12f);
            _scrape = AddLoop("scrape", 0.02f, 0.10f);
            _water = AddLoop("water", 0.03f, 0.15f);
            _sand = AddLoop("sand", 0.05f, 0.15f);
            _ground = AddLoop("ground", 0.05f, 0.15f);
            _snow = AddLoop("snow", 0.04f, 0.18f);
            _ice = AddLoop("ice", 0.12f, 0.30f);
            _iceSlide = AddLoop("ice_slide", 0.05f, 0.14f);
            _tube = AddLoop("tube", 0.10f, 0.25f);
            _rivals = new RivalCars { Name = "Rivals" };
            AddChild(_rivals);

            foreach (string name in new[] { "drift_in", "drift_swap", "level_1", "level_2", "boost_1", "boost_2", "charge_lost", "wall_hard_1", "wall_hard_2", "wall_hard_3", "wall_soft_1", "wall_soft_2", "land", "splash", "splash_big", "snow_hit", "ice_sing" })
            {
                AddShot(name, "Car");
            }

            foreach (string name in new[] { "put_back", "count", "go", "wrong_way", "lap", "best_lap", "ui_move", "ui_pick", "ui_back" })
            {
                AddShot(name, "Effects");
            }

            for (int i = 0; i < _music.Length; i++)
            {
                _music[i] = new AudioStreamPlayer { Bus = "Music", VolumeDb = -80.0f };
                AddChild(_music[i]);
            }

            ApplyVolumes();
        }

        public override void _ExitTree()
        {
            if (_current == this)
            {
                _current = null;
            }

            // Stop everything before the game closes, so no sound is still in use as it goes.
            _rivals.Silence();
            foreach (Node child in GetChildren())
            {
                if (child is AudioStreamPlayer player)
                {
                    player.Stop();
                    player.Stream = null;
                }
            }
        }

        public override void _Notification(int what)
        {
            if (what == NotificationWMCloseRequest)
            {
                QuitGame(GetTree());
            }
        }

        /// <summary>
        /// Quit the game: stop every sound, then quit a moment later. The audio thread lets
        /// go of a stopped sound on its next pass; quitting straight away left the music's
        /// stream held, and Godot reported it as still in use at exit.
        /// </summary>
        public static void QuitGame(SceneTree tree)
        {
            if (_current == null || !IsInstanceValid(_current))
            {
                tree.Quit();
                return;
            }

            _current._rivals.Silence();
            foreach (Node child in _current.GetChildren())
            {
                if (child is AudioStreamPlayer player)
                {
                    player.Stop();
                }
            }

            _current._quitting = true;
            _current.SetProcess(false);
            tree.CreateTimer(0.15, true, false, true).Timeout += () => tree.Quit();
        }

        private bool Driving => Menu != null && Menu.Current == MainMenu.Screen.Hidden;

        // ---------------------------------------------------------------- set-up

        private void MakeBuses()
        {
            _musicBus = AddBus("Music", "Master");
            _effectsBus = AddBus("Effects", "Master");
            _carBus = AddBus("Car", "Effects");
            _rivalsBus = AddBus(RivalCars.Bus, "Effects");
            _tubeEcho = new AudioEffectReverb { RoomSize = 0.42f, Damping = 0.45f, Spread = 0.7f, Hipass = 0.12f, PredelayMsec = 18.0f, PredelayFeedback = 0.25f, Dry = 1.0f, Wet = 0.0f };
            if (AudioServer.GetBusEffectCount(_carBus) == 0)
            {
                AudioServer.AddBusEffect(_carBus, _tubeEcho);
                AudioServer.SetBusEffectEnabled(_carBus, 0, false);
            }

            if (AudioServer.GetBusEffectCount(0) == 0)
            {
                AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -0.8f, Release = 0.15f });
            }

            _musicFilter = new AudioEffectLowPassFilter { CutoffHz = 20000.0f, Resonance = 0.4f };
            if (AudioServer.GetBusEffectCount(_musicBus) == 0)
            {
                AudioServer.AddBusEffect(_musicBus, _musicFilter);
            }
        }

        private static int AddBus(string name, string sendTo)
        {
            int bus = AudioServer.GetBusIndex(name);
            if (bus < 0)
            {
                bus = AudioServer.BusCount;
                AudioServer.AddBus(bus);
                AudioServer.SetBusName(bus, name);
            }

            AudioServer.SetBusSend(bus, sendTo);
            return bus;
        }

        /// <summary>The other cars in the race to hear, or null for none.</summary>
        public void SetRivals(IReadOnlyList<HoverCraft> cars) => _rivals.Follow(cars);

        /// <summary>Give the car this engine sound. Fine to call while driving.</summary>
        public void SetEngine(EngineVoice voice)
        {
            if (voice == _voice)
            {
                return;
            }

            _voice = voice;
            for (int i = 0; i < _engine.Length; i++)
            {
                EngineLayer layer = i < voice.Layers.Length ? voice.Layers[i] : null;
                SwapLoop(_engine[i], layer?.Sound);
                _engine[i].Attack = layer?.Attack ?? 0.08f;
                _engine[i].Release = layer?.Release ?? 0.16f;
            }

            SwapLoop(_wind, voice.Wind);
        }

        /// <summary>
        /// Change what a loop plays. While driving, a new version of the same sound carries on
        /// from the same spot and the two blend over, so only the difference is heard.
        /// Anything else fades in from silence.
        /// </summary>
        private void SwapLoop(Loop loop, string name)
        {
            AudioStreamWav stream = LoadLoop(name), before = loop.Player.Stream as AudioStreamWav;
            if (stream == before)
            {
                return;
            }

            if (stream != null && before != null && Driving && loop.Player.Playing && Mathf.IsEqualApprox((float)stream.GetLength(), (float)before.GetLength()))
            {
                loop.Leaving?.QueueFree();
                loop.Leaving = loop.Player;
                loop.Player = new AudioStreamPlayer { Name = "engine", Stream = stream, Bus = "Car", VolumeDb = -80.0f, PitchScale = loop.Leaving.PitchScale };
                AddChild(loop.Player);
                loop.Player.Play(loop.Leaving.GetPlaybackPosition());
                loop.Blend = 0.0f;
                return;
            }

            loop.Player.Stop();
            loop.Player.Stream = stream;
            loop.Player.VolumeDb = -80.0f;
            loop.Level = loop.Target = 0.0f;
        }

        internal static AudioStreamWav LoadLoop(string name)
        {
            var stream = name == null ? null : GD.Load<AudioStreamWav>(SfxFolder + name + ".wav");
            if (stream != null)
            {
                stream.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
                stream.LoopBegin = LoopPad;
                stream.LoopEnd = (int)Math.Round(stream.GetLength() * stream.MixRate) - LoopPad;
            }

            return stream;
        }

        private Loop AddLoop(string name, float attack, float release)
        {
            var loop = new Loop
            {
                Player = new AudioStreamPlayer { Name = name ?? "engine", Stream = LoadLoop(name), Bus = "Car", VolumeDb = -80.0f },
                Attack = attack,
                Release = release,
            };
            AddChild(loop.Player);
            _loops.Add(loop);
            return loop;
        }

        private void AddShot(string name, string bus)
        {
            // Two at once at most, so a run of hits can't pile up.
            var player = new AudioStreamPlayer { Name = name, Stream = GD.Load<AudioStream>(SfxFolder + name + ".wav"), Bus = bus, MaxPolyphony = 2 };
            AddChild(player);
            _shots[name] = player;
        }

        /// <summary>Read the balance in [sound] from craft.cfg (each 0 to 3, 1 = as made).</summary>
        public void LoadLevels(string path)
        {
            var file = new ConfigFile();
            if (file.Load(path) != Error.Ok)
            {
                return;
            }

            float Get(string key)
            {
                Variant v = file.GetValue("sound", key, 1.0f);
                return v.VariantType == Variant.Type.Float || v.VariantType == Variant.Type.Int ? Mathf.Clamp(v.AsSingle(), 0.0f, 3.0f) : 1.0f;
            }

            _engineLevel = Get("engine");
            _windLevel = Get("wind");
            _slideLevel = Get("slide");
            _chargeLevel = Get("charge");
            _boostLevel = Get("boost");
            _brakeLevel = Get("brake");
            _hitLevel = Get("hits");
            _surfaceLevel = Get("surfaces");
            _raceLevel = Get("race");
            _rivalsLevel = Get("rivals");
        }

        // ---------------------------------------------------------------- volume

        /// <summary>Music and effects volume from the menu, 0 to 1. Saved between runs.</summary>
        public static float MusicVolume { get; private set; } = GameSettings.LoadVolume("music");
        public static float EffectsVolume { get; private set; } = GameSettings.LoadVolume("effects");

        public static void SetVolume(bool music, float volume)
        {
            volume = Mathf.Clamp(volume, 0.0f, 1.0f);
            if (music) MusicVolume = volume; else EffectsVolume = volume;
            GameSettings.SaveVolume(music ? "music" : "effects", volume);
            _current?.ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            SetBus(_musicBus, MusicVolume);
            SetBus(_effectsBus, EffectsVolume);
        }

        private static void SetBus(int bus, float volume)
        {
            // Squared, so each step sounds about as big as the last. 0 is silent.
            AudioServer.SetBusMute(bus, volume < 0.005f);
            AudioServer.SetBusVolumeDb(bus, Db(volume * volume));
        }

        private static float Db(float gain) => gain > 0.0001f ? Mathf.LinearToDb(gain) : -80.0f;

        // ---------------------------------------------------------------- menus

        private ulong _quietUntil;

        /// <summary>The highlight moved to another button.</summary>
        public static void MenuMove()
        {
            if (_current != null && Time.GetTicksMsec() >= _current._quietUntil) _current.Play("ui_move");
        }

        public static void MenuPick() => _current?.Play("ui_pick");
        public static void MenuBack() => _current?.Play("ui_back");

        /// <summary>A menu is opening: don't tick for the button it highlights by itself.</summary>
        public static void MenuOpened()
        {
            if (_current != null) _current._quietUntil = Time.GetTicksMsec() + 120;
        }

        // ---------------------------------------------------------------- race

        /// <summary>Called by Main every physics tick while driving.</summary>
        public void Race(int mode, StartCountdown countdown, LapTimer laps, double delta)
        {
            if (_quitting) return;
            if (!Driving)
            {
                return; // the game runs for a few frames behind the title screen
            }

            if (mode != _mode)
            {
                _mode = mode;
                _lap = 1;
                _skip = true;
            }

            // Start lights: a beep for each red, then GO.
            if (countdown.Counting && countdown.Lit > 0 && (countdown.Lit != _lit || !_counting))
            {
                Play("count", _raceLevel);
            }
            else if (_counting && countdown.ShowingGo)
            {
                Play("go", _raceLevel);
            }

            _counting = countdown.Counting;
            _lit = countdown.Lit;

            if (laps == null)
            {
                return;
            }

            if (laps.Lap > _lap && laps.Lap > 1)
            {
                Play(laps.LastLapTime <= laps.BestLapTime ? "best_lap" : "lap", _raceLevel);
            }

            _lap = laps.Lap;
            _wrongWayTimer -= (float)delta;
            if (laps.WrongWay && !_counting && _wrongWayTimer <= 0.0f)
            {
                Play("wrong_way", _raceLevel);
                _wrongWayTimer = 0.9f;
            }
        }

        /// <summary>Another car knocked into this one, at this speed in m/s.</summary>
        public void Knock(float speed)
        {
            if (_quitting || !Driving) return;
            float hard = Mathf.Clamp((speed - 1.0f) / 14.0f, 0.0f, 1.0f);
            Play(speed > 6.0f ? $"wall_hard_{_random.RandiRange(1, 3)}" : $"wall_soft_{_random.RandiRange(1, 2)}", (0.45f + 0.55f * hard) * _hitLevel, 1.25f - 0.15f * hard, 0.05f, 0.12f);
        }

        /// <summary>The craft was put back on the road.</summary>
        public void PutBack(bool intoTheSea)
        {
            if (_quitting) return;
            if (intoTheSea)
            {
                Play("splash_big", _surfaceLevel);
            }

            Play("put_back", _raceLevel);
            _skip = true;
        }

        // ---------------------------------------------------------------- car

        public override void _PhysicsProcess(double delta)
        {
            if (Craft == null || GetTree().Paused || !Driving)
            {
                return;
            }

            float dt = (float)delta;
            Vector3 position = Craft.GlobalPosition;
            Vector3 velocity = Craft.LinearVelocity;
            if (position.DistanceTo(_position) > 3.0f + velocity.Length() * dt * 3.0f)
            {
                _skip = true; // moved by a restart, not by driving
            }

            if (_skip)
            {
                // Start fresh: nothing that happened before the move makes a noise now.
                _skip = false;
                _airTime = _landing = _fallSpeed = 0.0f;
                _wasDrifting = _wasBoosting = false;
                _chargeWas = 0;
                _chargeAmount = 0.0f;
                _sinceWall = 0.0f;
            }
            else
            {
                Events(velocity, dt);
            }

            _position = position;
            _velocity = velocity;

            // Levels and pitches move 60 times a second; the audio engine smooths between.
            if (++_tick % 2 == 0)
            {
                Follow(velocity, dt * 2.0f);
            }
        }

        /// <summary>Notice things that just happened and play them once.</summary>
        private void Events(Vector3 velocity, float dt)
        {
            float speed = velocity.Length();
            bool grounded = Craft.GroundedRays > 0;

            // Drift: kick in, swap sides, charge levels, pay out.
            bool drifting = Craft.IsDrifting;
            _sinceSwap += dt;
            if (drifting && !_wasDrifting)
            {
                Play("drift_in", 0.9f * _slideLevel, 1.0f, 0.06f);
                _sinceSwap = 0.0f;
            }
            else if (drifting && Mathf.Abs(Craft.SlipAngleDeg) > 1.0f)
            {
                if (_slipWas != 0.0f && Mathf.Sign(Craft.SlipAngleDeg) != Mathf.Sign(_slipWas) && _sinceSwap > 0.35f)
                {
                    Play("drift_swap", 0.9f * _slideLevel, 1.0f, 0.06f);
                    _sinceSwap = 0.0f;
                }

                _slipWas = Craft.SlipAngleDeg;
            }

            if (!drifting)
            {
                _slipWas = 0.0f;
            }

            int charge = Craft.BoostChargeLevel;
            if (charge > _chargeWas)
            {
                Play(charge == 2 ? "level_2" : "level_1", _chargeLevel);
            }
            else if (charge < _chargeWas)
            {
                bool fired = Craft.IsDriftBoosting && !drifting;
                Play(fired ? (_chargeWas == 2 ? "boost_2" : "boost_1") : "charge_lost", fired ? _boostLevel : _chargeLevel, 1.0f, fired ? 0.03f : 0.0f);
                _boost = fired ? 1.0f : _boost;
            }

            _chargeWas = charge;
            _wasDrifting = drifting;

            // Energy boost: the big boost's sound a little lower, and the lost-charge sound when it's empty.
            bool energy = Craft.Energy.Boosting;
            if (energy && !_wasBoosting)
            {
                Play("boost_2", _boostLevel, 0.9f, 0.03f);
            }

            if (Craft.Energy.Refusals != _refusals)
            {
                Play("charge_lost", _chargeLevel);
            }

            _refusals = Craft.Energy.Refusals;
            _wasBoosting = energy;

            // Landing: when the pads have caught most of the fall.
            if (!grounded)
            {
                _airTime += dt;
                _fallSpeed = Mathf.Max(0.0f, -velocity.Y);
                _landing = 0.0f;
            }
            else
            {
                if (_airTime > 0.2f && _fallSpeed > 2.0f)
                {
                    _landing = 0.4f;
                }

                _airTime = 0.0f;
                if (_landing > 0.0f)
                {
                    _landing -= dt;
                    if (-velocity.Y < _fallSpeed * 0.6f || _landing <= 0.0f)
                    {
                        float hard = Mathf.Clamp((_fallSpeed - 2.0f) / 14.0f, 0.0f, 1.0f);
                        Play("land", (0.35f + 0.65f * hard) * _hitLevel, 1.15f - 0.25f * hard, 0.03f);
                        _landing = 0.0f;
                    }
                }
            }

            // Walls: a knock by how fast it went in, then scraping while it slides along.
            _sinceWall += dt;
            float scrape = 0.0f;
            PhysicsDirectBodyState3D state = PhysicsServer3D.BodyGetDirectState(Craft.GetRid());
            int contacts = state?.GetContactCount() ?? 0;
            for (int i = 0; i < contacts; i++)
            {
                Vector3 normal = state.GetContactLocalNormal(i);
                if (Mathf.Abs(normal.Y) > 0.7f || state.GetContactColliderObject(i) is IceRun)
                {
                    continue; // the ground (or the ice of a run, which it is riding), not a wall
                }

                float into = Mathf.Max(0.0f, -_velocity.Dot(normal));
                if (into > 1.5f && (_sinceWall > 0.15f || into > 8.0f))
                {
                    float hard = Mathf.Clamp((into - 1.5f) / 18.0f, 0.0f, 1.0f);
                    string name = into > 7.0f ? $"wall_hard_{_random.RandiRange(1, 3)}" : $"wall_soft_{_random.RandiRange(1, 2)}";
                    Play(name, (0.4f + 0.6f * hard) * _hitLevel, 1.08f - 0.16f * hard, 0.05f, 0.12f);
                }

                _sinceWall = 0.0f;
                scrape = Mathf.Max(scrape, Mathf.Clamp((speed - 3.0f) / 45.0f, 0.0f, 1.0f));
            }

            _scrape.Target = _sinceWall < 0.05f ? Mathf.Max(scrape, _scrape.Target * (contacts > 0 ? 0.0f : 1.0f)) : 0.0f;

            // Into a puddle.
            _sinceSplash += dt;
            bool wet = Craft.WaterShare > 0.3f;
            if (wet && !_wasWet && speed > 12.0f && _sinceSplash > 0.7f)
            {
                Play("splash", (0.4f + 0.6f * Mathf.Clamp(speed / 70.0f, 0.0f, 1.0f)) * _surfaceLevel, 1.0f, 0.08f);
                _sinceSplash = 0.0f;
            }

            _wasWet = wet;

            // Into deep snow beside the road.
            _sinceSnow += dt;
            bool inSnow = Snow && grounded && Craft.OffRoadShare > 0.3f;
            if (inSnow && !_wasInSnow && speed > 12.0f && _sinceSnow > 0.7f)
            {
                Play("snow_hit", (0.4f + 0.6f * Mathf.Clamp(speed / 70.0f, 0.0f, 1.0f)) * _surfaceLevel, 1.0f, 0.08f);
                _sinceSnow = 0.0f;
            }

            _wasInSnow = inSnow;

            // On to a sheet of ice: it sings.
            _sinceIce += dt;
            bool onIce = Craft.IceShare - Craft.RunShare > 0.6f;
            if (onIce && !_wasOnIce && speed > 20.0f && _sinceIce > 5.0f)
            {
                Play("ice_sing", 0.55f * _surfaceLevel, 1.0f, 0.02f);
                _sinceIce = 0.0f;
            }

            _wasOnIce = onIce;
        }

        /// <summary>
        /// Engine revs, 0 to about 1.3. They follow speed, and jump a little with the throttle, so the
        /// engine never sounds stuck. On the start line the throttle revs it.
        /// </summary>
        internal static float Revs(HoverCraft craft, float throttle, float boost)
        {
            float f = craft.LinearVelocity.Length() / Mathf.Max(craft.BaseTopSpeed, 1.0f);
            return craft.Held ? 0.10f + 0.42f * throttle : 0.08f + 0.12f * throttle + 0.72f * f + 0.10f * boost + (craft.GroundedRays > 0 ? 0.0f : 0.06f * throttle);
        }

        /// <summary>Set every loop's level and pitch from what the car is doing now.</summary>
        private void Follow(Vector3 velocity, float dt)
        {
            CraftTuning t = Craft.Tuning;
            float speed = velocity.Length();
            float f = speed / Mathf.Max(Craft.BaseTopSpeed, 1.0f);  // 1 = normal top speed, about 1.2 with full momentum
            bool grounded = Craft.GroundedRays > 0;
            float touching = grounded ? 1.0f : 0.0f;
            float throttle = Craft.Controls.Throttle;
            float brake = Craft.Held ? 0.0f : Craft.Controls.Brake;

            _load = Mathf.Lerp(_load, throttle, 1.0f - Mathf.Exp(-dt / 0.07f));
            _boost = Craft.IsBoosting ? 1.0f : Mathf.Max(0.0f, _boost - dt / 0.35f);
            float rev = Revs(Craft, throttle, _boost);
            _rev = Mathf.Lerp(_rev, rev, 1.0f - Mathf.Exp(-dt / (rev > _rev ? 0.12f : 0.22f)));

            var engine = new EngineNow(_rev, _load, _boost);
            for (int i = 0; i < _voice.Layers.Length; i++)
            {
                Set(_engine[i], _voice.Layers[i].Level(engine) * _engineLevel, _voice.Layers[i].Pitch(engine));
            }

            Set(_wind, Mathf.Clamp(0.62f * f * f * (grounded ? 1.0f : 1.35f), 0.0f, 1.1f) * _windLevel, 0.70f + 0.45f * f);

            // Slide: louder the wider it is. On ice the edge carves instead.
            float ice = Craft.IceShare, run = Craft.RunShare, sheet = Mathf.Max(0.0f, ice - run);
            float slip = Mathf.SmoothStep(4.0f, 24.0f, Mathf.Abs(Craft.SlipAngleDeg)) * Mathf.Clamp(speed / 20.0f, 0.0f, 1.0f) * touching;
            Set(_slide, 0.75f * slip * (1.0f - 0.85f * ice) * _slideLevel, 0.80f + 0.30f * f + 0.12f * slip);
            Set(_iceSlide, 0.70f * slip * ice * _slideLevel, 0.85f + 0.25f * f + 0.10f * slip);
            float jets = 0.0f; // while they show a charge or a boost they aren't pushing
            if (!Craft.IsBoosting && Craft.BoostChargeLevel == 0)
            {
                foreach (float level in Craft.JetLevels) jets += level * 0.25f;
            }

            Set(_jets, 0.30f * Mathf.Clamp(jets * 1.5f, 0.0f, 1.0f) * _slideLevel, 0.9f + 0.2f * f);

            // Boost charge: the tone climbs as it fills, and hangs back when the slide
            // isn't earning anything (straight on, or off the road).
            float charge = Craft.IsDrifting ? Craft.BoostCharge : 0.0f;
            float earning = Mathf.Clamp((charge - _chargeAmount) / Mathf.Max(dt, 0.001f) * 1.5f, 0.0f, 1.0f);
            _chargeAmount = charge;
            float to1 = Mathf.Clamp(charge / Mathf.Max(t.BoostChargeTime1, 0.01f), 0.0f, 1.0f);
            float to2 = Mathf.Clamp((charge - t.BoostChargeTime1) / Mathf.Max(t.BoostChargeTime2 - t.BoostChargeTime1, 0.01f), 0.0f, 1.0f);
            bool full = Craft.IsDrifting && Craft.BoostChargeLevel == 2;
            float tone = charge > 0.05f && !full ? (0.10f + 0.12f * to1 + 0.12f * to2) * (0.35f + 0.65f * earning) : 0.0f;
            Set(_charge1, tone * _chargeLevel, 0.67f * Mathf.Pow(2.0f, 0.6f * to1 + 0.8f * to2));
            Set(_charge2, full ? 0.30f * _chargeLevel : 0.0f, 0.89f); // a D, which fits the music

            Set(_brake, 0.60f * brake * Mathf.Clamp(speed / 35.0f, 0.0f, 1.0f) * touching * _brakeLevel, 0.75f + 0.45f * f);
            _scrape.TargetPitch = 0.75f + 0.40f * f;
            float moving = Mathf.Clamp(speed / 28.0f, 0.0f, 1.0f) * touching;
            Set(_water, 0.70f * Craft.WaterShare * moving * _surfaceLevel, 0.80f + 0.35f * f);
            Set(_sand, 0.75f * Craft.SandShare * moving * _surfaceLevel, 0.75f + 0.40f * f);
            Set(Snow ? _snow : _ground, (Snow ? 0.62f : 0.80f) * Craft.OffRoadShare * moving * _surfaceLevel, 0.75f + (Snow ? 0.35f : 0.50f) * f);
            Set(Snow ? _ground : _snow, 0.0f, 1.0f);

            // Ice: a sheet of it rings, always on the same notes, which fit the music. In a run the
            // trough rumbles, deeper and louder the higher up the wall the car is.
            float wall = Mathf.Clamp(1.0f - Craft.GlobalBasis.Y.Y, 0.0f, 1.0f);
            Set(_ice, (0.34f * sheet + 0.10f * run) * moving * _surfaceLevel, 1.0f);
            Set(_tube, (0.84f + 0.46f * wall) * run * moving * _surfaceLevel, 0.72f + 0.34f * f + 0.12f * wall);
            _echo = Mathf.Lerp(_echo, run, 1.0f - Mathf.Exp(-dt / 0.15f));
            bool echoing = _echo > 0.01f;
            _tubeEcho.Wet = 0.20f * _echo;
            if (AudioServer.IsBusEffectEnabled(_carBus, 0) != echoing) AudioServer.SetBusEffectEnabled(_carBus, 0, echoing);

            _rivals.Tick(velocity, _rivalsLevel, dt);

            foreach (Loop loop in _loops)
            {
                float target = loop == _scrape ? loop.Target * 0.7f * _hitLevel : loop.Target;
                loop.Level = Mathf.Lerp(loop.Level, target, 1.0f - Mathf.Exp(-dt / (target > loop.Level ? loop.Attack : loop.Release)));
                loop.Pitch = Mathf.Lerp(loop.Pitch, loop.TargetPitch, 1.0f - Mathf.Exp(-dt / 0.05f));
                loop.Blend = Mathf.Min(1.0f, loop.Blend + dt / 0.12f);
                loop.Player.VolumeDb = Db(loop.Level * loop.Blend);
                loop.Player.PitchScale = Mathf.Clamp(loop.Pitch, 0.2f, 4.0f);
                if (loop.Leaving != null)
                {
                    loop.Leaving.VolumeDb = Db(loop.Level * (1.0f - loop.Blend));
                    loop.Leaving.PitchScale = loop.Player.PitchScale;
                    if (loop.Blend >= 1.0f)
                    {
                        loop.Leaving.QueueFree();
                        loop.Leaving = null;
                    }
                }
            }
        }

        private static void Set(Loop loop, float level, float pitch)
        {
            loop.Target = level;
            loop.TargetPitch = pitch;
        }

        private void Play(string name, float gain = 1.0f, float pitch = 1.0f, float vary = 0.0f, float minGap = 0.04f)
        {
            if (_quitting) return;
            ulong now = Time.GetTicksMsec();
            string family = name.StartsWith("wall_") ? "wall" : name; // the wall knocks share one gap
            if (gain <= 0.0f || (_lastPlayed.TryGetValue(family, out ulong last) && now - last < (ulong)(minGap * 1000.0f)))
            {
                return;
            }

            _lastPlayed[family] = now;
            AudioStreamPlayer player = _shots[name];
            player.VolumeDb = Db(gain);
            player.PitchScale = pitch * (1.0f + _random.RandfRange(-vary, vary));
            player.Play();
        }

        // ---------------------------------------------------------------- music and pausing

        /// <summary>Where each piece comes in at full strength, in seconds. Music starts a
        /// countdown's length before it, so the big moment lands on GO.</summary>
        private static readonly Dictionary<string, float> BigMoment = new Dictionary<string, float>
        {
            { "riviera_keys", 48 * 240.0f / 132.0f },
            { "midnight_skyway", 16 * 240.0f / 174.0f },
            { "icefall_pass", 24 * 240.0f / 150.0f },
            { "practice", 32 * 240.0f / 138.0f },
        };

        private static string MusicFor(int mode) => mode switch
        {
            3 => "midnight_skyway",
            4 => "riviera_keys",
            5 => "icefall_pass",
            _ => "practice",
        };

        public override void _Process(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.1f);
            bool driving = Driving;
            if (Menu != null && Menu.Current == MainMenu.Screen.Title) _atTitle = true;
            if (driving) _atTitle = false;

            // The car fades out quickly under a menu, then its loops really stop. (They
            // pause and carry on from the same spot, so coming back doesn't click.)
            _carFade = Mathf.MoveToward(_carFade, driving ? 1.0f : 0.0f, dt / (driving ? 0.25f : 0.08f));
            AudioServer.SetBusVolumeDb(_carBus, Db(_carFade) + CarTrimDb);
            AudioServer.SetBusVolumeDb(_rivalsBus, Db(_carFade) + RivalsTrimDb);
            bool run = driving || _carFade > 0.0f;
            _rivals.Run(run);
            foreach (Loop loop in _loops)
            {
                if (loop.Player.Stream == null) continue;
                if (run && !loop.Player.Playing) loop.Player.Play();
                if (loop.Player.StreamPaused == run) loop.Player.StreamPaused = !run;
                if (loop.Leaving != null && loop.Leaving.StreamPaused == run) loop.Leaving.StreamPaused = !run;
            }

            // Music: the menu's tune on the title screen, otherwise the track's own. It
            // keeps going through restarts, and sits back, muffled, under the pause menu.
            string wanted = _atTitle || _mode < 0 ? "menu" : MusicFor(_mode);
            if (wanted != _musicName)
            {
                _musicName = wanted;
                _musicNow = 1 - _musicNow;
                var stream = GD.Load<AudioStreamOggVorbis>(MusicFolder + wanted + ".ogg");
                if (stream != null) stream.Loop = true;
                _music[_musicNow].Stream = stream;
                _musicFade[_musicNow] = 0.0f;
                float lead = _mode > 0 ? StartCountdown.Steps * (Craft?.Tuning.StartStepTime ?? 1.0f) : 0.0f;
                float from = BigMoment.TryGetValue(wanted, out float big) ? Mathf.Max(0.0f, big - lead) : 0.0f;
                if (stream != null) _music[_musicNow].Play(from);
            }

            for (int i = 0; i < _music.Length; i++)
            {
                bool on = i == _musicNow;
                _musicFade[i] = Mathf.MoveToward(_musicFade[i], on ? 1.0f : 0.0f, dt / (on ? 0.15f : 0.6f));
                _music[i].VolumeDb = Db(_musicFade[i]);
                if (!on && _musicFade[i] <= 0.0f && _music[i].Playing) _music[i].Stop();
            }

            float paused = driving || _atTitle ? 0.0f : 1.0f;
            _pausedBlend = Mathf.MoveToward(_pausedBlend, paused, dt / 0.25f);
            _musicFilter.CutoffHz = 20000.0f * Mathf.Pow(PausedMusicCutoff / 20000.0f, _pausedBlend);
            AudioServer.SetBusEffectEnabled(_musicBus, 0, _pausedBlend > 0.0f);
            AudioServer.SetBusVolumeDb(_musicBus, Db(MusicVolume * MusicVolume) + PausedMusicDb * _pausedBlend);
        }
    }
}
