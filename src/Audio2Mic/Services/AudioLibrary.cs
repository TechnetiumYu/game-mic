using NAudio.Wave;

namespace Audio2Mic.Services;

internal static class AudioLibrary
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".wav", ".mp3", ".aiff", ".aif", ".wma", ".m4a", ".mp4"
    };

    internal static IReadOnlyList<AudioClip> Load(string directory, LogService log)
    {
        Directory.CreateDirectory(directory);
        var clips = new List<AudioClip>();
        foreach (var path in Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly)
                     .Where(path => Extensions.Contains(Path.GetExtension(path)))
                     .OrderBy(path => Path.GetFileNameWithoutExtension(path), StringComparer.CurrentCultureIgnoreCase))
        {
            try
            {
                using var reader = new AudioFileReader(path);
                clips.Add(new AudioClip(path, Path.GetFileNameWithoutExtension(path), reader.TotalTime));
            }
            catch (Exception exception)
            {
                log.Write($"AUDIO SKIP {Path.GetFileName(path)} {exception.Message}");
            }
        }
        return clips;
    }
}
