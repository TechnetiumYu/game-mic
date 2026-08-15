using NAudio.CoreAudioApi;

namespace Audio2Mic.Services;

internal sealed class AudioDeviceService
{
    internal IReadOnlyList<DeviceInfo> GetPhysicalMicrophones()
    {
        return Enumerate(DataFlow.Capture)
            .Where(device => !IsVoiceMeeter(device.Name))
            .OrderBy(device => device.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    internal IReadOnlyList<DeviceInfo> GetLocalOutputs()
    {
        return Enumerate(DataFlow.Render)
            .Where(device => !IsVoiceMeeter(device.Name))
            .OrderBy(device => device.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    internal DeviceInfo? GetDefaultCapture() => GetDefault(DataFlow.Capture);
    internal DeviceInfo? GetDefaultRender() => GetDefault(DataFlow.Render);

    internal DeviceInfo? FindVoiceMeeterInput()
    {
        return Enumerate(DataFlow.Render).FirstOrDefault(device =>
            device.Name.StartsWith("Voicemeeter Input", StringComparison.OrdinalIgnoreCase));
    }

    internal DeviceInfo? FindVoiceMeeterB1()
    {
        return Enumerate(DataFlow.Capture).FirstOrDefault(device =>
            device.Name.StartsWith("Voicemeeter Out B1", StringComparison.OrdinalIgnoreCase));
    }

    internal bool IsActive(string? deviceId, DataFlow flow)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            return false;
        return Enumerate(flow).Any(device => string.Equals(device.Id, deviceId, StringComparison.OrdinalIgnoreCase));
    }

    internal MMDevice OpenDevice(string deviceId)
    {
        using var enumerator = new MMDeviceEnumerator();
        return enumerator.GetDevice(deviceId);
    }

    private static IReadOnlyList<DeviceInfo> Enumerate(DataFlow flow)
    {
        var result = new List<DeviceInfo>();
        using var enumerator = new MMDeviceEnumerator();
        foreach (var device in enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active))
        {
            using (device)
                result.Add(new DeviceInfo(device.ID, device.FriendlyName ?? device.ID));
        }
        return result;
    }

    private static DeviceInfo? GetDefault(DataFlow flow)
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(flow, Role.Multimedia);
            return new DeviceInfo(device.ID, device.FriendlyName ?? device.ID);
        }
        catch
        {
            return null;
        }
    }

    private static bool IsVoiceMeeter(string name)
    {
        return name.StartsWith("Voicemeeter ", StringComparison.OrdinalIgnoreCase);
    }
}
