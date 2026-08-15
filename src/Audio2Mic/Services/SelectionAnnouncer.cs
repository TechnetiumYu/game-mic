using NAudio.CoreAudioApi;
using NAudio.Wave;
using System.Speech.Synthesis;

namespace Audio2Mic.Services;

internal sealed class SelectionAnnouncer : IDisposable
{
    private readonly AudioDeviceService devices;
    private readonly Func<string?> getOutputDeviceId;
    private readonly LogService log;
    private readonly object gate = new();
    private int generation;
    private IWavePlayer? output;
    private WaveFileReader? reader;
    private MemoryStream? waveStream;
    private MMDevice? outputDevice;
    private bool disposed;

    internal SelectionAnnouncer(AudioDeviceService devices, Func<string?> getOutputDeviceId, LogService log)
    {
        this.devices = devices;
        this.getOutputDeviceId = getOutputDeviceId;
        this.log = log;
    }

    internal async void Announce(string name)
    {
        Stop();
        var currentGeneration = Volatile.Read(ref generation);
        try
        {
            var wave = await Task.Run(() => Synthesize(name));
            if (disposed || currentGeneration != Volatile.Read(ref generation))
                return;
            var deviceId = getOutputDeviceId();
            if (string.IsNullOrWhiteSpace(deviceId))
                return;

            var localDevice = devices.OpenDevice(deviceId);
            var localStream = new MemoryStream(wave, writable: false);
            var localReader = new WaveFileReader(localStream);
            var localOutput = new WasapiOut(localDevice, AudioClientShareMode.Shared, false, 75);
            localOutput.Init(localReader);

            lock (gate)
            {
                if (disposed || currentGeneration != generation)
                {
                    localOutput.Dispose();
                    localReader.Dispose();
                    localStream.Dispose();
                    localDevice.Dispose();
                    return;
                }
                output = localOutput;
                reader = localReader;
                waveStream = localStream;
                outputDevice = localDevice;
                output.Play();
            }
            log.Write("ANNOUNCE " + name);
        }
        catch (Exception exception)
        {
            log.Write("ANNOUNCE ERROR " + exception.Message);
        }
    }

    internal void Stop()
    {
        Interlocked.Increment(ref generation);
        IWavePlayer? activeOutput;
        WaveFileReader? activeReader;
        MemoryStream? activeStream;
        MMDevice? activeDevice;
        lock (gate)
        {
            activeOutput = output;
            activeReader = reader;
            activeStream = waveStream;
            activeDevice = outputDevice;
            output = null;
            reader = null;
            waveStream = null;
            outputDevice = null;
        }
        if (activeOutput is not null)
        {
            try { activeOutput.Stop(); } catch { }
            activeOutput.Dispose();
        }
        activeReader?.Dispose();
        activeStream?.Dispose();
        activeDevice?.Dispose();
    }

    private static byte[] Synthesize(string text)
    {
        using var stream = new MemoryStream();
        using var synthesizer = new SpeechSynthesizer { Volume = 70, Rate = 0 };
        foreach (var installed in synthesizer.GetInstalledVoices())
        {
            if (installed.Enabled &&
                string.Equals(installed.VoiceInfo.Culture.TwoLetterISOLanguageName, "zh", StringComparison.OrdinalIgnoreCase))
            {
                synthesizer.SelectVoice(installed.VoiceInfo.Name);
                break;
            }
        }
        synthesizer.SetOutputToWaveStream(stream);
        synthesizer.Speak(text);
        return stream.ToArray();
    }

    public void Dispose()
    {
        disposed = true;
        Stop();
    }
}
