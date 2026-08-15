namespace GameMic;

internal sealed record DeviceInfo(string Id, string Name)
{
    public override string ToString() => Name;
}
