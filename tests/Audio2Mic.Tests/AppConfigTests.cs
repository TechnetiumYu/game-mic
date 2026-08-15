namespace Audio2Mic.Tests;

public sealed class AppConfigTests
{
    [Fact]
    public void ConfigurationRoundTripsAsJson()
    {
        var directory = Path.Combine(Path.GetTempPath(), "audio2mic-tests", Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "settings.json");
        var log = new LogService(Path.Combine(directory, "test.log"));
        var source = new AppConfig
        {
            FirstRunComplete = true,
            PhysicalMicrophoneDeviceId = "capture-test",
            LocalOutputDeviceId = "render-test",
            SelectedIndex = 3,
            SoftwareVolumeDb = -12.5F
        };

        try
        {
            source.Save(path, log);
            var loaded = AppConfig.Load(path, log);

            Assert.True(loaded.FirstRunComplete);
            Assert.Equal("capture-test", loaded.PhysicalMicrophoneDeviceId);
            Assert.Equal("render-test", loaded.LocalOutputDeviceId);
            Assert.Equal(3, loaded.SelectedIndex);
            Assert.Equal(-12.5F, loaded.SoftwareVolumeDb);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
    }
}
