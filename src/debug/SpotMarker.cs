using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Godot;

namespace HoverRacer
{
    /// <summary>
    /// "Mark this spot": one press (F9, or the right stick pressed in) saves a screenshot,
    /// one line of data and the last 8 seconds of driving into one small zip in the marks
    /// folder, for the player to drop into the chat. Nothing is sent anywhere by the game.
    /// </summary>
    public partial class SpotMarker : Node
    {
        public const string Folder = "user://marks";
        private const double TrailSeconds = 8.0;
        private const int TrailEvery = 2; // physics ticks between samples (120 Hz -> 60 a second)

        public HoverCraft Craft { get; set; }
        public Hud Hud { get; set; }
        /// <summary>What Main is running now: track (null in the test space), lap timer, mode.</summary>
        public Func<(TrackPath track, LapTimer timer, int mode)> Context { get; set; }

        private struct Sample
        {
            public double T;
            public Vector3 P, V;
            public float Throttle, Brake, Steer, Slip;
            public bool Drift;
            public int Rays;
            public string Contacts;
        }

        private readonly Queue<Sample> _trail = new Queue<Sample>();
        private double _clock;
        private int _tick;
        private bool _controller;
        private int _count;

        public static string FolderPath => ProjectSettings.GlobalizePath(Folder);

        public static int CountMarks()
        {
            using var dir = DirAccess.Open(Folder);
            if (dir == null) return 0;
            int n = 0;
            foreach (string f in dir.GetFiles()) if (f.EndsWith(".zip")) n++;
            return n;
        }

        /// <summary>Open the marks folder in Explorer (or the system's file browser).</summary>
        public static void OpenFolder()
        {
            DirAccess.MakeDirRecursiveAbsolute(FolderPath);
            OS.ShellOpen(FolderPath);
        }

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Pausable; // records while driving; the press only counts while driving
        }

        public override void _Input(InputEvent e)
        {
            if (e is InputEventJoypadButton || (e is InputEventJoypadMotion m && Mathf.Abs(m.AxisValue) > 0.3f)) _controller = true;
            else if (e is InputEventKey || e is InputEventMouseButton) _controller = false;
            if (e.IsActionPressed(InputSetup.MarkSpot) && !GetTree().Paused)
            {
                Mark();
                GetViewport().SetInputAsHandled();
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            _clock += delta;
            if (Craft == null || ++_tick % TrailEvery != 0) return;
            _trail.Enqueue(new Sample
            {
                T = _clock,
                P = Craft.GlobalPosition,
                V = Craft.LinearVelocity,
                Throttle = Input.GetActionStrength(InputSetup.Throttle),
                Brake = Input.GetActionStrength(InputSetup.Brake),
                Steer = Input.GetActionStrength(InputSetup.SteerRight) - Input.GetActionStrength(InputSetup.SteerLeft),
                Slip = Craft.SlipAngleDeg,
                Drift = Craft.IsDrifting,
                Rays = Craft.GroundedRays,
                Contacts = ContactText(),
            });
            while (_trail.Count > 0 && _clock - _trail.Peek().T > TrailSeconds) _trail.Dequeue();
        }

        /// <summary>Each thing the hull is touching: wall or road, and the push's direction.</summary>
        private string ContactText()
        {
            PhysicsDirectBodyState3D state = PhysicsServer3D.BodyGetDirectState(Craft.GetRid());
            if (state == null || state.GetContactCount() == 0) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < state.GetContactCount(); i++)
            {
                GodotObject other = state.GetContactColliderObject(i);
                string what = other is CollisionObject3D co ? ((co.CollisionLayer & TrackBuilder.WallLayer) != 0 ? "wall" : "road") : "?";
                Vector3 n = state.GetContactLocalNormal(i);
                sb.Append(CultureInfo.InvariantCulture, $"{what}({n.X:0.00},{n.Y:0.00},{n.Z:0.00}) ");
            }

            return sb.ToString().Trim();
        }

        /// <summary>Where the car is: the road it's on, the nearest sample and how far along the lap.</summary>
        public struct Spot
        {
            public string Track, Route;
            public TrackPath Road;
            public int Sample;
            public float Distance, Heading;
            public Vector3 Position;
            public bool WrongWay;
        }

