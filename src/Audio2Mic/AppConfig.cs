using System.Text.Json;

namespace Audio2Mic;

internal sealed class AppConfig
{
    internal const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public bool FirstRunComplete { get; set; }
    public string? PhysicalMicrophoneDeviceId { get; set; }
    public string? PhysicalMicrophoneName { get; set; }
    public string? LocalOutputDeviceId { get; set; }
    public string? LocalOutputName { get; set; }
    public int SelectedIndex { get; set; }
    public float SoftwareVolumeDb { get; set; } = -15F;
    public bool AnnounceSelection { get; set; } = true;

    internal static AppConfig Load(string path, LogService log)
    {
        try
        {
            if (!File.Exists(path))
                return new AppConfig();
            var value = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(path));
            return value ?? new AppConfig();
        }
        catch (Exception exception)
        {
            log.Write("CONFIG LOAD ERROR " + exception);
            return new AppConfig();
        }
    }

    internal void Save(string path, LogService log)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }
        catch (Exception exception)
        {
            log.Write("CONFIG SAVE ERROR " + exception);
        }
    }
}
