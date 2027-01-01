using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace HoverRacer
{
    /// <summary>
    /// A log of this run that is still there after a hard crash, in the game's logs folder: what PC and settings, each big
    /// step, where the car is once a second, and every error. Each line is handed to Windows at once and written to disk in
    /// the background, so it costs no frame. A run that ends properly says so in its last line; one that didn't is kept as
    /// crash-DATE.txt at the next start. Names of the user and the PC are taken out, because these files get shared.
    /// </summary>
    public partial class CrashTrail : Node
    {
        private const string Folder = "user://logs", CleanEnd = "Closed properly.";
        private const int Keep = 10;
        private const int MostErrors = 200, MostSame = 5; // lines, so an error in every frame can't fill the disk

        private static readonly object Gate = new object();
        private static FileStream _file;
        private static Task _flush;
        private static ErrorEar _ear;
        private static int _errors;
        private static readonly Dictionary<string, int> Seen = new Dictionary<string, int>();
        private static (string from, string to)[] _names = Array.Empty<(string, string)>();

        /// <summary>The last run ended in a crash, and its log was kept.</summary>
        public static bool LastRunCrashed { get; private set; }

        public static string FolderPath => ProjectSettings.GlobalizePath(Folder);

        /// <summary>What is being driven: set by Main.</summary>
        public Func<string> Where;

        private double _wait;
        private string _last = "";
        private int _same;

        /// <summary>Starts this run's log. Call it as early as possible.</summary>
        public static void Begin()
        {
            if (_file != null || (DisplayServer.GetName() == "headless" && Array.IndexOf(OS.GetCmdlineUserArgs(), "trail") < 0)) return;
            try
            {
                string home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
                var names = new List<(string, string)>();
                foreach (string path in new[] { home, home.Replace('\\', '/') }) if (path.Length > 3) names.Add((path, "HOME"));
                foreach (string name in new[] { System.Environment.UserName, System.Environment.MachineName }) if (name.Length > 2) names.Add((name, "..."));
                _names = names.ToArray();
                Directory.CreateDirectory(FolderPath);
                KeepCrashed();
                _file = new FileStream(Path.Combine(FolderPath, $"run-{DateTime.Now:yyyy-MM-dd-HH-mm-ss}-{System.Environment.ProcessId}.txt"), FileMode.Create, System.IO.FileAccess.Write, FileShare.Read);
            }
            catch (Exception e)
            {
                GD.Print("No log of this run: " + e.Message);
                return;
            }

            AppDomain.CurrentDomain.UnhandledException += (_, e) => Error("UNHANDLED " + e.ExceptionObject);
            TaskScheduler.UnobservedTaskException += (_, e) => Error("IN THE BACKGROUND " + e.Exception);
            OS.AddLogger(_ear = new ErrorEar());
            Note($"Hover Racer build {BuildInfo.Number}, {DateTime.Now:yyyy-MM-dd HH:mm:ss}, Godot {Engine.GetVersionInfo()["string"]}");
            Note($"{OS.GetDistributionName()} {OS.GetVersion()}, {OS.GetProcessorName()}, {OS.GetProcessorCount()} threads, {(long)OS.GetMemoryInfo()["physical"] / (1 << 20)} MB memory");
            Note($"{RenderingServer.GetVideoAdapterName()}, {RenderingServer.GetCurrentRenderingDriverName()} {RenderingServer.GetVideoAdapterApiVersion()}, {RenderingServer.GetCurrentRenderingMethod()}");
            Task.Run(() => Note("Graphics driver: " + string.Join(" ", OS.GetVideoAdapterDriverInfo()))); // can take a while to find out
        }

        /// <summary>One line, from any thread.</summary>
        public static void Note(string text)
        {
            if (_file == null) return;
            foreach (var (from, to) in _names) text = text.Replace(from, to, StringComparison.OrdinalIgnoreCase);
            byte[] line = System.Text.Encoding.UTF8.GetBytes($"{Time.GetTicksMsec() / 1000.0,8:0.0}  {text}\n");
            lock (Gate)
            {
                FileStream file = _file;
                if (file == null) return;
                try
                {
                    file.Write(line);
                    file.Flush(); // it's with the system now: a crash of the game can't lose it any more
                    if (_flush == null || _flush.IsCompleted)
                    {
                        var handle = file.SafeFileHandle;
                        _flush = Task.Run(() => { try { RandomAccess.FlushToDisk(handle); } catch (Exception) { } }); // and soon on the disk, in case the whole PC goes
                    }
                }
                catch (Exception) { } // a full disk mustn't stop the game
            }
        }

        private static void Error(string text)
        {
            lock (Gate)
            {
                int cut = text.IndexOf('\n');
                string first = cut < 0 ? text : text[..cut];
                int times = Seen[first] = Seen.GetValueOrDefault(first) + 1;
                if (times > MostSame || ++_errors > MostErrors) return;
                if (times == MostSame) text += "\n(this one again and again: left out from here)";
            }

            Note("ERROR " + text.TrimEnd().Replace("\n", "\n          "));
        }

        /// <summary>The last line of a run that ended as it should.</summary>
        private static void End()
        {
            if (_file == null) return;
            if (_ear != null) OS.RemoveLogger(_ear);
            Note(CleanEnd);
            lock (Gate)
            {
                FileStream file = _file;
                _file = null;
                try { _flush?.Wait(500); } catch (Exception) { }
                file.Dispose();
            }
        }

        /// <summary>Looks at the logs of earlier runs: those that ended properly go, the others are kept as crashes.</summary>
        private static void KeepCrashed()
        {
            foreach (string path in Directory.GetFiles(FolderPath, "run-*.txt"))
            {
                string text;
                try
                {
                    using var file = new FileStream(path, FileMode.Open, System.IO.FileAccess.ReadWrite, FileShare.None); // refused while another copy of the game is writing it
                    using var reader = new StreamReader(file);
                    text = reader.ReadToEnd();
                }
                catch (IOException) { continue; }
                if (text.TrimEnd().EndsWith(CleanEnd)) { File.Delete(path); continue; }
                File.Move(path, Path.Combine(FolderPath, "crash-" + Path.GetFileName(path)[4..]), true);
                LastRunCrashed = true;
            }

            string[] kept = Directory.GetFiles(FolderPath, "crash-*.txt");
            Array.Sort(kept); // oldest first
            for (int n = 0; n < kept.Length - Keep; n++) File.Delete(kept[n]);
        }

        public static void OpenFolder()
        {
            DirAccess.MakeDirRecursiveAbsolute(FolderPath);
            OS.ShellOpen(FolderPath);
        }

        public override void _Ready() { ProcessMode = ProcessModeEnum.Always; }

        public override void _Process(double delta)
        {
            if (_file == null || (_wait -= delta) > 0.0) return;
            _wait = 1.0;
            string where = Where?.Invoke() ?? "";
            if (where == _last && ++_same % 30 != 0) return; // in a menu, or standing still: twice a minute will do
            if (where != _last) _same = 0;
            _last = where;
            Note($"{where}   {Engine.GetFramesPerSecond():0} FPS, memory {System.Environment.WorkingSet >> 20} MB, video {(long)Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) >> 20} MB, {Performance.GetMonitor(Performance.Monitor.ObjectCount):0} objects");
        }

        public override void _ExitTree() { End(); }

        /// <summary>Hears every error the engine reports, exceptions in the game's own code included.</summary>
        private partial class ErrorEar : Logger
        {
            public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
            {
                if (errorType == (int)ErrorType.Warning) return;
                string trace = "";
                foreach (ScriptBacktrace back in scriptBacktraces) if (back.GetFrameCount() > 0) trace += "\n" + back.Format();
                Error($"{(rationale.Length > 0 ? rationale : code)}\nat {function} ({file}:{line}){trace}");
            }

            public override void _LogMessage(string message, bool error)
            {
                if (error) Error(message);
            }
        }
    }
}
