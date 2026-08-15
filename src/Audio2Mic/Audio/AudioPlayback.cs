using Audio2Mic.Services;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace Audio2Mic.Audio;

internal enum PlaybackMode
{
    None,
    LocalOnly,
    Dual
}

internal sealed class AudioPlayback : IDisposable
{
    private readonly AudioDeviceService devices;
    private readonly LogService log;
    private readonly object gate = new();
    private readonly List<IDisposable> resources = new();
    private readonly List<IWavePlayer> outputs = new();
    private int generation;
    private bool disposed;

    internal AudioPlayback(AudioDeviceService devices, LogService log)
    {
        this.devices = devices;
        this.log = log;
    }

    internal PlaybackMode Mode { get; private set; }
    internal string? CurrentPath { get; private set; }
    internal event EventHandler? StateChanged;

    internal void Toggle(string path, PlaybackMode requestedMode, string localOutputId,
        string? voiceMeeterInputId, float volumeDb)
    {
        lock (gate)
        {
            if (Mode == requestedMode && string.Equals(CurrentPath, path, StringComparison.OrdinalIgnoreCase))
            {
                StopCore();
                RaiseStateChanged();
                return;
            }

            StopCore();
            try
            {
                var currentGeneration = generation;
                AddOutput(path, localOutputId, volumeDb, currentGeneration, watchForCompletion: true);
                if (requestedMode == PlaybackMode.Dual)
                {
                    if (string.IsNullOrWhiteSpace(voiceMeeterInputId))
                        throw new InvalidOperationException("没有找到 VoiceMeeter Input 播放设备。");
                    AddOutput(path, voiceMeeterInputId, volumeDb, currentGeneration, watchForCompletion: false);
                }

                CurrentPath = path;
                Mode = requestedMode;
                foreach (var output in outputs)
                    output.Play();
                log.Write($"PLAY {requestedMode} {Path.GetFileName(path)} {volumeDb:0.0} dB");
            }
            catch
            {
                StopCore();
                throw;
            }
        }
        RaiseStateChanged();
    }

    internal void Stop()
    {
        lock (gate)
            StopCore();
        RaiseStateChanged();
    }

    private void AddOutput(string path, string deviceId, float volumeDb, int currentGeneration,
        bool watchForCompletion)
    {
        var device = devices.OpenDevice(deviceId);
        var reader = new AudioFileReader(path) { Volume = VolumeMath.DbToLinear(volumeDb) };
        var output = new WasapiOut(device, AudioClientShareMode.Shared, false, 80);
        output.Init(reader);
        if (watchForCompletion)
        {
            output.PlaybackStopped += (_, eventArgs) =>
            {
                if (eventArgs.Exception is not null)
                    log.Write("PLAYBACK ERROR " + eventArgs.Exception);
                ThreadPool.QueueUserWorkItem(_ => StopIfCurrent(currentGeneration));
            };
        }
        resources.Add(device);
        resources.Add(reader);
        resources.Add(output);
        outputs.Add(output);
    }

    private void StopIfCurrent(int expectedGeneration)
    {
        lock (gate)
        {
            if (expectedGeneration != generation || Mode == PlaybackMode.None)
                return;
            StopCore();
        }
        RaiseStateChanged();
    }

    private void StopCore()
    {
        generation++;
        foreach (var output in outputs)
        {
            try { output.Stop(); } catch { }
        }
        outputs.Clear();
        for (var index = resources.Count - 1; index >= 0; index--)
        {
            try { resources[index].Dispose(); } catch { }
        }
        resources.Clear();
        Mode = PlaybackMode.None;
        CurrentPath = null;
    }

    private void RaiseStateChanged()
    {
        try { StateChanged?.Invoke(this, EventArgs.Empty); } catch { }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed)
                return;
            disposed = true;
            StopCore();
        }
    }
}
