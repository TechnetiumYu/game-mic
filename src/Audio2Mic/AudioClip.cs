namespace Audio2Mic;

internal sealed record AudioClip(string Path, string Name, TimeSpan Duration)
{
    internal string DurationText => Duration.TotalHours >= 1
        ? Duration.ToString(@"h\:mm\:ss")
        : Duration.ToString(@"m\:ss");
}