        /// <summary>The spot as a mark saves it and the HUD shows it.</summary>
        public Spot Where()
        {
            (TrackPath track, LapTimer timer, int mode) = Context();
            var spot = new Spot { Track = track?.Name ?? "Test space", Route = "", Road = track, Sample = -1, Position = Craft.GlobalPosition };
            Vector3 nose = -Craft.GlobalTransform.Basis.Z;
            spot.Heading = Mathf.RadToDeg(Mathf.Atan2(nose.X, nose.Z)); // same as the marks have always saved
            if (track == null) return spot;
            TrackPath road = timer != null && timer.OnAlternateRoute && track.Branch != null ? track.Branch : track;
            float best = float.MaxValue;
            for (int i = 0; i < road.Count; i++)
            {
                float d = road.Points[i].DistanceSquaredTo(spot.Position);
                if (d < best) { best = d; spot.Sample = i; }
            }

            spot.Road = road;
            spot.Route = road == track ? "main" : "alternate";
            spot.Distance = spot.Sample * TrackPath.Step;
            spot.WrongWay = timer != null && timer.WrongWay;
            return spot;
        }

        /// <summary>One line for the HUD, so a screenshot says where it was taken.</summary>
        public static string Describe(Spot s)
        {
            var c = CultureInfo.InvariantCulture;
            string along = s.Sample < 0 ? "" : string.Format(c, "   {0} route {1:0} m", s.Route, s.Distance);
            return string.Format(c, "{0}   build {1}{2}   x {3:0.0}  y {4:0.0}  z {5:0.0}   heading {6:0}°{7}",
                s.Track, BuildInfo.Number, along, s.Position.X, s.Position.Y, s.Position.Z, (s.Heading + 360.0f) % 360.0f, s.WrongWay ? "   WRONG WAY" : "");
        }

        private double _whereTimer;

        public override void _Process(double delta)
        {
            _whereTimer -= delta;
            if (Craft == null || Hud == null || Context == null || _whereTimer > 0.0) return;
            _whereTimer = 0.1; // ten times a second is plenty to read
            Hud.ShowWhere(Describe(Where()));
        }

