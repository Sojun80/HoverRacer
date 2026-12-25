using System;
using System.Globalization;
using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Writes one line to marks/hitches.log for any frame that takes far longer than the ones before it,
    /// while driving (not while a map loads or the game is paused): track, build and where the car was, how long the frame took,
    /// and how many shader pipelines the graphics card had to build in that frame, so a first-time shader
    /// build can be told from anything else. The file sits beside the marks, in the folder that OPEN MARKS
    /// FOLDER opens. Costs a few sums a frame.
    /// </summary>
    public partial class HitchLog : Node
    {
        private const string File = SpotMarker.Folder + "/hitches.log";
        private const double AtLeast = 0.05;      // seconds: shorter frames are never logged
        private const double TimesUsual = 3.0;    // and only when this many times the usual frame
        private const int MaxLines = 200;         // a run never writes more than this

        public SpotMarker Spot { get; set; }
        public Func<bool> Quiet { get; set; }     // true while nothing should be logged (loading)

        private static readonly Performance.Monitor[] Builds =
        {
            Performance.Monitor.PipelineCompilationsCanvas,
            Performance.Monitor.PipelineCompilationsMesh,
            Performance.Monitor.PipelineCompilationsSurface,
            Performance.Monitor.PipelineCompilationsDraw,
            Performance.Monitor.PipelineCompilationsSpecialization,
        };

        private static readonly string[] BuildNames = { "canvas", "mesh", "surface", "draw", "specialization" };

        private readonly double[] _seen = new double[5];
        private double _usual = 1.0 / 60.0;
        private ulong _last;
        private int _lines, _warmup;
        private bool _header;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
        }

        public override void _Process(double delta)
        {
            ulong now = Time.GetTicksUsec();
            double frame = _last == 0 ? 0.0 : (now - _last) * 1e-6;
            _last = now;

            // Shader pipelines built since the last frame, by kind.
            int built = 0;
            var kinds = new System.Text.StringBuilder();
            for (int k = 0; k < Builds.Length; k++)
            {
                double total = Performance.GetMonitor(Builds[k]);
                int add = (int)Math.Max(0.0, total - _seen[k]);
                _seen[k] = total;
                built += add;
                if (add > 0) kinds.Append(kinds.Length == 0 ? "" : ", ").Append(add).Append(' ').Append(BuildNames[k]);
            }

            if (Quiet?.Invoke() == true || frame <= 0.0)
            {
                _warmup = 30;
                return;
            }

            if (_warmup > 0)
            {
                _warmup--;
                _usual = frame;
                return;
            }

            if (frame > AtLeast && frame > _usual * TimesUsual && _lines < MaxLines)
            {
                _lines++;
                Write(frame, built, kinds.ToString());
                return; // a long frame doesn't change what usual is
            }

            _usual += (frame - _usual) * 0.05;
        }

        private void Write(double frame, int built, string kinds)
        {
            var c = CultureInfo.InvariantCulture;
            string where = Spot != null ? SpotMarker.Describe(Spot.Where()) : "";
            string line = string.Format(c, "{0:yyyy-MM-dd HH:mm:ss}  {2}  frame {3:0} ms (usual {4:0.0} ms)  shaders built this frame: {5}  {6}",
                DateTime.Now, BuildInfo.Number, where.Trim(), frame * 1000.0, _usual * 1000.0, built, kinds.Length > 0 ? "(" + kinds + ")" : "(none: not a shader build)");
            DirAccess.MakeDirRecursiveAbsolute(SpotMarker.Folder);
            bool fresh = !_header || !FileAccess.FileExists(File);
            using var f = FileAccess.FileExists(File) ? FileAccess.Open(File, FileAccess.ModeFlags.ReadWrite) : FileAccess.Open(File, FileAccess.ModeFlags.Write);
            if (f == null) return;
            f.SeekEnd();
            if (fresh)
            {
                f.StoreLine(string.Format(c, "---- {0:yyyy-MM-dd HH:mm:ss} build {1}, {2} ({3}) ----", DateTime.Now, BuildInfo.Number, RenderingServer.GetVideoAdapterName(), OS.GetName()));
                _header = true;
            }

            f.StoreLine(line);
        }
    }
}
