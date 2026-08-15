namespace Audio2Mic.Services;

internal sealed record VoiceMeeterCommand(string Name, float? FloatValue, string? StringValue)
{
    internal static VoiceMeeterCommand Float(string name, float value) => new(name, value, null);
    internal static VoiceMeeterCommand Text(string name, string value) => new(name, null, value);
}

internal static class VoiceMeeterRouting
{
    internal static IReadOnlyList<VoiceMeeterCommand> Build(string microphoneDisplayName)
    {
        return new[]
        {
            VoiceMeeterCommand.Text("Strip[0].Device.WDM", ExtractHardwareName(microphoneDisplayName)),
            VoiceMeeterCommand.Float("Strip[0].B1", 1),
            VoiceMeeterCommand.Float("Strip[3].B1", 1)
        };
    }

    internal static string ExtractHardwareName(string displayName)
    {
        var close = displayName.LastIndexOf(')');
        var open = close > 0 ? displayName.LastIndexOf('(', close) : -1;
        if (open >= 0 && close > open + 1)
            return displayName.Substring(open + 1, close - open - 1).Trim();
        return displayName.Trim();
    }
}
