using Godot;

namespace HoverRacer
{
    /// <summary>Speed, frame rate, tuning status and a controls reminder.</summary>
    public partial class Hud : CanvasLayer
    {
        private const string HelpText =
            "W / Up / RT  throttle\n" +
            "S / Down / LT  brake, then reverse\n" +
            "A D / Left Right / left stick  steer\n" +
            "Space / Shift / LB RB  hold to drift\n" +
            "Ctrl / Enter / A  hold to boost (uses energy)\n" +
            "R / Back  restart (track: back to the start line)\n" +
            "1 to 8 / Tab / Y  quick switch: oval, figure 8, Riviera Keys, Midnight Skyway, Icefall Pass, Redbark Hollow, Rustfall Waste City, Pipe Oval  (`  test space)\n" +
            "T  reload tuning (it also reloads on save)\n" +
            "= / - / 0 (D-pad up / down / left)  top speed up, down, back to normal\n" +
            "M  rear-view mirror on / off      E / D-pad right  switch engine sound\n" +
            "Esc / P / Start  pause menu (restart, other track, main menu)\n" +
            "H  hide this help";

        public HoverCraft Craft { get; set; }

        private Label _stats;
        private Label _status;
        private Label _where;
        private Label _help;
        private Label _notice;
        private double _noticeTimer;
        private Label _race;
        private LapBadge _lap;
        private RaceGauges _gauges;
        private MiniMap _map;
        private EnergyBar _energy;
        private RearMirror _mirror;
        private CountdownDisplay _countdown;
        private bool _mirrorOn = true;
        private double _statusTimer;
        private bool _measuring;
        private bool _vsync;
        private double _gpuSmooth, _cpuSmooth;
        private readonly SnowOnScreen _snow = new SnowOnScreen { Name = "SnowOnScreen" };

        /// <summary>Snow over the screen, from running into a snowman.</summary>
        public void Snow() { _snow.Splash(); }
        public void WipeSnow() { _snow.Clear(); }