        private void Mark()
        {
            (TrackPath track, LapTimer timer, int mode) = Context();
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string trackName = track?.Name ?? "Test space";
            string fileName = $"mark-{stamp}-build{BuildInfo.Number.Split('+')[0]}-{trackName.Replace(" ", "")}.zip";

            Spot here = Where();
            int sample = here.Sample;
            TrackPath road = here.Road;
            Vector3 v = Craft.LinearVelocity;
            float heading = here.Heading;
            double gpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid());
            var info = new Godot.Collections.Dictionary
            {
                ["build"] = BuildInfo.Number,
                ["time"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                ["track"] = trackName,
                ["route"] = here.Route,
                ["lap"] = timer?.Lap ?? 0,
                ["lap_time"] = Math.Round(timer?.CurrentLapTime ?? 0.0, 2),
                ["position"] = new Godot.Collections.Array { Round(Craft.GlobalPosition.X), Round(Craft.GlobalPosition.Y), Round(Craft.GlobalPosition.Z) },
                ["sample"] = sample,
                ["distance_m"] = sample < 0 ? -1 : Math.Round(here.Distance, 1),
                ["wrong_way"] = here.WrongWay,
                ["speed_kmh"] = Math.Round(Craft.SpeedKmh, 1),
                ["heading_deg"] = Math.Round(heading, 1),
                ["climb_ms"] = Round(v.Y),
                ["slide_deg"] = Math.Round(Craft.SlipAngleDeg, 1),
                ["drifting"] = Craft.IsDrifting,
                ["in_air"] = Craft.GroundedRays == 0,
                ["pads_down"] = Craft.GroundedRays,
                ["contacts"] = ContactText(),
                ["light"] = (GetParent() as Main)?.Light.InWords ?? "",
                ["detail"] = GraphicsQuality.Name(SceneryDetail.Level),
                ["fps"] = Engine.GetFramesPerSecond(),
                ["gpu_ms"] = Math.Round(gpu, 2),
                ["graphics_card"] = RenderingServer.GetVideoAdapterName(),
                ["controller"] = _controller,
                ["controller_name"] = Input.GetConnectedJoypads().Count > 0 ? Input.GetJoyName(Input.GetConnectedJoypads()[0]) : "",
                ["car"] = Craft.Profile.Name,
                ["engine"] = Craft.Profile.Engine.Label,
            };

            var trail = new Godot.Collections.Array();
            foreach (Sample s in _trail)
            {
                trail.Add(new Godot.Collections.Dictionary
                {
                    ["t"] = Math.Round(s.T - _clock, 3),
                    ["p"] = new Godot.Collections.Array { Round(s.P.X), Round(s.P.Y), Round(s.P.Z) },
                    ["kmh"] = Math.Round(s.V.Length() * 3.6f, 1),
                    ["throttle"] = Math.Round(s.Throttle, 2),
                    ["brake"] = Math.Round(s.Brake, 2),
                    ["steer"] = Math.Round(s.Steer, 2),
                    ["drift"] = s.Drift,
                    ["slide"] = Math.Round(s.Slip, 1),
                    ["pads"] = s.Rays,
                    ["contacts"] = s.Contacts,
                });
            }

            // The track's centre line (every 4th sample) so a mark can be drawn on a map.
            var lines = new Godot.Collections.Dictionary();
            if (track != null)
            {
                foreach (TrackPath r in track.Branch != null ? new[] { track, track.Branch } : new[] { track })
                {
                    var pts = new Godot.Collections.Array();
                    for (int i = 0; i < r.Count; i += 4) pts.Add(new Godot.Collections.Array { Round(r.Points[i].X), Round(r.Points[i].Z) });
                    lines[r == track ? "main" : "alternate"] = pts;
                }
            }

            string json = Json.Stringify(new Godot.Collections.Dictionary { ["mark"] = info, ["last_8_seconds"] = trail, ["track_line"] = lines });
            string line = $"{info["time"]}  build {info["build"]}  {trackName} {info["route"]} lap {info["lap"]} {info["lap_time"]}s  m{sample} ({info["distance_m"]} m)  {info["speed_kmh"]} km/h  slide {info["slide_deg"]}  air {info["in_air"]}  {info["fps"]} fps  {info["gpu_ms"]} ms  {fileName}";

            // The picture is read now (a quick copy); encoding and writing happen off the game's thread.
            Image shot = GetViewport().GetTexture()?.GetImage();
            DirAccess.MakeDirRecursiveAbsolute(FolderPath);
            string folder = FolderPath;
            System.Threading.Tasks.Task.Run(() => Write(folder, fileName, json, line, shot));
            _count++;
            Hud?.ShowStatus($"Spot marked ({_count}): saved to the marks folder");
        }

        private static void Write(string folder, string fileName, string json, string line, Image shot)
        {
            try
            {
                byte[] png = shot?.SaveJpgToBuffer(0.85f) ?? Array.Empty<byte>();
                var zip = new ZipPacker();
                if (zip.Open(folder + "/" + fileName) != Error.Ok) return;
                zip.StartFile("mark.json"); zip.WriteFile(Encoding.UTF8.GetBytes(json)); zip.CloseFile();
                zip.StartFile("mark.txt"); zip.WriteFile(Encoding.UTF8.GetBytes(line + "\n")); zip.CloseFile();
                if (png.Length > 0) { zip.StartFile("screenshot.jpg"); zip.WriteFile(png); zip.CloseFile(); }
                zip.Close();
                using var log = FileAccess.Open(folder + "/marks-log.txt", FileAccess.FileExists(folder + "/marks-log.txt") ? FileAccess.ModeFlags.ReadWrite : FileAccess.ModeFlags.Write);
                if (log != null) { log.SeekEnd(); log.StoreLine(line); }
            }
            catch (Exception e)
            {
                GD.PushWarning("Couldn't save the mark: " + e.Message);
            }
        }

        private static double Round(float x) => Math.Round((double)x, 2);
    }
}
