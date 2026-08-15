using System.Text;

namespace Audio2Mic;

internal sealed class LogService
{
    private readonly string path;
    private readonly object gate = new();

    internal LogService(string path)
    {
        this.path = path;
    }

    internal void Write(string message)
    {
        try
        {
            lock (gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.AppendAllText(
                    path,
                    DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz") + " " + message + Environment.NewLine,
                    new UTF8Encoding(false));
            }
        }
        catch
        {
            // Logging must never stop audio playback.
        }
    }
}
