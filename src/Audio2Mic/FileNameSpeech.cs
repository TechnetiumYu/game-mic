namespace Audio2Mic;

internal static class FileNameSpeech
{
    internal static string FromDisplayName(string displayName)
    {
        return displayName
            .Replace(Path.DirectorySeparatorChar, ' ')
            .Replace(Path.AltDirectorySeparatorChar, ' ')
            .Replace('_', ' ')
            .Replace('-', ' ')
            .Trim();
    }
}
