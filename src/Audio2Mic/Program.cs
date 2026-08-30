using Audio2Mic.Services;
using Audio2Mic.UI;
using NAudio.CoreAudioApi;
using System.Diagnostics;

namespace Audio2Mic;

internal static class Program
{
    // Keep the open-source build isolated from the user's separate D:\\voice build.
    private const string SingleInstanceName = "Local\\Audio2Mic.OpenSource.SingleInstance";
    private const string ShowWindowEventName = "Local\\Audio2Mic.OpenSource.ShowWindow";

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

        AppPaths paths;
        try
        {
            var executableDirectory = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
            paths = AppPaths.Resolve(args, executableDirectory);
            paths.EnsureDirectories();
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Audio2Mic", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var log = new LogService(paths.LogPath);
        Application.ThreadException += (_, eventArgs) =>
        {
            log.Write("UI ERROR " + eventArgs.Exception);
            MessageBox.Show("程序遇到了问题，详情已写入 logs 目录。", "Audio2Mic",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        };

        using var mutex = new Mutex(true, SingleInstanceName, out var firstInstance);
        using var showWindowEvent = new EventWaitHandle(
            false, EventResetMode.AutoReset, ShowWindowEventName);
        if (!firstInstance)
        {
            log.Write("SECOND INSTANCE: SHOW EXISTING WINDOW");
            showWindowEvent.Set();
            return;
        }

        TryRaisePriority(log);
        try
        {
            var config = AppConfig.Load(paths.ConfigPath, log);
            var devices = new AudioDeviceService();
            var needsSetup = !config.FirstRunComplete ||
                !devices.IsActive(config.PhysicalMicrophoneDeviceId, DataFlow.Capture) ||
                !devices.IsActive(config.LocalOutputDeviceId, DataFlow.Render);

            if (needsSetup)
            {
                using var setup = new SetupForm(config, devices, new DefaultAudioDeviceService(), log);
                if (setup.ShowDialog() != DialogResult.OK)
                    return;
                config.Save(paths.ConfigPath, log);
            }

            var startInTray = args.Any(argument =>
                string.Equals(argument, "--tray", StringComparison.OrdinalIgnoreCase));
            using var main = new MainForm(paths, config, devices, log, startInTray, showWindowEvent);
            Application.Run(main);
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }

    private static void TryRaisePriority(LogService log)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            process.PriorityClass = ProcessPriorityClass.AboveNormal;
            log.Write("PROCESS PRIORITY: AboveNormal");
        }
        catch (Exception exception)
        {
            log.Write("PROCESS PRIORITY ERROR " + exception.Message);
        }
    }
}
