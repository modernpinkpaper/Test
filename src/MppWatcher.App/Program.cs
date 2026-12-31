using System.Runtime.InteropServices;
using MppWatcher.Core.Configuration;
using MppWatcher.Core.Diagnostics;
using MppWatcher.Core.Runtime;

namespace MppWatcher.App;

internal static class Program
{
    /// <summary>One watcher per Windows user session.</summary>
    public const string AgentMutexName = @"Local\MTLog.Agent";

    /// <summary>Signalled by "MTLog.exe --stop" (installer, tests) to stop the agent cleanly.</summary>
    public const string StopEventName = @"Local\MTLog.Stop";

    /// <summary>Signalled by "MTLog.exe --export-now"; the agent signals <see cref="ExportDoneEventName"/> when finished.</summary>
    public const string ExportNowEventName = @"Local\MTLog.ExportNow";
    public const string ExportDoneEventName = @"Local\MTLog.ExportDone";

    /// <summary>Signalled by "MTLog.exe --capture-*"; the agent reads capture-command.json in the data folder.</summary>
    public const string CaptureEventName = @"Local\MTLog.Capture";

    [STAThread]
    private static int Main(string[] args)
    {
        var cmd = CommandLine.Parse(args);
        switch (cmd.Mode)
        {
            case RunMode.Help:
                WriteConsole(CommandLine.HelpText);
                return 0;
            case RunMode.Version:
                WriteConsole("MT Log " + MppWatcher.Core.Collectors.WatcherVersion.Current);
                return 0;
            case RunMode.WriteDefaultConfig:
                return WriteDefaultConfig(cmd.OutputPath);
            case RunMode.Stop:
                return RequestStop();
            case RunMode.ExportNow:
                return RequestExportNow();
            case RunMode.Capture:
                return RequestCapture(cmd);
        }

        var configPath = cmd.ConfigPath ?? WatcherPaths.DefaultConfigPath;
        if (cmd.Mode == RunMode.Service)
        {
            System.ServiceProcess.ServiceBase.Run(new WatchdogService(configPath));
            return 0;
        }

        ApplicationConfiguration.Initialize();

        if (cmd.Mode == RunMode.Inspect)
        {
            Application.Run(new InspectorForm(configPath));
            return 0;
        }

        if (cmd.Mode == RunMode.Viewer)
        {
            Application.Run(new ViewerForm(configPath, cmd.DataFolder));
            return 0;
        }

        using var provider = new ConfigProvider(configPath, NullDiagnosticLog.Instance);
        var log = new FileDiagnosticLog(WatcherPaths.LogFolder(provider.Current), () => provider.Current.DebugMode);
        InstallCrashHandlers(log);

        if (cmd.Mode == RunMode.SmokeTest)
        {
            return SmokeTest.Run(configPath, cmd.DataFolder, cmd.Seconds, cmd.OutputPath, log);
        }

        using var mutex = new Mutex(initiallyOwned: true, AgentMutexName, out var createdNew);
        if (!createdNew)
        {
            log.Info("app", "Another MT Log is already running in this session; exiting");
            return 0;
        }

        try
        {
            using var agent = new AgentContext(configPath, cmd.DataFolder, log);
            Application.Run(agent);
            return 0;
        }
        catch (Exception e)
        {
            log.Error("app", "Watcher crashed during start", e);
            return 1; // non-zero so Task Scheduler's "restart on failure" kicks in
        }
    }

    /// <summary>Exit codes: 0 = stopped (or was not running), 2 = still running after 20 s.</summary>
    private static int RequestStop()
    {
        if (!Mutex.TryOpenExisting(AgentMutexName, out var running))
        {
            WriteConsole("MT Log is not running in this session.");
            return 0;
        }
        running.Dispose();
        var signalled = false;
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            // An agent that is still starting holds its mutex but has not created its stop signal yet. Keep
            // trying until the signal is there: asked only once, a stop in that first second was lost, and
            // this waited 20 s for an agent that never heard it.
            if (!signalled && EventWaitHandle.TryOpenExisting(StopEventName, out var stop))
            {
                using (stop) stop.Set();
                signalled = true;
            }
            if (!Mutex.TryOpenExisting(AgentMutexName, out var m)) { WriteConsole("MT Log stopped."); return 0; }
            m.Dispose();
            Thread.Sleep(250);
        }
        WriteConsole("MT Log did not stop within 20 seconds.");
        return 2;
    }

    /// <summary>Exit codes: 0 = export finished (see the diagnostic log for problems), 1 = not running, 2 = no answer within 2 minutes.</summary>
    private static int RequestExportNow()
    {
        if (!EventWaitHandle.TryOpenExisting(ExportNowEventName, out var request))
        {
            WriteConsole("MT Log is not running in this session.");
            return 1;
        }
        using (request)
        using (var done = new EventWaitHandle(false, EventResetMode.AutoReset, ExportDoneEventName))
        {
            done.Reset();
            request.Set();
            if (done.WaitOne(TimeSpan.FromMinutes(2)))
            {
                WriteConsole("Export finished.");
                return 0;
            }
        }
        WriteConsole("MT Log did not finish the export within 2 minutes.");
        return 2;
    }

    /// <summary>Writes the capture command to the data folder and signals the running agent. 0 = delivered, 1 = not running.</summary>
    private static int RequestCapture(CommandLine cmd)
    {
        using var provider = new ConfigProvider(cmd.ConfigPath ?? WatcherPaths.DefaultConfigPath, NullDiagnosticLog.Instance);
        var paths = RuntimePaths.From(provider.Current, cmd.DataFolder);
        Directory.CreateDirectory(paths.DataFolder);
        var file = Path.Combine(paths.DataFolder, "capture-command.json");
        var json = System.Text.Json.JsonSerializer.Serialize(new { action = cmd.CaptureAction, label = cmd.CaptureLabel });
        File.WriteAllText(file, json);
        if (!EventWaitHandle.TryOpenExisting(CaptureEventName, out var ev))
        {
            WriteConsole("MT Log is not running in this session.");
            return 1;
        }
        using (ev) ev.Set();
        WriteConsole("Capture command sent: " + cmd.CaptureAction);
        return 0;
    }

    private static void InstallCrashHandlers(IDiagnosticLog log)
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => log.Error("app", "Unhandled UI-thread exception (watcher keeps running)", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            log.Error("app", $"Fatal unhandled exception (terminating={e.IsTerminating})", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            log.Warn("app", "Unobserved background task exception", e.Exception);
            e.SetObserved();
        };
    }

    private static int WriteDefaultConfig(string? path)
    {
        path ??= WatcherPaths.DefaultConfigPath;
        if (File.Exists(path))
        {
            WriteConsole($"Config already exists, not overwritten: {path}");
            return 0;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, ConfigLoader.ToJson(new WatcherConfig()));
        WriteConsole($"Wrote default config: {path}");
        return 0;
    }

    /// <summary>WinExe has no console of its own; attach to the caller's console when there is one.</summary>
    internal static void WriteConsole(string text)
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) AttachConsole(-1);
            Console.WriteLine(text);
        }
        catch
        {
            // No console available: fine.
        }
    }

    [DllImport("kernel32.dll")] private static extern bool AttachConsole(int processId);
}
