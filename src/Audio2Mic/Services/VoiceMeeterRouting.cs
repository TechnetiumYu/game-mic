namespace Audio2Mic.Services;

internal sealed record VoiceMeeterCommand(string Name, float? FloatValue, string? StringValue)
{
    internal static VoiceMeeterCommand Float(string name, float value) => new(name, value, null);
    internal static VoiceMeeterCommand Text(string name, string value) => new(name, null, value);
}

internal static class VoiceMeeterRouting
{
    internal static IReadOnlyList<VoiceMeeterCommand> Build()
    {
        return new[]
        {
            VoiceMeeterCommand.Float("Strip[3].B1", 1)
        };
    }
}