        public override void _Ready()
        {
            AddChild(new SpeedStreaks { Name = "SpeedStreaks", Craft = Craft }); // first, so everything else is drawn over it
            AddChild(_snow);

            // Rear-view mirror across the top centre.
            _mirror = new RearMirror { Name = "RearMirror", Craft = Craft };
            _mirror.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
            _mirror.OffsetLeft = -380.0f; _mirror.OffsetRight = 380.0f; _mirror.OffsetTop = 8.0f; _mirror.OffsetBottom = 158.0f;
            AddChild(_mirror);

            // Speed and power gauges either side of the car, over the whole screen.
            _gauges = new RaceGauges { Name = "Gauges", Craft = Craft, MouseFilter = Control.MouseFilterEnum.Ignore };
            _gauges.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(_gauges);

            // Minimap at the middle of the left edge.
            _map = new MiniMap { Name = "MiniMap", Craft = Craft, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
            _map.SetAnchorsPreset(Control.LayoutPreset.CenterLeft);
            _map.OffsetLeft = 24.0f; _map.OffsetRight = 264.0f; _map.OffsetTop = -100.0f; _map.OffsetBottom = 140.0f;
            AddChild(_map);
            // The energy bar, flat at the bottom of the middle, in the gap between the two gauges.
            _energy = new EnergyBar { Name = "Energy", Craft = Craft, MouseFilter = Control.MouseFilterEnum.Ignore };
            _energy.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
            _energy.OffsetLeft = -165.0f; _energy.OffsetRight = 165.0f; _energy.OffsetTop = -76.0f; _energy.OffsetBottom = -30.0f;
            AddChild(_energy);

            _countdown = new CountdownDisplay { Name = "Countdown", MouseFilter = Control.MouseFilterEnum.Ignore };
            _countdown.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(_countdown);

            _stats = AddLabel(new Vector2(24, 16), 18);
            _status = AddLabel(new Vector2(24, 44), 18);
            // Where the car is, just above the build number in the bottom left, for screenshots.
            _where = new Label { Name = "Where", MouseFilter = Control.MouseFilterEnum.Ignore };
            _where.AddThemeFontSizeOverride("font_size", 16);
            _where.AddThemeColorOverride("font_color", new Color(1.0f, 1.0f, 1.0f, 0.85f));
            _where.AddThemeColorOverride("font_outline_color", new Color(0.0f, 0.0f, 0.0f, 0.7f));
            _where.AddThemeConstantOverride("outline_size", 4);
            _where.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
            _where.GrowVertical = Control.GrowDirection.Begin;
            _where.OffsetLeft = 10.0f;
            _where.OffsetBottom = -24.0f;
            AddChild(_where);
            // Small enough to end above the minimap.
            _help = AddLabel(new Vector2(24, 76), 14);
            _help.Text = HelpText;
            _race = AddLabel(new Vector2(0, 84), 26);
            _race.AnchorLeft = 1.0f;
            _race.AnchorRight = 1.0f;
            _race.OffsetLeft = -400.0f;
            _race.OffsetRight = -24.0f;
            _race.HorizontalAlignment = HorizontalAlignment.Right;

            // Places in a race: hidden otherwise.
            _places = new RacePlaces { Name = "Places", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
            _places.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(_places);

            // The alternate route a race asks for: hidden when it asks for none.
            _alternate = new AlternatePrompt { Name = "Alternate", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
            _alternate.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(_alternate);

            // A short message low in the middle, big enough to read while driving.
            _notice = AddLabel(Vector2.Zero, 32);
            _notice.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
            _notice.OffsetLeft = 0.0f; _notice.OffsetRight = 0.0f;
            _notice.OffsetTop = -210.0f; _notice.OffsetBottom = -100.0f; // clear of the energy bar, two lines too
            _notice.VerticalAlignment = VerticalAlignment.Bottom;
            _notice.HorizontalAlignment = HorizontalAlignment.Center;

            // The lap number, big, above the times.
            _lap = new LapBadge { Name = "LapBadge", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
            _lap.SetAnchorsPreset(Control.LayoutPreset.TopRight);
            _lap.OffsetLeft = -360.0f; _lap.OffsetRight = -24.0f; _lap.OffsetTop = 8.0f; _lap.OffsetBottom = 84.0f;
            AddChild(_lap);
        }

        /// <summary>The lap being driven, or 0 to hide it (test space).</summary>
        public void SetLap(int lap, int laps = 0)
        {
            _lap?.SetLap(lap, laps);
        }

        /// <summary>Show a race's places and cars, or go back to the time trial screen with null.</summary>
        public void SetRace(Race race)
        {
            _places.SetRace(race);
            _alternate.SetRace(race);
            _map.Race = race;
            if (race != null && !_inRace)
            {
                _helpWasOn = _help.Visible;
                _help.Visible = false;
            }
            else if (race == null && _inRace)
            {
                _help.Visible = _helpWasOn;
            }

            _inRace = race != null;
        }

        /// <summary>Say that the network is struggling, or "" when it isn't.</summary>
        public void SetTrouble(string words)
        {
            _places.Trouble = words;
        }

        private RacePlaces _places;
        private AlternatePrompt _alternate;
        private bool _inRace, _helpWasOn;

        /// <summary>The track, route, distance along the lap, x y z and heading, in the bottom left.</summary>
        public void ShowWhere(string text)
        {
            if (_where != null) _where.Text = text.Replace("   x ", "\nx "); // two lines, so it ends left of the energy bar
        }

        public void ShowStatus(string message, bool isError = false)
        {
            _status.Text = message;
            _status.Modulate = isError ? new Color(1.0f, 0.4f, 0.4f) : new Color(0.6f, 1.0f, 0.6f);
            _statusTimer = isError ? 8.0 : 2.5;
        }

        /// <summary>Show a few big words for a moment, for something just switched while driving.</summary>
        public void ShowNotice(string message)
        {
            _notice.Text = message;
            _noticeTimer = 1.8;
        }

        public void SetRaceText(string text)
        {
            if (_race != null && _race.Text != text)
            {
                _race.Text = text;
            }
        }

        /// <summary>The start countdown to draw in the middle of the screen, and the timed start that goes with it.</summary>
        public void SetCountdown(StartCountdown countdown, StartBoost boost)
        {
            _countdown.Boost = boost;
            _countdown.Countdown = countdown;
        }

        public void SetWrongWay(bool wrongWay)
        {
            _countdown.WrongWay = wrongWay;
        }

        /// <summary>Show the map for a track, or hide it (open floor) with null.</summary>
        public void SetTrack(TrackPath track)
        {
            _map.SetTrack(track);
        }

        public void ApplyTuning(CraftTuning t)
        {
            _mirrorOn = t.HudMirror;
            _mirror.Configure(t.HudMirrorWidth, t.HudMirrorEvery);
            _mirror.SetOn(_mirrorOn);
            _gauges.SizeScale = t.HudGaugeSize;
            _gauges.Opacity = t.HudGaugeOpacity;
            _map.Modulate = new Color(1, 1, 1, Mathf.Clamp(t.HudMapOpacity, 0.1f, 1.0f));
        }

        public void ToggleMirror()
        {
            _mirrorOn = !_mirrorOn;
            _mirror.SetOn(_mirrorOn);
            ShowStatus(_mirrorOn ? "Mirror on" : "Mirror off");
        }

        public void ToggleHelp()
        {
            _help.Visible = !_help.Visible;
        }

        public override void _Process(double delta)
        {
            _noticeTimer = Mathf.Max(0.0, _noticeTimer - delta);
            _notice.Modulate = new Color(1, 1, 1, Mathf.Clamp((float)_noticeTimer / 0.4f, 0.0f, 1.0f));
            if (Craft != null)
            {
                string surface = Craft.SurfaceName.Length > 0 ? "   " + Craft.SurfaceName : "";
                string drift = Craft.IsBoosting ? "   BOOST" : (Craft.IsDrifting ? (Craft.BoostChargeLevel > 0 ? $"   DRIFT {Craft.BoostChargeLevel}" : "   DRIFT") : "");
                // Graphics card time per frame: shows the headroom even when the frame rate is capped.
                Rid vp = GetViewport().GetViewportRid();
                if (!_measuring)
                {
                    RenderingServer.ViewportSetMeasureRenderTime(vp, true);
                    _measuring = true;
                    _vsync = DisplayServer.WindowGetVsyncMode() != DisplayServer.VSyncMode.Disabled;
                }

                // The mirror is a picture of its own, so it's added. If both numbers stay far under 1000 / FPS, neither is what holds the frame rate back.
                double gpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp) + _mirror.GpuTime;
                double cpu = RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp) + _mirror.CpuTime + RenderingServer.GetFrameSetupTimeCpu();
                _gpuSmooth = _gpuSmooth <= 0.0 ? gpu : _gpuSmooth + (gpu - _gpuSmooth) * 0.1;
                _cpuSmooth = _cpuSmooth <= 0.0 ? cpu : _cpuSmooth + (cpu - _cpuSmooth) * 0.1;
                string gpuText = _gpuSmooth > 0.0 ? $"  GPU {_gpuSmooth:0.0} ms  CPU {_cpuSmooth:0.0} ms" : "";
                // CPU above is only the drawing. The game itself: one physics step (120 a second). And whether frames wait for the screen.
                gpuText += $"  physics {Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0:0.0} ms" + (_vsync ? "  vsync" : "");
                _stats.Text = $"{Engine.GetFramesPerSecond():0} FPS{gpuText}   slide {Mathf.Abs(Craft.SlipAngleDeg):0}°   hover rays {Craft.GroundedRays}/4{drift}{surface}";
            }

            if (_statusTimer > 0.0)
            {
                _statusTimer -= delta;
                if (_statusTimer <= 0.0)
                {
                    _status.Text = "";
                }
            }
        }

        private Label AddLabel(Vector2 position, int fontSize)
        {
            var label = new Label
            {
                Position = position,
                LabelSettings = new LabelSettings
                {
                    FontSize = fontSize,
                    OutlineSize = 6,
                    OutlineColor = new Color(0, 0, 0, 0.8f),
                },
            };
            AddChild(label);
            return label;
        }
    }
}
