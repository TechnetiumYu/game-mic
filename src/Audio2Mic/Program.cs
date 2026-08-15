using Audio2Mic.Services;
using Audio2Mic.UI;
using NAudio.CoreAudioApi;

namespace Audio2Mic;

internal static class Program
{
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

        using var main = new MainForm(paths, config, devices, log);
        Application.Run(main);
    }
}
