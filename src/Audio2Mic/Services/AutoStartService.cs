using Microsoft.Win32;

namespace Audio2Mic.Services;

internal sealed class AutoStartService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Audio2Mic.OpenSource";
    private readonly LogService log;

    internal AutoStartService(LogService log) => this.log = log;

    internal bool IsEnabled
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
                return key?.GetValue(ValueName) is string value &&
                    string.Equals(value, StartupCommand(), StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception exception)
            {
                log.Write("AUTOSTART READ ERROR " + exception.Message);
                return false;
            }
        }
    }

    internal void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("无法打开当前用户的开机启动设置。");
        if (enabled)
            key.SetValue(ValueName, StartupCommand(), RegistryValueKind.String);
        else
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        log.Write(enabled ? "AUTOSTART ENABLED" : "AUTOSTART DISABLED");
    }

    private static string StartupCommand()
    {
        var executable = Environment.ProcessPath
            ?? throw new InvalidOperationException("无法确定 Audio2Mic 程序路径。");
        return $"\"{executable}\" --tray";
    }
}
