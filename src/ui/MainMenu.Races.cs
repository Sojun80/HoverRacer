using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HoverRacer
{
    /// <summary>
    /// The menu screens for races: against AI racers on this PC, and between PCs
    /// (host, find, lobby), with the pause and results screens they share.
    /// </summary>
    public partial class MainMenu
    {
        private const string Allow = "If Windows asks about the network, press Allow.";
        private static readonly Color Dim = new Color(1, 1, 1, 0.75f);

        /// <summary>A row whose value changes with left and right (or a press).</summary>
        private sealed class Choice
        {
            public Button Button;
            public Func<string> Text;
            public Action<int> Step;
        }

        private readonly Dictionary<Screen, VBoxContainer> _raceColumns = new Dictionary<Screen, VBoxContainer>();
        private readonly List<Choice> _choices = new List<Choice>();

        // A race on this PC alone.
        private int _soloMode = 4, _soloLaps = RaceSetup.DefaultLaps, _soloAlternate = 1, _soloCars = RaceSetup.MaxCars;
        private AiLevel _level = AiLevel.Medium;
        private bool _catchUp = true, _obstacles = true;
        private static readonly string[] Levels = { "EASY", "MEDIUM", "HARD" };

        // Between PCs.
        private readonly GameFinder _finder = new GameFinder();
        private string _myName;
        private int _myPaint;
        private LineEdit _nameBox, _addressBox;
        private Label _networkNote, _findNote, _lobbyTitle, _lobbyAddress, _lobbyPlayers, _lobbyNote, _lobbyRace, _resultsTitle, _resultsNote, _loadingNote;
        private ProgressBar _loadingBar;
        private Button _startRace, _again, _resultsBack, _dontWait, _racePauseRestart, _racePauseLeave, _lobbyLeave, _resultsLeave;
        private bool _sureToLeave;
        private ulong _openedAt;
        private VBoxContainer _found;
        private readonly List<Button> _hostRows = new List<Button>(), _aiRows = new List<Button>();
        private GridContainer _table;
        private string _foundShown = "", _tableShown = "";
        private ulong _lookingSince;

        private void BuildRaceScreens()
        {
            _myName = GameSettings.LoadText("player", "name", "Player");
            _myPaint = Mathf.Clamp(GameSettings.LoadNumber("player", "paint", 0), 0, CarPaint.Colors.Length - 1);
            _soloMode = GameSettings.LoadNumber("race", "track", 4);
            if (!Main.IsRaceTrack(_soloMode)) _soloMode = 4;

            _level = (AiLevel)Mathf.Clamp(GameSettings.LoadNumber("race", "level", 1), 0, 2);
            _catchUp = GameSettings.LoadNumber("race", "catch_up", 1) > 0;
            _obstacles = GameSettings.LoadNumber("race", "obstacles", 1) > 0;

            // Against AI racers.
            VBoxContainer solo = AddScreen(Screen.Race, "RACE", 44);
            AddHeading(solo, "You against AI racers, from the last starting spot", 22, Dim);
            AddGap(solo, 16);
            AddChoice(solo, () => $"TRACK   <  {Main.TrackName(_soloMode).ToUpper()}  >", d => _soloMode = StepTrack(_soloMode, d));
            AddLightRows(solo);
            HBoxContainer soloLaps = AddPair(solo);
            AddChoice(soloLaps, () => $"LAPS   <  {_soloLaps}  >", d => _soloLaps = Round(_soloLaps + d, 1, 9));
            AddChoice(soloLaps, () => AlternateText(_soloMode, _soloLaps, _soloAlternate), d => _soloAlternate = StepAlternate(_soloMode, _soloLaps, _soloAlternate, d));
            JoinPair(soloLaps);
            AddChoice(solo, () => $"CARS   <  {_soloCars}  >", d => _soloCars = Round(_soloCars + d, 2, RaceSetup.MaxCars));
            AddChoice(solo, () => $"AI RACERS   <  {Levels[(int)_level]}  >", d => _level = (AiLevel)Round((int)_level + d, 0, 2));
            AddChoice(solo, () => CatchUpText(_catchUp), _ => _catchUp = !_catchUp);
            AddChoice(solo, () => ObstacleText(_obstacles), _ => _obstacles = !_obstacles);
            AddCarRow(solo);
            AddGap(solo, 10);
            AddButton(solo, "START RACE", "", () =>
            {
                GameSettings.SaveNumber("race", "track", _soloMode);
                SaveLevel();
                Game.Load(_soloMode, () => Game.StartSoloRace(_soloMode, _soloLaps, _soloCars, _level, _catchUp, LightChoice.Load(), RaceSetup.FitAlternate(_soloMode, _soloLaps, _soloAlternate), _obstacles));
            });
            AddButton(solo, "BACK", "", () => Show(Screen.Title));

            // Host or join.
            VBoxContainer network = AddScreen(Screen.Network, "NETWORK RACE", 44);
            AddHeading(network, "Each on your own PC, on the same home network", 22, Dim);
            AddGap(network, 12);
            _networkNote = AddNote(network);
            _nameBox = AddBox(network, "YOUR NAME", _myName, 14);
            _nameBox.TextChanged += text => { _myName = text; };
            _nameBox.FocusExited += SaveMe;
            AddGap(network, 10);
            AddButton(network, "HOST A RACE", "This PC sets up the race and the others join it", Host);
            AddButton(network, "JOIN A RACE", "Find the race the other PC is hosting", () => Show(Screen.Find));
            AddButton(network, "BACK", "", () => Show(Screen.Title));

            // Looking for a race.
            VBoxContainer find = AddScreen(Screen.Find, "JOIN A RACE", 44);
            _findNote = AddNote(find);
            _found = new VBoxContainer();
            _found.AddThemeConstantOverride("separation", 8);
            find.AddChild(_found);
            AddGap(find, 14);
            _addressBox = AddBox(find, "OR TYPE THE ADDRESS THE OTHER PC SHOWS", GameSettings.LoadText("player", "address", ""), 60);
            _addressBox.PlaceholderText = "192.168.1.20";
            _addressBox.TextSubmitted += _ => JoinTyped();
            AddButton(find, "CONNECT", "", JoinTyped);
            AddButton(find, "BACK", "", () => { Game.Net.Leave(); Show(Screen.Network); });

            // The lobby.
            VBoxContainer lobby = AddScreen(Screen.Lobby, "", 44);
            lobby.OffsetTop = 60.0f;
            _lobbyTitle = (Label)lobby.GetChild(0);
            _lobbyAddress = AddNote(lobby);
            AddGap(lobby, 6);
            _lobbyPlayers = AddHeading(lobby, "", 24, Colors.White);
            AddGap(lobby, 6);
            _lobbyRace = AddHeading(lobby, "", 22, Dim);
            RaceOptions Options() => Game.Net.Options;
            _hostRows.Add(AddChoice(lobby, () => $"TRACK   <  {Main.TrackName(Options().Mode).ToUpper()}  >", d => { Options().Mode = StepTrack(Options().Mode, d); Game.Net.OptionsChanged(); }));
            HBoxContainer light = AddPair(lobby), laps = AddPair(lobby), rivals = AddPair(lobby);
            _hostRows.Add(AddChoice(light, () => TimeText(Options().Light), d => { Options().Light = Options().Light.StepTime(d); Game.Net.OptionsChanged(); }));
            _hostRows.Add(AddChoice(light, () => FogText(Options().Light), d => { Options().Light = Options().Light.StepFog(d); Game.Net.OptionsChanged(); }));
            _hostRows.Add(AddChoice(laps, () => $"LAPS   <  {Options().Laps}  >", d => { Options().Laps = Round(Options().Laps + d, 1, 9); Game.Net.OptionsChanged(); }));
            _hostRows.Add(AddChoice(laps, () => AlternateText(Options().Mode, Options().Laps, Options().AlternateLaps), d => { Options().AlternateLaps = StepAlternate(Options().Mode, Options().Laps, Options().AlternateLaps, d); Game.Net.OptionsChanged(); }));
            _hostRows.Add(AddChoice(rivals, () => $"AI RACERS   <  {(Options().Computers == 0 ? "NONE" : Options().Computers.ToString())}  >", d => { Options().Computers = Round(Options().Computers + d, 0, RaceSetup.MaxCars - 1); Game.Net.OptionsChanged(); }));
            _aiRows.Add(AddChoice(rivals, () => $"AI LEVEL   <  {Levels[(int)Options().Level]}  >", d => { Options().Level = _level = (AiLevel)Round((int)Options().Level + d, 0, 2); SaveLevel(); Game.Net.OptionsChanged(); }));
            foreach (HBoxContainer pair in new[] { light, laps, rivals }) JoinPair(pair);
            _aiRows.Add(AddChoice(lobby, () => CatchUpText(Options().CatchUp), _ => { Options().CatchUp = _catchUp = !Options().CatchUp; SaveLevel(); Game.Net.OptionsChanged(); }));
            _hostRows.Add(AddChoice(lobby, () => ObstacleText(Options().Obstacles), _ => { Options().Obstacles = _obstacles = !Options().Obstacles; SaveLevel(); Game.Net.OptionsChanged(); }));
            AddChoice(lobby, () => $"YOUR COLOR   <  {CarPaint.Names[Game.Net.Players.FirstOrDefault(p => p.Id == Game.Net.MyId)?.Paint ?? _myPaint]}  >", d =>
            {
                Game.Net.StepPaint(d);
                _myPaint = Game.Net.Players.FirstOrDefault(p => p.Id == Game.Net.MyId)?.Paint ?? _myPaint;
                SaveMe();
            });
            AddCarRow(lobby);
            AddGap(lobby, 6);
            _startRace = AddButton(lobby, "START RACE", "", () => Game.Net.StartRace(Game.SharedTuning()));
            _lobbyLeave = AddButton(lobby, "LEAVE", "", LeaveNetwork);
            _lobbyNote = AddNote(lobby);

            VBoxContainer loading = AddScreen(Screen.Loading, "GETTING READY", 44);
            _loadingNote = AddHeading(loading, "", 24, Dim);
            AddGap(loading, 10);
            _loadingBar = new ProgressBar { MinValue = 0.0, MaxValue = 1.0, Step = 0.0, ShowPercentage = false, CustomMinimumSize = new Vector2(460.0f, 14.0f) };
            loading.AddChild(_loadingBar);

            // Pause, in a race.
            VBoxContainer pause = AddScreen(Screen.RacePause, "PAUSED", 52);
            pause.OffsetTop = 60.0f;
            AddGap(pause, 16);
            AddButton(pause, "RESUME", "", Resume);
            AddButton(pause, "PUT ME BACK ON THE ROAD", "", () => { if (Game.CurrentRace?.Started == true) Game.CurrentRace.Player?.Laps.AskPutBack(); Resume(); });
            _racePauseRestart = AddButton(pause, "RESTART RACE", "", () => { Game.Rematch(); Resume(); });
            _racePauseLeave = AddButton(pause, "LEAVE RACE", "", LeaveRace);
            AddGap(pause, 14);
            if (GraphicsQuality.SliderEnabled) _detailButtons.Add(AddButton(pause, "", "", () => StepDetail(1, true)));
            AddVsyncRow(pause);
            AddVolumeRows(pause);

            // Results.
            VBoxContainer results = AddScreen(Screen.Results, "", 52);
            results.OffsetTop = 60.0f;
            results.OffsetRight = 900.0f;
            _resultsTitle = (Label)results.GetChild(0);
            _table = new GridContainer { Columns = 5 };
            _table.AddThemeConstantOverride("h_separation", 34);
            _table.AddThemeConstantOverride("v_separation", 6);
            results.AddChild(_table);
            AddGap(results, 14);
            _resultsNote = AddNote(results);
            _again = AddButton(results, "RACE AGAIN", "", () => { Game.Rematch(); if (!Game.Net.On) Show(Screen.Hidden); });
            _dontWait = AddButton(results, "END THE RACE NOW", "", () => Game.Net.ToLobby());
            _resultsBack = AddButton(results, "CHANGE TRACK", "", () =>
            {
                if (Game.Net.On) { Game.Net.ToLobby(); return; }
                Game.EndRace();
                Show(Screen.Race);
            });
            _resultsLeave = AddButton(results, "MAIN MENU", "", () =>
            {
                if (Game.Net.On && !_sureToLeave)
                {
                    // The boost button also presses menu buttons, so leaving the others takes two presses.
                    _sureToLeave = true;
                    _resultsLeave.Text = "PRESS AGAIN TO LEAVE THE OTHERS";
                    return;
                }

                Game.Net.Leave();
                Game.EndRace();
                Show(Screen.Title);
            });
        }

        // ---------------------------------------------------------------- building blocks

        private VBoxContainer AddScreen(Screen screen, string heading, int size)
        {
            VBoxContainer column = MakeColumn();
            AddHeading(column, heading, size, Accent);
            _raceColumns[screen] = column;
            return column;
        }

        private Button AddChoice(Control parent, Func<string> text, Action<int> step)
        {
            var choice = new Choice { Text = text, Step = step };
            choice.Button = AddButton(parent, " ", "", () => { step(1); ShowRaceScreen(); });
            _choices.Add(choice);
            return choice.Button;
        }

        private static Label AddNote(Control parent)
        {
            Label note = AddHeading(parent, "", 20, Dim);
            note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            note.CustomMinimumSize = new Vector2(560, 0);
            return note;
        }

        private static LineEdit AddBox(Control parent, string label, string text, int longest)
        {
            AddHeading(parent, label, 18, Dim);
            var box = new LineEdit { Text = text, MaxLength = longest, CustomMinimumSize = new Vector2(460, 48), SelectAllOnFocus = true };
            box.AddThemeFontSizeOverride("font_size", 24);
            parent.AddChild(box);
            return box;
        }

        private static int Round(int value, int least, int most) => value > most ? least : (value < least ? most : value);

        private static int StepTrack(int mode, int direction)
        {
            int at = Array.IndexOf(Main.RaceTracks, mode);
            return Main.RaceTracks[Round(at + direction, 0, Main.RaceTracks.Length - 1)];
        }

        /// <summary>Two short rows side by side, where a screen has no height left. Left and right change a row, so up and down go through both: see JoinPair.</summary>
        private static HBoxContainer AddPair(Control parent)
        {
            var pair = new HBoxContainer();
            pair.AddThemeConstantOverride("separation", 8);
            parent.AddChild(pair);
            return pair;
        }

        private static void JoinPair(HBoxContainer pair)
        {
            for (int n = 0; n < pair.GetChildCount(); n++)
            {
                var button = (Button)pair.GetChild(n);
                button.CustomMinimumSize = new Vector2(0.0f, button.CustomMinimumSize.Y);
                button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                if (n == 0) continue;
                var left = (Button)pair.GetChild(n - 1);
                left.FocusNeighborBottom = left.GetPathTo(button);
                button.FocusNeighborTop = button.GetPathTo(left);
            }
        }

        /// <summary>How many laps have to go by the alternate route. The number picked is remembered, and shown cut to fit the laps.</summary>
        private static string AlternateText(int mode, int laps, int picked) => $"ALT LAPS   <  {(RaceSetup.MostAlternate(mode, laps) == 0 ? "NONE" : RaceSetup.FitAlternate(mode, laps, picked).ToString())}  >";

        private static int StepAlternate(int mode, int laps, int picked, int direction)
        {
            int most = RaceSetup.MostAlternate(mode, laps);
            return most == 0 ? picked : Round(RaceSetup.FitAlternate(mode, laps, picked) + direction, 1, most);
        }

        private static string TimeText(LightChoice light) => $"TIME   <  {light.TimeName}  >";
        private static string FogText(LightChoice light) => $"FOG   <  {light.FogName}  >";

        /// <summary>This player's own time of day and fog. The map behind the menu changes with them.</summary>
        private void AddLightRows(Control parent)
        {
            void Pick(LightChoice light)
            {
                light.Save();
                Game.Light = light;
            }

            AddChoice(parent, () => TimeText(LightChoice.Load()), d => Pick(LightChoice.Load().StepTime(d)));
            AddChoice(parent, () => FogText(LightChoice.Load()), d => Pick(LightChoice.Load().StepFog(d)));
        }

        private void AddCarRow(Control parent)
        {
            AddChoice(parent, () => $"YOUR CAR   <  {CarProfile.Current.Name.ToUpper()}  >", d =>
            {
                StepCar(d);
                if (Game.Net.On) Game.Net.SetCar(CarProfile.Current.Id);
            });
        }

        private static string ObstacleText(bool on) => $"OBSTACLES   <  {(on ? "ON" : "OFF")}  >   ·   snowmen on Icefall Pass";
        private static string CatchUpText(bool on) => $"CATCH-UP   <  {(on ? "ON" : "OFF")}  >   ·   AI racers stay near you";

        private void SaveLevel()
        {
            GameSettings.SaveNumber("race", "level", (int)_level);
            GameSettings.SaveNumber("race", "catch_up", _catchUp ? 1 : 0);
            GameSettings.SaveNumber("race", "obstacles", _obstacles ? 1 : 0);
        }

        // ---------------------------------------------------------------- showing

        /// <summary>Bring a race screen's words up to date.</summary>
        private void ShowRaceScreen()
        {
            if (Game?.Net == null)
            {
                return;
            }

            foreach (Choice choice in _choices) choice.Button.Text = choice.Text();
            NetSession net = Game.Net;
            if (Current == Screen.Lobby)
            {
                bool host = net.IsHost;
                _lobbyTitle.Text = host ? "YOUR RACE" : $"{net.HostName.ToUpper()}'S RACE";
                List<string> addresses = host ? GameFinder.MyAddresses() : new List<string>();
                string port = net.HostPort == NetSession.Port ? "" : $":{net.HostPort}";
                _lobbyAddress.Visible = host;
                _lobbyAddress.Text = "On the other PC, pick NETWORK RACE, then JOIN A RACE."
                    + (addresses.Count > 0 ? $"\nIf this race isn't in its list, type  {string.Join("  or  ", addresses.Take(2).Select(a => a + port))}" : "\nThis PC doesn't seem to be on a network.")
                    + $"\n{Allow}";
                _lobbyPlayers.Text = string.Join("\n", net.Players.Select((p, i) => $"{i + 1}   {p.Name}{(p.Id == net.MyId ? "   (you)" : "")}   ·   {CarPaint.Names[p.Paint].ToLower()} {CarProfile.Find(p.Car)?.Name}"));
                _lobbyRace.Visible = !host;
                _lobbyRace.Text = $"{Main.TrackName(net.Options.Mode)}   ·   {net.Options.Laps} lap{(net.Options.Laps == 1 ? "" : "s")}{AlternateInWords(net.Options)}   ·   {Computers(net)}{(net.Options.Light.InWords == "" ? "" : $"   ·   {net.Options.Light.InWords}")}";
                foreach (Button row in _hostRows) row.Visible = host;
                foreach (Button row in _aiRows) row.Visible = host && net.Options.Computers > 0;
                _startRace.Visible = host;
                bool enough = net.Players.Count + net.Options.Computers > 1;
                SetEnabled(_startRace, enough);
                _lobbyLeave.Text = host ? "CLOSE THIS RACE" : "LEAVE";
                if (!host) _lobbyNote.Text = net.RaceGoingOn ? "They're racing now. You'll be in the next one." : $"Waiting for {net.HostName} to start.";
                else if (net.Players.Count == 1 && _noticeUntil < Time.GetTicksMsec()) _lobbyNote.Text = "Waiting for someone to join.";
            }
            else if (Current == Screen.RacePause)
            {
                _racePauseRestart.Visible = !net.On;
                _racePauseLeave.Text = net.On && net.IsHost ? "END THE RACE FOR EVERYONE" : "LEAVE RACE";
                ((Label)_raceColumns[Screen.RacePause].GetChild(0)).Text = net.On ? "MENU  (the race goes on)" : "PAUSED";
            }
            else if (Current == Screen.Results)
            {
                ShowResults();
            }
        }

        private static string AlternateInWords(RaceOptions options)
        {
            int n = RaceSetup.FitAlternate(options.Mode, options.Laps, options.AlternateLaps);
            return n == 0 ? "" : $", {n} by the alternate route";
        }

        private static string Computers(NetSession net)
        {
            int n = Math.Min(net.Options.Computers, RaceSetup.MaxCars - net.Players.Count);
            return n == 0 ? "no AI racers" : $"{n} AI racer{(n == 1 ? "" : "s")}, {Levels[(int)net.Options.Level].ToLower()}";
        }

        private static void SetEnabled(Button button, bool on)
        {
            button.Disabled = !on;
            button.FocusMode = on ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
        }

        private void ShowResults()
        {
            Race race = Game.CurrentRace;
            if (race == null)
            {
                return;
            }

            NetSession net = Game.Net;
            Racer me = race.Player;
            _resultsTitle.Text = me is { Finished: true } ? (me.Place == 1 ? "YOU WIN!" : $"{Race.Ordinal(me.Place)} PLACE") : "RACE OVER";
            string rows = string.Join("|", race.Standings.Select(r => $"{r.Name}{r.Finished}{r.Left}"));
            if (rows != _tableShown)
            {
                _tableShown = rows;
                foreach (Node old in _table.GetChildren())
                {
                    _table.RemoveChild(old);
                    old.QueueFree();
                }

                foreach (string title in new[] { "", "", "TIME", "BEHIND", "BEST LAP" }) AddHeading(_table, title, 16, new Color(1, 1, 1, 0.55f));
                double first = race.Standings[0].Finished ? race.Standings[0].FinishTime : 0.0;
                foreach (Racer r in race.Standings)
                {
                    Color ink = r == me ? new Color(1.0f, 0.85f, 0.2f) : Colors.White;
                    AddHeading(_table, r.Left ? "-" : Race.Ordinal(r.Place), 24, ink);
                    AddHeading(_table, r.Name, 24, r == me ? ink : r.Color.Lerp(Colors.White, 0.35f));
                    AddHeading(_table, r.Left ? "left" : (r.Finished ? Main.FormatTime(r.FinishTime) : "racing"), 24, ink);
                    AddHeading(_table, r.Finished && r.Place > 1 ? $"+{r.FinishTime - first:0.000}" : "", 24, ink);
                    AddHeading(_table, r.Finished && r.BestLap > 0 ? Main.FormatTime(r.BestLap) : "", 24, ink);
                }
            }

            bool boss = !net.On || net.IsHost;
            string waiting = string.Join(" and ", race.Standings.Where(r => !r.Finished && !r.Left && !r.Entrant.Computer).Select(r => r.Name));
            _resultsNote.Text = !race.Over ? $"Waiting for {waiting} to finish." : (boss ? "" : $"Waiting for {net.HostName} to pick what's next.");
            _resultsNote.Visible = _resultsNote.Text.Length > 0;
            bool moved = _again.Visible != (boss && race.Over);
            _again.Visible = _resultsBack.Visible = boss && race.Over;
            _dontWait.Visible = net.On && net.IsHost && !race.Over;
            if (moved) CallDeferred(MethodName.FocusFirst);
        }

        /// <summary>Every frame, from _Process.</summary>
        private void RaceScreens()
        {
            Game.LoadTick();
            NetSession net = Game.Net;
            if (Current == Screen.Find)
            {
                ShowFound(net);
            }
            else if (Current == Screen.Results)
            {
                ShowResults();
            }
            else if (Current == Screen.Hidden || Current == Screen.Loading)
            {
                string waiting = net.WaitingFor;
                _loadingNote.Text = $"Loading {Game.LoadingName}";
                _loadingBar.Value = Game.LoadProgress;
                if (net.Now == NetSession.Phase.Loading && Current == Screen.Hidden)
                {
                    // Loaded here, but not everywhere yet.
                    Game.Waiting(waiting.Length > 0 ? $"Waiting for {waiting}" : "Waiting for the others");
                }
            }
        }

        private void ShowFound(NetSession net)
        {
            if (net.Now == NetSession.Phase.Lobby)
            {
                Show(Screen.Lobby); // we're in
                return;
            }

            _finder.Update();
            if (net.Now == NetSession.Phase.Joining)
            {
                _findNote.Text = "Connecting...";
                return;
            }

            List<FoundGame> games = _finder.Games.OrderBy(g => g.Host).ToList();
            if (_findProblem.Length > 0) _findNote.Text = _findProblem;
            else if (games.Count > 0) _findNote.Text = "Pick a race.";
            else if (Time.GetTicksMsec() - _lookingSince < 5000) _findNote.Text = "Looking on your network...";
            else _findNote.Text = $"No race found yet. On the other PC, pick HOST A RACE. {Allow} Both PCs need to be on the same network.";

            string shown = string.Join("|", games);
            if (shown == _foundShown)
            {
                return;
            }

            _foundShown = shown;
            bool had = _found.GetChildren().Any(c => ((Control)c).HasFocus());
            foreach (Node old in _found.GetChildren())
            {
                _found.RemoveChild(old);
                old.QueueFree();
            }

            foreach (FoundGame game in games)
            {
                bool same = game.Build == BuildInfo.Number;
                string about = !same ? $"Has build {NetPacket.CleanName(game.Build, "?").ToLower()}, this PC has {BuildInfo.Number}. Both need the same one."
                    : $"{game.Track}   ·   {(game.Players == 1 ? "1 player" : $"{game.Players} players")}{(game.Racing ? "   ·   racing now" : "")}   ·   {game.Address}";
                AddButton(_found, $"{game.Host.ToUpper()}'S RACE", about, same ? () => JoinAt(game.Address, game.Port) : null);
            }

            if (games.Count > 0 && (had || !_addressBox.HasFocus()) && _found.GetChildren().OfType<Button>().FirstOrDefault(b => !b.Disabled) is { } first)
            {
                first.GrabFocus();
            }
        }

        // ---------------------------------------------------------------- doing

        private string _findProblem = "";
        private ulong _noticeUntil;

        private void SaveMe()
        {
            GameSettings.SaveText("player", "name", NetPacket.CleanName(_myName));
            GameSettings.SaveNumber("player", "paint", _myPaint);
        }

        private void Host()
        {
            SaveMe();
            Game.Net.Options.Level = _level;
            Game.Net.Options.CatchUp = _catchUp;
            Game.Net.Options.Obstacles = _obstacles;
            Game.Net.Options.Light = LightChoice.Load();
            _networkNote.Text = Game.Net.Host(_myName, _myPaint, CarProfile.Current.Id);
            if (Game.Net.On)
            {
                _lobbyNote.Text = "";
                Show(Screen.Lobby);
            }
        }

        private void JoinTyped()
        {
            GameSettings.SaveText("player", "address", _addressBox.Text.Trim());
            JoinAt(_addressBox.Text, NetSession.Port);
        }

        private void JoinAt(string address, int port)
        {
            if (Game.Net.On)
            {
                return; // already trying
            }

            SaveMe();
            _lobbyNote.Text = "";
            _findProblem = Game.Net.Join(address, _myName, _myPaint, CarProfile.Current.Id, port);
        }

        private void LeaveNetwork()
        {
            Game.Net.Leave();
            Show(Screen.Network);
        }

        private void LeaveRace()
        {
            if (Game.Net.On && Game.Net.IsHost)
            {
                Game.Net.ToLobby();
                return;
            }

            bool net = Game.Net.On;
            Game.Net.Leave();
            Game.EndRace();
            Show(net ? Screen.Network : Screen.Race);
        }

        /// <summary>The network session closed. why is "" when this player left.</summary>
        public void NetEnded(string why)
        {
            if (why.Length == 0)
            {
                return; // whoever left shows the next screen
            }

            _findProblem = "";
            _networkNote.Text = "";
            if (Current == Screen.Find)
            {
                _findProblem = why;
                _foundShown = "";
                return;
            }

            _networkNote.Text = why;
            Show(Screen.Network);
        }

        /// <summary>Something happened to someone in the lobby.</summary>
        public void NetNotice(string what)
        {
            _lobbyNote.Text = what;
            _noticeUntil = Time.GetTicksMsec() + 8000;
        }

        /// <summary>A race screen is being opened.</summary>
        private void OpenRaceScreen(Screen screen)
        {
            if (screen == Screen.Find && Current != Screen.Find)
            {
                _finder.Look();
                _lookingSince = Time.GetTicksMsec();
                _findProblem = "";
                _foundShown = "?";
            }
            else if (screen != Screen.Find)
            {
                _finder.Stop();
            }

            _openedAt = Time.GetTicksMsec();
            _picked = false;
            if (screen == Screen.Results)
            {
                _tableShown = "";
                _sureToLeave = false;
                _resultsLeave.Text = "MAIN MENU";
            }
        }

        /// <summary>
        /// The results and the lobby can open while someone is still leaning on the boost button,
        /// which is also the button that picks things. True for a press that comes too soon to be meant.
        /// </summary>
        private bool TooSoon(InputEvent e)
        {
            if (Current is not (Screen.Results or Screen.Lobby) || !e.IsActionPressed("ui_accept", true))
            {
                return false;
            }

            // Over the line many people are still tapping the boost button, and the first row here is RACE AGAIN:
            // the taps don't count until there has been a short pause in them.
            ulong now = Time.GetTicksMsec(), since = now - _lastAccept;
            _lastAccept = now;
            bool soon = now - _openedAt < 1000 || (Current == Screen.Results && since < 700 && !_picked);
            _picked |= !soon;
            return soon;
        }

        private ulong _lastAccept;
        private bool _picked; // a press has counted since this screen opened, so later ones may follow quickly

        /// <summary>Left and right on a choice row. True if it was one.</summary>
        private bool StepChoice(InputEvent e)
        {
            int direction = e.IsActionPressed("ui_left", true) ? -1 : (e.IsActionPressed("ui_right", true) ? 1 : 0);
            Choice choice = direction == 0 ? null : _choices.FirstOrDefault(c => c.Button.HasFocus());
            if (choice == null)
            {
                return false;
            }

            choice.Step(direction);
            ShowRaceScreen();
            GameAudio.MenuMove();
            return true;
        }

        /// <summary>Esc or B on a race screen.</summary>
        private void RaceBack()
        {
            switch (Current)
            {
                case Screen.Race: case Screen.Network: Show(Screen.Title); break;
                case Screen.Find: Game.Net.Leave(); Show(Screen.Network); break;
                case Screen.Lobby: _lobbyLeave.GrabFocus(); break; // one more press to mean it
                case Screen.RacePause: Resume(); break;
            }
        }
    }
}
