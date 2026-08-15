namespace Audio2Mic;

internal sealed class AppPaths
{
    private AppPaths(string root)
    {
        Root = Path.GetFullPath(root);
        AppDirectory = Path.Combine(Root, "app");
        AudioDirectory = Path.Combine(Root, "audio");
        ConfigDirectory = Path.Combine(Root, "config");
        LogDirectory = Path.Combine(Root, "logs");
        ConfigPath = Path.Combine(ConfigDirectory, "settings.json");
        LogPath = Path.Combine(LogDirectory, "audio2mic.log");
    }

    internal string Root { get; }
    internal string AppDirectory { get; }
    internal string AudioDirectory { get; }
    internal string ConfigDirectory { get; }
    internal string LogDirectory { get; }
    internal string ConfigPath { get; }
    internal string LogPath { get; }

    internal static AppPaths Resolve(string[] args, string executableDirectory)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (!string.Equals(args[i], "--data-root", StringComparison.OrdinalIgnoreCase))
                continue;
            if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]))
                throw new ArgumentException("--data-root 需要一个绝对路径。");
            if (!Path.IsPathFullyQualified(args[i + 1]))
                throw new ArgumentException("--data-root 必须是绝对路径。");
            return new AppPaths(args[i + 1]);
        }

        var appDirectory = Path.GetFullPath(executableDirectory);
        if (string.Equals(new DirectoryInfo(appDirectory).Name, "app", StringComparison.OrdinalIgnoreCase))
        {
            var parent = Directory.GetParent(appDirectory);
            if (parent is not null)
                return new AppPaths(parent.FullName);
        }
        return new AppPaths(appDirectory);
    }

    internal void EnsureDirectories()
    {
        Directory.CreateDirectory(AudioDirectory);
        Directory.CreateDirectory(ConfigDirectory);
        Directory.CreateDirectory(LogDirectory);
    }
}
