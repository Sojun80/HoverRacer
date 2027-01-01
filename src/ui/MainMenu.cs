using Godot;
using System;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Main menu, track choice and the pause menu, drawn over the paused game.
    /// Works with the mouse, the keyboard (arrows, Enter, Esc) and a controller
    /// (D-pad or left stick, A to pick, B to go back, Start to pause). StickSteps turns the stick into single steps.
    /// </summary>
    public partial class MainMenu : CanvasLayer
    {
        public enum Screen { Hidden, Title, Tracks, Pause, Race, Network, Find, Lobby, Loading, RacePause, Results, Viewer }

        /// <summary>A track in the time trial list. Mode is Main's mode number, or -1 for a locked slot.</summary>
        public readonly struct TrackEntry
        {
            public TrackEntry(int number, string name, string about, int mode)
            {
                Number = number; Name = name; About = about; Mode = mode;
            }

            public int Number { get; }
            public string Name { get; }
            public string About { get; }
            public int Mode { get; }
        }

        private static readonly Color Accent = new Color(0.25f, 0.95f, 1.0f);
        private static readonly Color Pink = new Color(1.0f, 0.35f, 0.85f);

        public Main Game { get; set; }
        public Screen Current { get; private set; } = Screen.Hidden;

        private readonly List<TrackEntry> _tracks = new List<TrackEntry>();
        private Control _root;
        private VBoxContainer _title, _trackList, _pause;
        private Label _pauseTrack;
        private ColorRect _loadingBack;
        private Screen _tracksBack = Screen.Title;
        private int _pauseFrames;
        private bool _openedOnce;
        private Theme _theme;

        public override void _Ready()
        {
            Layer = 10;
            ProcessMode = ProcessModeEnum.Always;
            _theme = MakeTheme();

            _root = new Control { Theme = _theme };
            _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(_root);

            // Dark shade over the game, heavier on the left where the buttons sit.
            var shade = new TextureRect
            {
                Texture = new GradientTexture2D
                {
                    Gradient = new Gradient
                    {
                        Offsets = new[] { 0.0f, 0.45f, 1.0f },
                        Colors = new[] { new Color(0.02f, 0.02f, 0.06f, 0.94f), new Color(0.02f, 0.02f, 0.06f, 0.86f), new Color(0.02f, 0.02f, 0.06f, 0.45f) },
                    },
                    Width = 64,
                    Height = 4,
                },
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            _root.AddChild(shade);

            // Solid while a map loads, so nothing shows until it runs smoothly.
            _loadingBack = new ColorRect { Color = new Color(0.02f, 0.02f, 0.05f), MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
            _loadingBack.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            _root.AddChild(_loadingBack);

            // One-line rows and a higher start, so everything fits on the screen.
            _title = MakeColumn();
            _title.OffsetTop = 24.0f;
            AddHeading(_title, "HOVER RACER", 64, Accent);
            AddHeading(_title, CrashTrail.LastRunCrashed ? "beta   ·   the last run crashed: OPEN LOGS has its log, crash-...txt" : "beta", 22, Pink);
            AddGap(_title, 2);
            AddButton(_title, "TIME TRIAL", "Best lap on a track of your choice", () => ShowTracks(Screen.Title));
            AddButton(_title, "RACE   ·   against AI racers", "", () => Show(Screen.Race));
            AddButton(_title, "NETWORK RACE   ·   against other PCs", "", () => Show(Screen.Network));
            _titleCar = AddButton(_title, "", "", () => StepCar(1));
            AddButton(_title, "HERO MODE   ·   coming later", "", null);
            AddButton(_title, "EXIT GAME", "", ExitGame);
            AddGap(_title, 2);
            AddHeading(_title, "DEVELOPER", 16, new Color(1, 1, 1, 0.55f));
            HBoxContainer tools = AddPair(_title);
            AddButton(tools, "TEST SPACE", "", () => StartMode(0));
            AddButton(tools, "MAP VIEWER", "", () => OpenViewer(Screen.Title));
            AddButton(tools, "OPEN LOGS", "", CrashTrail.OpenFolder);
            JoinPair(tools);
            AddSwitches(_title);
            AddGap(_title, 2);
            if (GraphicsQuality.SliderEnabled) _detailButtons.Add(AddButton(_title, "", "", () => StepDetail(1, true)));
            AddVolumeRows(_title);

            _trackList = MakeColumn();
            _trackList.OffsetTop = 24.0f; // room for the light, car and ghost rows under the tracks
            _trackList.AddThemeConstantOverride("separation", 4);
            AddHeading(_trackList, "TIME TRIAL", 44, Accent);
            AddHeading(_trackList, "Choose a track   ·   left and right on CAR change your car", 22, new Color(1, 1, 1, 0.8f));
            AddGap(_trackList, 8);

            _pause = MakeColumn();
            _pause.OffsetTop = 24.0f;
            AddHeading(_pause, "PAUSED", 52, Accent);
            _pauseTrack = AddHeading(_pause, "", 22, new Color(1, 1, 1, 0.8f));
            AddGap(_pause, 10);
            AddButton(_pause, "RESUME", "", Resume);
            AddButton(_pause, "RESTART   ·   back to the start line", "", () => { Game.RestartRun(); Resume(); });
            HBoxContainer places = AddPair(_pause);
            AddButton(places, "CHOOSE TRACK", "", () => ShowTracks(Screen.Pause));
            AddButton(places, "MAP VIEWER", "", () => OpenViewer(Screen.Pause));
            JoinPair(places);
            HBoxContainer leave = AddPair(_pause);
            AddButton(leave, "MAIN MENU", "", () => Show(Screen.Title));
            AddButton(leave, "EXIT GAME", "", ExitGame);
            JoinPair(leave);
            AddGap(_pause, 12);
            _pauseEngine = AddButton(_pause, "", "", () => SwitchEngine(1));
            _pauseGhost = AddButton(_pause, "", "", SwitchGhost);
            AddSwitches(_pause);
            _pauseMarks = AddButton(_pause, "OPEN MARKS FOLDER   ·   F9 or right stick marks a spot", "", SpotMarker.OpenFolder);
            ShowGhost();
            if (GraphicsQuality.SliderEnabled)
            {
                AddGap(_pause, 18);
                _detailButtons.Add(AddButton(_pause, "", "", () => StepDetail(1, true)));
            }

            AddVolumeRows(_pause);
            BuildRaceScreens();
            ShowDetail();
            ShowVolumes();

            _preview = new CarPreview();
            _root.AddChild(_preview);
            ShowCar();

            Show(Screen.Hidden);
        }

        /// <summary>Fill the time trial list. Call once, before the menu opens.</summary>
        public void SetTracks(IEnumerable<TrackEntry> tracks)
        {
            _tracks.Clear();
            _tracks.AddRange(tracks);
            RebuildTrackButtons();
        }

        public void Show(Screen screen)
        {
            OpenRaceScreen(screen);
            _stick.Hush();
            Current = screen;
            GameAudio.MenuOpened();
            _root.Visible = screen != Screen.Hidden && screen != Screen.Viewer;
            _loadingBack.Visible = screen == Screen.Loading;
            _title.Visible = screen == Screen.Title;
            _trackList.Visible = screen == Screen.Tracks;
            _pause.Visible = screen == Screen.Pause;
            foreach (var column in _raceColumns) column.Value.Visible = column.Key == screen;
            ShowRaceScreen();
            _preview.Visible = screen is Screen.Title or Screen.Tracks or Screen.Race or Screen.Lobby;
            // The track rows are longer, so the car stands further over and smaller beside them.
            _preview.Position = screen == Screen.Tracks ? new Vector2(1060.0f, 190.0f) : new Vector2(930.0f, 100.0f);
            _preview.Scale = Vector2.One * (screen == Screen.Tracks ? 0.78f : 1.0f);
            ShowDetail();
            Game?.SetHudVisible(screen == Screen.Hidden);
            Input.MouseMode = screen == Screen.Hidden ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;

            if (screen == Screen.Hidden)
            {
                _root.GetViewport().GuiReleaseFocus();
                GetTree().Paused = false;
                return;
            }

            if (screen == Screen.Tracks)
            {
                RebuildTrackButtons();
            }

            if (screen == Screen.Pause)
            {
                _pauseTrack.Text = Game?.PauseSummary ?? "";
                ShowEngine(); // it may have been switched while driving
            }

            // Freeze the game underneath the menu at once, except when the game
            // first opens: then let the camera settle behind the craft for a few frames.
            if (!_openedOnce)
            {
                _openedOnce = true;
                _pauseFrames = 3;
            }
            else
            {
                GetTree().Paused = Game?.MenuPauses ?? true;
            }
            CallDeferred(MethodName.FocusFirst);
        }

        private readonly StickSteps _stick = new StickSteps();

        public override void _Process(double delta)
        {
            RaceScreens();
            if (Current is not (Screen.Hidden or Screen.Viewer) && _stick.Tick((float)delta) is string step)
            {
                GetViewport().PushInput(new InputEventAction { Action = step, Pressed = true, Strength = 1.0f }); // from here on the same as the D-pad
            }

            if (_pauseFrames > 0 && --_pauseFrames == 0 && Current != Screen.Hidden)
            {
                GetTree().Paused = true;
            }
        }

        private void AddSwitches(Control parent)
        {
            HBoxContainer pair = AddPair(parent);
            AddDebugRow(pair);
            AddVsyncRow(pair);
            JoinPair(pair);
        }

        private void AddVsyncRow(Control parent)
        {
            AddChoice(parent, () => $"VSYNC   <  {(FramePacing.On ? "ON" : "OFF")}  >", _ => FramePacing.On = !FramePacing.On);
        }

        /// <summary>DEBUG MODE: a time trial also has what only races have, so it can be tried alone.</summary>
        private void AddDebugRow(Control parent)
        {
            AddChoice(parent, () => $"DEBUG MODE   <  {(DebugMode.On ? "ON" : "OFF")}  >", _ =>
            {
                DebugMode.On = !DebugMode.On;
                Game.SwitchObstacles();
            });
        }

        private Button _pauseGhost, _tracksGhost; // the ghost switch on the pause and track screens

        private void SwitchGhost()
        {
            Game.GhostOn = !Game.GhostOn;
            ShowGhost();
        }

        private void ShowGhost()
        {
            foreach (Button button in new[] { _pauseGhost, _tracksGhost })
            {
                if (button != null) button.Text = $"GHOST   <  {(Game != null && Game.GhostOn ? "ON" : "OFF")}  >" + "   ·   your best lap";
            }
        }

        private Button _titleCar, _tracksCar; // the car rows on the title and track screens
        private CarPreview _preview;

        private void StepCar(int direction)
        {
            Game.SetCar(CarProfile.Current.Next(direction));
            ShowCar();
            if (Current == Screen.Tracks)
            {
                RebuildTrackButtons(); // each car has its own best times
                _tracksCar.GrabFocus();
            }
        }

        private void ShowCar()
        {
            string text = $"CAR   <  {CarProfile.Current.Name.ToUpper()}  >";
            _titleCar.Text = text;
            if (_tracksCar != null) _tracksCar.Text = text;
            if (Game != null) _preview.Show(CarProfile.Current, Game.TuningFor(CarProfile.Current));
        }

        private Button _pauseEngine; // the car's engine sound, on the pause screen

        private void SwitchEngine(int direction)
        {
            Game.NextEngine(direction);
            ShowEngine();
        }

        private void ShowEngine()
        {
            CarProfile car = Game?.PlayersCar ?? CarProfile.Current;
            _pauseEngine.Text = $"{car.Name.ToUpper()} ENGINE   ·   {car.Engine.Voice.Maker}" + (car.Engines.Length > 1 ? $"   <  {car.Engine.Label}  >" : "");
        }

        private Button _pauseMarks;
        private readonly List<Button> _detailButtons = new List<Button>();

        /// <summary>One step of the detail slider (five steps from plain to max). Pressing wraps round; left and right stop at the ends.</summary>
        private void StepDetail(int direction, bool wrap)
        {
            int step = Mathf.RoundToInt(SceneryDetail.Level * 4.0f) + direction;
            if (wrap && step > 4) step = 0;
            SceneryDetail.Level = Mathf.Clamp(step, 0, 4) / 4.0f;
            ShowDetail();
        }

        private void ShowDetail()
        {
            float level = SceneryDetail.Level;
            string bar = "";
            for (int k = 0; k <= 4; k++) bar += k <= Mathf.RoundToInt(level * 4.0f) ? "|" : ".";
            foreach (Button button in _detailButtons)
            {
                bool roomy = button.GetParent() == _pause;
                button.Text = $"DETAIL   <  {GraphicsQuality.Name(level)}  {bar}  >" + (roomy ? "\nLeft and right to change. Higher looks better and costs more." : "");
                button.CustomMinimumSize = new Vector2(460, roomy ? 70 : 48);
            }
        }

        private readonly List<(Button Button, bool Music)> _volumeButtons = new List<(Button, bool)>();

        private void AddVolumeRows(Control parent)
        {
            _volumeButtons.Add((AddButton(parent, "", "", () => StepVolume(true, 1, true)), true));
            _volumeButtons.Add((AddButton(parent, "", "", () => StepVolume(false, 1, true)), false));
        }

        /// <summary>One step of music or effects volume (0 to 10). Pressing wraps round to 0; left and right stop at the ends.</summary>
        private void StepVolume(bool music, int direction, bool wrap)
        {
            int step = Mathf.RoundToInt((music ? GameAudio.MusicVolume : GameAudio.EffectsVolume) * 10.0f) + direction;
            if (wrap && step > 10) step = 0;
            GameAudio.SetVolume(music, step / 10.0f);
            ShowVolumes();
        }

        private void ShowVolumes()
        {
            foreach ((Button button, bool music) in _volumeButtons)
            {
                int step = Mathf.RoundToInt((music ? GameAudio.MusicVolume : GameAudio.EffectsVolume) * 10.0f);
                button.Text = $"{(music ? "MUSIC" : "EFFECTS")}   <  {(step == 0 ? "OFF" : step.ToString())}  {new string('|', step)}{new string('.', 10 - step)}  >";
            }
        }

        public override void _Input(InputEvent e)
        {
            bool stick = _stick.Follow(e);
            if (Current == Screen.Viewer) return; // it reads its own keys
            if (stick && Current != Screen.Hidden)
            {
                GetViewport().SetInputAsHandled(); // _Process makes the steps
                return;
            }

            if (Current != Screen.Hidden && (TooSoon(e) || StepChoice(e)))
            {
                GetViewport().SetInputAsHandled();
                return;
            }

            foreach ((Button button, bool music) in _volumeButtons)
            {
                if (Current != Screen.Hidden && button.HasFocus() && (e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right")))
                {
                    StepVolume(music, e.IsActionPressed("ui_left") ? -1 : 1, false);
                    GameAudio.MenuMove(); // so you can hear the new level
                    GetViewport().SetInputAsHandled();
                    return;
                }
            }

            foreach (Button button in new[] { _titleCar, _tracksCar })
            {
                if (Current != Screen.Hidden && button != null && button.HasFocus() && (e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right")))
                {
                    StepCar(e.IsActionPressed("ui_left") ? -1 : 1);
                    GameAudio.MenuMove();
                    GetViewport().SetInputAsHandled();
                    return;
                }
            }

            foreach (Button button in _detailButtons)
            {
                if (Current != Screen.Hidden && button.HasFocus() && (e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right")))
                {
                    StepDetail(e.IsActionPressed("ui_left") ? -1 : 1, false);
                    GameAudio.MenuMove();
                    GetViewport().SetInputAsHandled();
                    return;
                }
            }

            if (Current != Screen.Hidden && _pauseEngine.HasFocus() && (e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right")))
            {
                SwitchEngine(e.IsActionPressed("ui_left") ? -1 : 1);
                GameAudio.MenuMove();
                GetViewport().SetInputAsHandled();
                return;
            }

            foreach (Button button in new[] { _pauseGhost, _tracksGhost })
            {
                if (Current != Screen.Hidden && button != null && button.HasFocus() && (e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right")))
                {
                    SwitchGhost();
                    GetViewport().SetInputAsHandled();
                    return;
                }
            }

            if (Current == Screen.Hidden)
            {
                if (e.IsActionPressed(InputSetup.Pause))
                {
                    Show(Game.CurrentRace != null ? Screen.RacePause : Screen.Pause);
                    GameAudio.MenuBack();
                    GetViewport().SetInputAsHandled();
                }

                return;
            }

            // P also pauses, but not while someone is typing it in a name.
            bool typing = GetViewport().GuiGetFocusOwner() is LineEdit;
            bool back = e.IsActionPressed("ui_cancel") || (!typing && e.IsActionPressed(InputSetup.Pause));
            if (!back)
            {
                return;
            }

            GetViewport().SetInputAsHandled();
            if (Current != Screen.Title) GameAudio.MenuBack();
            switch (Current)
            {
                case Screen.Pause: Resume(); break;
                case Screen.Tracks: Show(_tracksBack); break;
                default: RaceBack(); break;
            }
        }

        private void ExitGame() => GameAudio.QuitGame(GetTree());

        private void Resume()
        {
            Show(Screen.Hidden);
        }

        private void ShowTracks(Screen back)
        {
            _tracksBack = back;
            Show(Screen.Tracks);
        }

        private void StartMode(int mode)
        {
            Game.Load(mode, () => Game.StartMode(mode));
        }

        private void FocusFirst()
        {
            VBoxContainer column = Current switch
            {
                Screen.Title => _title,
                Screen.Tracks => _trackList,
                Screen.Pause => _pause,
                _ => _raceColumns.GetValueOrDefault(Current),
            };
            if (column == null)
            {
                return;
            }

            foreach (Node child in column.GetChildren())
            {
                if (child is Button b && !b.Disabled && b.Visible)
                {
                    b.GrabFocus();
                    return;
                }
            }
        }

        private void RebuildTrackButtons()
        {
            foreach (Node child in _trackList.GetChildren())
            {
                if (child is Button or HBoxContainer)
                {
                    _choices.RemoveAll(c => c.Button.GetParent() == child);
                    _trackList.RemoveChild(child);
                    child.QueueFree();
                }
            }

            foreach (TrackEntry t in _tracks)
            {
                if (t.Mode < 0)
                {
                    AddButton(_trackList, $"{t.Number}   ????", t.About, null);
                    continue;
                }

                double best = Game?.BestLap(t.Mode) ?? -1;
                string about = best > 0 ? $"{t.About}   ·   best {Main.FormatTime(best)}" : t.About;
                int mode = t.Mode;
                Button row = AddButton(_trackList, $"{t.Number}   {t.Name}", about, () => StartMode(mode));
                row.CustomMinimumSize = new Vector2(460f, 60f);
                row.AddThemeFontSizeOverride("font_size", 19);
            }

            HBoxContainer light = AddPair(_trackList);
            AddLightRows(light);
            JoinPair(light);
            _tracksCar = AddButton(_trackList, "", "", () => StepCar(1));
            ShowCar();
            _tracksGhost = AddButton(_trackList, "", "", SwitchGhost);
            ShowGhost();
            AddButton(_trackList, "BACK", "", () => Show(_tracksBack));
            ShowRaceScreen(); // puts the words on the light rows
        }

        private VBoxContainer MakeColumn()
        {
            var column = new VBoxContainer();
            column.SetAnchorsPreset(Control.LayoutPreset.LeftWide);
            column.OffsetLeft = 120.0f;
            column.OffsetRight = 700.0f;
            column.OffsetTop = 110.0f;
            column.OffsetBottom = -60.0f;
            column.AddThemeConstantOverride("separation", 8);
            _root.AddChild(column);
            return column;
        }

        private static Label AddHeading(Control parent, string text, int size, Color color)
        {
            var label = new Label
            {
                Text = text,
                LabelSettings = new LabelSettings { FontSize = size, FontColor = color, OutlineSize = 4, OutlineColor = new Color(0, 0, 0, 0.6f) },
            };
            parent.AddChild(label);
            return label;
        }

        private static void AddGap(Control parent, float height)
        {
            parent.AddChild(new Control { CustomMinimumSize = new Vector2(0, height), MouseFilter = Control.MouseFilterEnum.Ignore });
        }

        /// <summary>A wide button with a big name and a small line under it. A null action makes it grayed out.</summary>
        private static Button AddButton(Control parent, string name, string about, Action action)
        {
            var button = new Button
            {
                Text = string.IsNullOrEmpty(about) ? name : $"{name}\n{about}",
                Alignment = HorizontalAlignment.Left,
                CustomMinimumSize = new Vector2(460, string.IsNullOrEmpty(about) ? 48 : 70),
                Disabled = action == null,
                FocusMode = action == null ? Control.FocusModeEnum.None : Control.FocusModeEnum.All,
            };
            if (action != null)
            {
                button.Pressed += action;
                button.Pressed += name == "BACK" ? GameAudio.MenuBack : GameAudio.MenuPick;
                button.FocusEntered += GameAudio.MenuMove;
                // Mouse hover moves the focus too, so mouse and keys never disagree.
                button.MouseEntered += () => button.GrabFocus();
            }

            parent.AddChild(button);
            return button;
        }

        private static Theme MakeTheme()
        {
            var theme = new Theme { DefaultFontSize = 24 };
            StyleBoxFlat Box(Color bg, Color border, int borderWidth)
            {
                var box = new StyleBoxFlat
                {
                    BgColor = bg,
                    BorderColor = border,
                    ContentMarginLeft = 22, ContentMarginRight = 22, ContentMarginTop = 8, ContentMarginBottom = 8,
                };
                box.SetBorderWidthAll(0);
                box.BorderWidthLeft = borderWidth;
                box.SetCornerRadiusAll(4);
                return box;
            }

            theme.SetStylebox("normal", "Button", Box(new Color(0.08f, 0.1f, 0.18f, 0.75f), Accent, 0));
            theme.SetStylebox("hover", "Button", Box(new Color(0.08f, 0.32f, 0.42f, 0.9f), Accent, 6));
            theme.SetStylebox("pressed", "Button", Box(new Color(0.1f, 0.5f, 0.6f, 0.95f), Accent, 6));
            // Focus draws on top of the button, so it is an outline only.
            StyleBoxFlat focus = Box(new Color(0, 0, 0, 0), Accent, 6);
            focus.BorderWidthTop = 2; focus.BorderWidthRight = 2; focus.BorderWidthBottom = 2;
            theme.SetStylebox("focus", "Button", focus);
            theme.SetStylebox("disabled", "Button", Box(new Color(0.06f, 0.06f, 0.1f, 0.5f), Accent, 0));
            theme.SetColor("font_color", "Button", new Color(0.92f, 0.95f, 1.0f));
            theme.SetColor("font_hover_color", "Button", Colors.White);
            theme.SetColor("font_focus_color", "Button", Colors.White);
            theme.SetColor("font_pressed_color", "Button", Colors.White);
            theme.SetColor("font_disabled_color", "Button", new Color(1, 1, 1, 0.3f));
            return theme;
        }
    }
}
