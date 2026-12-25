using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HoverRacer
{
    /// <summary>
    /// Looks round the map with a free camera and points at things for an AI: drag a box or click, copy, and
    /// paste the words into the chat with a suggestion after them. It changes nothing, and it opens only from
    /// the main menu and the pause menu, over the frozen game.
    /// </summary>
    public partial class MapViewer : CanvasLayer
    {
        private const float Reach = 2500.0f;  // metres it can see to pick
        private const int Grid = 32;          // lines of sight across a box, each way
        private const float ClickSlop = 6.0f; // pixels: a shorter drag is a click
        private static readonly Color Lit = new Color(0.2f, 0.95f, 1.0f);

        public Main Game { get; set; }
        /// <summary>Called when the player leaves the viewer.</summary>
        public Action Closed { get; set; }
        /// <summary>Called with the number of another map to look at.</summary>
        public Action<int> Another { get; set; }
        public MapArea Area { get; private set; }
        public Camera3D Eye { get; private set; }

        private Control _screen;
        private Label _title, _words, _hint;
        private Panel _box;
        private Camera3D _before;
        private MapItems _items;
        private Node _world;
        private Node3D _marks;
        private float _yaw, _pitch, _speed = 60.0f, _wide = 400.0f, _top = 300.0f, _said;
        private bool _above, _pad, _padBox;
        private Vector2 _dragFrom, _dragTo;
        private bool _dragging, _looking;
        private int _settle;   // physics steps to let run so a newly built map can be felt for
        private bool _shooting;

        public override void _Ready()
        {
            Layer = 9;
            ProcessMode = ProcessModeEnum.Always;
            Eye = new Camera3D { Far = 6000.0f, Near = 0.2f, Fov = 65.0f, PhysicsInterpolationMode = Node.PhysicsInterpolationModeEnum.Off };
            AddChild(Eye);
            _marks = new Node3D { PhysicsInterpolationMode = Node.PhysicsInterpolationModeEnum.Off };
            AddChild(_marks);
            BuildScreen();

            _before = GetViewport().GetCamera3D();
            Transform3D at = _before?.GlobalTransform ?? new Transform3D(Basis.Identity, new Vector3(0, 30, 0));
            Vector3 ahead = -at.Basis.Z;
            _yaw = Mathf.Atan2(-ahead.X, -ahead.Z);
            _pitch = Mathf.Asin(Mathf.Clamp(ahead.Y, -1.0f, 1.0f)) - 0.25f;
            Eye.Position = at.Origin + Vector3.Up * 6.0f;
            Eye.Current = true;
            Turn();
            Fresh();
            Say("");
        }

        public override void _ExitTree()
        {
            if (IsInstanceValid(_before)) _before.Current = true;
        }

        private void Turn() => Eye.Rotation = _above ? new Vector3(-Mathf.Pi / 2.0f, 0.0f, 0.0f) : new Vector3(_pitch, _yaw, 0.0f);

        // ---- The map -----------------------------------------------------

        /// <summary>Lists the map again: at the start, and after its track file was saved.</summary>
        private void Fresh()
        {
            _world = Game.World;
            _items = new MapItems(_world);
            _top = _items.All.Where(i => !i.Merged).Select(i => i.Box.End.Y).DefaultIfEmpty(200.0f).Max() + 30.0f;
            _title.Text = (Game.CurrentTrack?.Name ?? "Test space").ToUpper() + "   ·   MAP VIEWER";
            Pick(null);
            _settle = 4;
            GetTree().Paused = false; // the car is held on its line, and nothing else moves in so short a time
        }

        public override void _PhysicsProcess(double delta)
        {
            if (_settle > 0 && --_settle == 0) GetTree().Paused = true;
        }

        // ---- Looking round -----------------------------------------------

        public override void _Process(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.1f);
            if (_settle == 0 && !_shooting)
            {
                string news = Game.WatchTrackFile(delta);
                if (news != "") Say(news);
                if (Game.World != _world) Fresh();
            }

            float Held(Key a, Key b) => (Input.IsPhysicalKeyPressed(b) ? 1.0f : 0.0f) - (Input.IsPhysicalKeyPressed(a) ? 1.0f : 0.0f);
            float Stick(JoyAxis axis) { float v = Input.GetJoyAxis(0, axis); return Mathf.Abs(v) < 0.18f ? 0.0f : v; }
            bool ctrl = Input.IsPhysicalKeyPressed(Key.Ctrl);
            Vector3 go = ctrl ? Vector3.Zero : new Vector3(Held(Key.A, Key.D) + Held(Key.Left, Key.Right), Held(Key.Q, Key.E), Held(Key.W, Key.S) + Held(Key.Up, Key.Down));
            if (Input.IsPhysicalKeyPressed(Key.Shift)) go *= 4.0f;
            var look = new Vector2(Stick(JoyAxis.RightX), Stick(JoyAxis.RightY));
            go += new Vector3(Stick(JoyAxis.LeftX), Stick(JoyAxis.TriggerRight) - Stick(JoyAxis.TriggerLeft), Stick(JoyAxis.LeftY));
            Vector2 view = GetViewport().GetVisibleRect().Size;
            if (_padBox)
            {
                // With A held, the right stick pulls the box out from the middle of the view.
                _dragTo = (_dragTo + look * 700.0f * dt).Clamp(Vector2.Zero, view);
                look = Vector2.Zero;
            }

            if (_above)
            {
                _wide = Mathf.Clamp(_wide * Mathf.Exp((go.Y + look.Y) * 1.2f * dt), 20.0f, 5000.0f);
                Eye.Size = _wide;
                Eye.Position += new Vector3(go.X, 0.0f, go.Z) * _wide * 0.7f * dt;
            }
            else
            {
                _yaw -= look.X * 1.9f * dt;
                _pitch = Mathf.Clamp(_pitch - look.Y * 1.5f * dt, -1.55f, 1.55f);
                Eye.Position += (Eye.Basis * new Vector3(go.X, 0.0f, go.Z) + Vector3.Up * go.Y) * _speed * dt;
            }

            Turn();
            _box.Visible = _dragging || _padBox;
            Rect2 r = Dragged();
            _box.Position = r.Position;
            _box.Size = r.Size;
            _said -= dt;
            _hint.Text = _said > 0.0f ? _hint.Text : (_pad
                ? "Left stick: move   ·   Right stick: look   ·   Triggers: down, up   ·   LB, RB: slower, faster   ·   A: pick what's in the middle, or hold it and pull a box with the right stick\nX: copy   ·   Y: picture   ·   Back button: from above   ·   D-pad left, right: another map   ·   B: leave"
                : "Drag a box, or click one thing   ·   Right mouse button: look round   ·   W A S D, Q, E: move   ·   Shift: faster   ·   Wheel: nearer, further\nC: copy   ·   F9: picture   ·   T: from above   ·   Page up, page down: another map   ·   Esc: leave");
        }

        private Rect2 Dragged() => new Rect2(_dragFrom, Vector2.Zero).Expand(_dragTo);

        public override void _UnhandledInput(InputEvent e)
        {
            if (_settle > 0 || _shooting) return;
            if (e is InputEventJoypadButton || (e is InputEventJoypadMotion m && Mathf.Abs(m.AxisValue) > 0.4f)) _pad = true;
            else if (e is InputEventKey or InputEventMouseButton) _pad = false;
            Vector2 middle = GetViewport().GetVisibleRect().Size * 0.5f;
            switch (e)
            {
                case InputEventMouseButton { ButtonIndex: MouseButton.Left } b:
                    if (b.Pressed) (_dragging, _dragFrom, _dragTo) = (true, b.Position, b.Position);
                    else if (_dragging) { _dragging = false; _dragTo = b.Position; Choose(); }
                    break;
                case InputEventMouseButton { ButtonIndex: MouseButton.Right } b:
                    _looking = b.Pressed && !_above;
                    Input.MouseMode = _looking ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
                    break;
                case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } b:
                    float by = b.ButtonIndex == MouseButton.WheelUp ? 1.0f : -1.0f;
                    if (_above) _wide = Mathf.Clamp(_wide * (1.0f - 0.12f * by), 20.0f, 5000.0f);
                    else Eye.Position += Eye.ProjectRayNormal(b.Position) * by * Mathf.Clamp(_speed * 0.25f, 4.0f, 60.0f);
                    break;
                case InputEventMouseMotion move:
                    if (_dragging) _dragTo = move.Position;
                    if (_looking) { _yaw -= move.Relative.X * 0.0035f; _pitch = Mathf.Clamp(_pitch - move.Relative.Y * 0.0035f, -1.55f, 1.55f); }
                    break;
                case InputEventKey { Pressed: true, Echo: false } k:
                    switch (k.PhysicalKeycode)
                    {
                        case Key.C: Copy(); break;
                        case Key.F9: Shoot(); break;
                        case Key.T: Above(); break;
                        case Key.Pageup: Step(-1); break;
                        case Key.Pagedown: Step(1); break;
                        case Key.Escape: Closed?.Invoke(); break;
                        default: return;
                    }
                    break;
                case InputEventJoypadButton { ButtonIndex: JoyButton.A } b:
                    if (b.Pressed) (_padBox, _dragFrom, _dragTo) = (true, middle, middle);
                    else if (_padBox) { _padBox = false; Choose(); }
                    break;
                case InputEventJoypadButton { Pressed: true } b:
                    switch (b.ButtonIndex)
                    {
                        case JoyButton.X: Copy(); break;
                        case JoyButton.Y: Shoot(); break;
                        case JoyButton.Back: Above(); break;
                        case JoyButton.LeftShoulder: Pace(0.6f); break;
                        case JoyButton.RightShoulder: Pace(1.7f); break;
                        case JoyButton.DpadLeft: Step(-1); break;
                        case JoyButton.DpadRight: Step(1); break;
                        case JoyButton.B or JoyButton.Start: Closed?.Invoke(); break;
                        default: return;
                    }
                    break;
                default: return;
            }

            if (IsInsideTree()) GetViewport().SetInputAsHandled();
        }

        private void Pace(float by)
        {
            _speed = Mathf.Clamp(_speed * by, 8.0f, 600.0f);
            Say($"Moving at {_speed:0} m a second");
        }

        /// <summary>Between the free view and the one from straight above, north up, over the same place.</summary>
        public void Above()
        {
            Vector3 ahead = -Eye.Basis.Z;
            _above = !_above;
            if (_above)
            {
                // Over what was in the middle of the view, as wide as that was far.
                Vector3 seen = Feel(Eye.Position, ahead, out Vector3 hit) ? hit : Eye.Position + ahead * 100.0f;
                _wide = Mathf.Clamp(seen.DistanceTo(Eye.Position) * 1.5f, 80.0f, 1500.0f);
                Eye.Projection = Camera3D.ProjectionType.Orthogonal;
                Eye.Size = _wide;
                Eye.Position = new Vector3(seen.X, _top, seen.Z);
                Eye.Environment = Clear();
            }
            else
            {
                Vector3 seen = Feel(Eye.Position, Vector3.Down, out Vector3 hit) ? hit : new Vector3(Eye.Position.X, 0.0f, Eye.Position.Z);
                Eye.Projection = Camera3D.ProjectionType.Perspective;
                Eye.Environment = null;
                _pitch = -0.7f;
                Turn();
                Eye.Position = seen + Eye.Basis.Z * Mathf.Clamp(_wide * 0.7f, 30.0f, 600.0f);
            }

            Turn();
        }

        /// <summary>The map's own light without its fog, which would hide everything from so high up.</summary>
        private Godot.Environment Clear()
        {
            var clear = (Godot.Environment)Eye.GetWorld3D().Environment?.Duplicate();
            if (clear != null) clear.FogEnabled = clear.VolumetricFogEnabled = false;
            return clear;
        }

        /// <summary>Puts the free camera somewhere, looking at a point.</summary>
        public void LookFrom(Vector3 from, Vector3 at)
        {
            if (_above) Above();
            Vector3 ahead = (at - from).Normalized();
            (_yaw, _pitch, Eye.Position) = (Mathf.Atan2(-ahead.X, -ahead.Z), Mathf.Asin(ahead.Y), from);
            Turn();
        }

        private void Step(int direction)
        {
            var maps = new List<int>(Main.RaceTracks);
            if (TrackFiles.Asked != "") maps.Add(Main.FileMode);
            int now = maps.IndexOf(Game.CurrentMode);
            Another?.Invoke(maps[now < 0 ? 0 : Mathf.PosMod(now + direction, maps.Count)]);
        }

        // ---- Picking -----------------------------------------------------

        /// <summary>The first piece of road, ground or wall along a line of sight.</summary>
        private bool Feel(Vector3 from, Vector3 along, out Vector3 hit)
        {
            var ray = PhysicsRayQueryParameters3D.Create(from, from + along * Reach, TrackBuilder.RoadLayer | TrackBuilder.WallLayer);
            var met = Eye.GetWorld3D().DirectSpaceState.IntersectRay(ray);
            hit = met.Count > 0 ? met["position"].AsVector3() : Vector3.Zero;
            return met.Count > 0;
        }

        private void Choose()
        {
            Rect2 r = Dragged();
            Pick(r.Size.X < ClickSlop && r.Size.Y < ClickSlop ? At(r.Position) : Inside(r));
        }

        /// <summary>The one thing at a point of the screen, or the spot of ground there.</summary>
        public MapArea At(Vector2 point)
        {
            var area = new MapArea { Single = true };
            Vector3 from = Eye.ProjectRayOrigin(point), along = Eye.ProjectRayNormal(point);
            bool ground = Feel(from, along, out Vector3 hit);
            float far = ground ? hit.DistanceTo(from) : Reach;
            MapItem item = _items.Hit(from, along, far + 1.0f, out float distance);
            if (item != null)
            {
                area.Items.Add(item);
                if (!item.Merged) return area;
                hit = from + along * distance;
            }
            else if (!ground) return area;

            // A spot 6 m across.
            for (int x = -3; x <= 3; x++)
            {
                for (int z = -3; z <= 3; z++)
                {
                    if (x * x + z * z <= 9 && Feel(hit + new Vector3(x, 3.0f, z), Vector3.Down, out Vector3 spot) && Mathf.Abs(spot.Y - hit.Y) < 3.0f) area.Spots.Add(spot);
                }
            }

            if (area.Spots.Count == 0) area.Spots.Add(hit);
            return area;
        }

        /// <summary>All that is seen inside a box on the screen. What stands behind something large is left out, except from above.</summary>
        public MapArea Inside(Rect2 box)
        {
            var area = new MapArea();
            var spots = new Vector3?[Grid + 1, Grid + 1];
            var far = new float[Grid + 1, Grid + 1];
            var known = new List<float>();
            for (int x = 0; x <= Grid; x++)
            {
                for (int y = 0; y <= Grid; y++)
                {
                    Vector2 p = box.Position + box.Size * new Vector2(x, y) / Grid;
                    Vector3 from = Eye.ProjectRayOrigin(p), along = Eye.ProjectRayNormal(p);
                    far[x, y] = float.MaxValue;
                    if (!Feel(from, along, out Vector3 hit)) continue;
                    spots[x, y] = hit;
                    known.Add(far[x, y] = hit.DistanceTo(from));
                }
            }

            // Land seen far past the rest, over the top of a wall or a hill, wasn't meant.
            known.Sort();
            float most = known.Count > 0 ? known[known.Count / 2] * 2.5f + 30.0f : 500.0f;
            for (int x = 0; x <= Grid; x++)
            {
                for (int y = 0; y <= Grid; y++)
                {
                    if (far[x, y] > most) (spots[x, y], far[x, y]) = (null, most);
                    if (spots[x, y] is Vector3 s) area.Spots.Add(s);
                }
            }

            bool OnScreen(Vector3 p, out Vector2 at)
            {
                at = Vector2.Zero;
                if (Eye.IsPositionBehind(p)) return false;
                at = Eye.UnprojectPosition(p);
                return box.HasPoint(at);
            }

            float Depth(Vector3 p) => _above ? 0.0f : p.DistanceTo(Eye.Position);
            float Seen(Vector2 at) => far[Mathf.Clamp(Mathf.RoundToInt((at.X - box.Position.X) / box.Size.X * Grid), 0, Grid), Mathf.Clamp(Mathf.RoundToInt((at.Y - box.Position.Y) / box.Size.Y * Grid), 0, Grid)];

            var found = new List<(MapItem item, Vector2 at, float depth)>();
            foreach (MapItem item in _items.All)
            {
                if (item.Merged) continue;
                Vector2 at = Vector2.Zero;
                foreach (Vector3 p in new[] { item.Middle, item.Foot + Vector3.Up * 0.3f })
                {
                    if (!OnScreen(p, out at)) continue;
                    float depth = Depth(p), size = item.Box.Size.Length() * 0.5f;
                    if (_above || depth <= Seen(at) + size + 2.0f) { found.Add((item, at, depth)); break; }
                }
            }

            // Buildings without anything solid in them hide what's behind them too.
            var large = _above ? new List<MapItem>() : found.Where(f => f.item.Box.Size.X > 7.0f && f.item.Box.Size.Y > 7.0f && f.item.Box.Size.Z > 7.0f).OrderBy(f => f.depth).Take(60).Select(f => f.item).ToList();
            foreach ((MapItem item, Vector2 at, float depth) in found)
            {
                Vector3 along = Eye.ProjectRayNormal(at);
                bool hidden = !item.Fine && large.Any(b => b != item && MapItems.Enters(b.Box.Grow(-1.0f), Eye.Position, along) < depth - item.Box.Size.Length() * 0.5f - 2.0f);
                if (!hidden) area.Items.Add(item);
            }

            foreach (MapItem item in _items.All.Where(i => i.Merged))
            {
                if (MapItemsMeet(item, OnScreen, p => _above || Depth(p) <= Seen(Eye.UnprojectPosition(p)) + 3.0f)) area.Items.Add(item);
            }

            BuildPatch(spots, far);
            return area;
        }

        private delegate bool Sees(Vector3 p, out Vector2 at);

        private bool MapItemsMeet(MapItem item, Sees sees, Func<Vector3, bool> near)
        {
            foreach (Vector3 p in _items.Pieces(item)) if (sees(p, out _) && near(p)) return true;
            return false;
        }

        // ---- Lighting it up ----------------------------------------------

        private Mesh _patch;

        /// <summary>A sheet of light over the ground and road seen inside the box.</summary>
        private void BuildPatch(Vector3?[,] spots, float[,] far)
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            bool any = false;
            for (int x = 0; x < Grid; x++)
            {
                for (int y = 0; y < Grid; y++)
                {
                    if (spots[x, y] is not Vector3 a || spots[x + 1, y] is not Vector3 b || spots[x + 1, y + 1] is not Vector3 c || spots[x, y + 1] is not Vector3 d) continue;
                    float low = Mathf.Min(Mathf.Min(far[x, y], far[x + 1, y]), Mathf.Min(far[x + 1, y + 1], far[x, y + 1])), high = Mathf.Max(Mathf.Max(far[x, y], far[x + 1, y]), Mathf.Max(far[x + 1, y + 1], far[x, y + 1]));
                    if (high > low * 1.35f + 3.0f) continue; // not one surface: over an edge
                    foreach (Vector3 p in new[] { a, b, c, a, c, d }) st.AddVertex(p + (Eye.Position - p).Normalized() * 0.25f);
                    any = true;
                }
            }

            _patch = any ? st.Commit() : null;
        }

        private static StandardMaterial3D Glow(float strength, bool through) => new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(Lit, strength), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableFog = true, NoDepthTest = through,
        };

        /// <summary>Makes this the picked area, lights it up and shows its words. Null for none.</summary>
        public void Pick(MapArea area)
        {
            foreach (Node old in _marks.GetChildren()) old.QueueFree();
            Mesh patch = area == null || area.Single ? null : _patch;
            _patch = null;
            Area = area == null || area.Empty ? null : area;
            void Show(Mesh mesh, Transform3D at, Material look) => _marks.AddChild(new MeshInstance3D { Mesh = mesh, Transform = at, MaterialOverride = look, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            if (Area != null)
            {
                StandardMaterial3D thing = Glow(0.42f, false), ground = Glow(0.30f, false);
                thing.Grow = true;
                thing.GrowAmount = 0.06f;
                if (patch != null) Show(patch, Transform3D.Identity, ground);
                if (area.Single && area.Spots.Count > 0) Show(new CylinderMesh { TopRadius = 3.0f, BottomRadius = 3.0f, Height = 0.8f }, new Transform3D(Basis.Identity, area.Spots[area.Spots.Count / 2]), ground);
                foreach (MapItem item in area.Items.Where(i => !i.Merged).OrderBy(i => i.Fine ? 1 : 0).Take(500))
                {
                    if (item.Mesh != null) Show(item.Mesh, item.At, thing);
                    else Show(new SphereMesh { Radius = 0.8f, Height = 1.6f }, item.At, thing);
                }
            }

            ShowWords();
            if (area != null && Area == null) Say("Nothing there");
        }

        private void ShowWords() => _words.Text = Area == null ? "Nothing picked yet." : Text();

        /// <summary>What Copy puts on the clipboard.</summary>
        public string Text() => Area?.Words(Game.CurrentTrack, Game.CurrentMode, Eye.Position, -Eye.Basis.Z) ?? "";

        public void Copy()
        {
            if (Area == null) { Say("Pick something first: drag a box, or click one thing"); return; }
            DisplayServer.ClipboardSet(Text());
            Say("Copied. Paste it into the chat and write what you'd like after \"Suggestion:\"");
        }

        /// <summary>Saves the view, with the area lit up and no buttons, beside the F9 marks.</summary>
        public async void Shoot()
        {
            if (_shooting) return;
            _shooting = true;
            _screen.Visible = false;
            for (int k = 0; k < 2; k++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            Image picture = GetViewport().GetTexture().GetImage();
            _screen.Visible = true;
            _shooting = false;
            string name = $"view-{DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}-build{BuildInfo.Number.Split('+')[0]}-{(Game.CurrentTrack?.Name ?? "TestSpace").Replace(" ", "")}.png";
            DirAccess.MakeDirRecursiveAbsolute(SpotMarker.FolderPath);
            if (picture == null || picture.SavePng(SpotMarker.FolderPath + "/" + name) != Error.Ok) { Say("Couldn't save the picture"); return; }
            if (Area != null) Area.Picture = name;
            ShowWords();
            Say($"Saved {name} in the marks folder{(Area != null ? ". Copy names it too" : "")}");
        }

        // ---- The screen --------------------------------------------------

        private void Say(string what)
        {
            _said = what == "" ? 0.0f : 5.0f;
            if (what != "") _hint.Text = what;
        }

        private void BuildScreen()
        {
            _screen = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            _screen.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(_screen);
            var dark = new StyleBoxFlat { BgColor = new Color(0.02f, 0.03f, 0.07f, 0.82f), ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 8, ContentMarginBottom = 8 };
            dark.SetCornerRadiusAll(4);

            _box = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
            var edge = new StyleBoxFlat { BgColor = new Color(Lit, 0.12f), BorderColor = Lit };
            edge.SetBorderWidthAll(2);
            _box.AddThemeStyleboxOverride("panel", edge);
            _screen.AddChild(_box);
            // The middle of the view, for picking with a controller.
            var cross = new Label { Text = "+", LabelSettings = new LabelSettings { FontSize = 28, FontColor = new Color(1, 1, 1, 0.7f) }, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            cross.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            _screen.AddChild(cross);

            var bar = new PanelContainer { Position = new Vector2(16.0f, 12.0f) };
            bar.AddThemeStyleboxOverride("panel", dark);
            _screen.AddChild(bar);
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 10);
            bar.AddChild(row);
            _title = new Label { LabelSettings = new LabelSettings { FontSize = 20, FontColor = Lit } };
            row.AddChild(_title);
            void Add(string text, Action does)
            {
                // Never takes the focus, so the keys keep moving the camera.
                var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
                button.AddThemeFontSizeOverride("font_size", 18);
                button.Pressed += does;
                row.AddChild(button);
            }

            Add("<", () => Step(-1));
            Add(">", () => Step(1));
            Add("FROM ABOVE", Above);
            Add("COPY", Copy);
            Add("SAVE PICTURE", Shoot);
            Add("LEAVE", () => Closed?.Invoke());

            var side = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            side.AddThemeStyleboxOverride("panel", dark);
            side.SetAnchorsPreset(Control.LayoutPreset.TopRight);
            side.GrowHorizontal = Control.GrowDirection.Begin;
            side.OffsetLeft = side.OffsetRight = -16.0f;
            side.OffsetTop = 72.0f;
            _screen.AddChild(side);
            _words = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(470.0f, 0.0f), LabelSettings = new LabelSettings { FontSize = 14, FontColor = new Color(0.9f, 0.95f, 1.0f) }, MouseFilter = Control.MouseFilterEnum.Ignore };
            side.AddChild(_words);

            var foot = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            foot.AddThemeStyleboxOverride("panel", dark);
            foot.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
            foot.GrowVertical = Control.GrowDirection.Begin;
            foot.OffsetLeft = 16.0f;
            foot.OffsetTop = foot.OffsetBottom = -12.0f;
            _screen.AddChild(foot);
            _hint = new Label { LabelSettings = new LabelSettings { FontSize = 15 }, MouseFilter = Control.MouseFilterEnum.Ignore };
            foot.AddChild(_hint);
        }
    }
}
