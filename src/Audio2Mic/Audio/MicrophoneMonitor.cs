using Audio2Mic.Services;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace Audio2Mic.Audio;

internal sealed class MicrophoneMonitor : IDisposable
{
    private readonly AudioDeviceService devices;
    private readonly LogService log;
    private WasapiCapture? capture;
    private WasapiOut? output;
    private BufferedWaveProvider? buffer;
    private MMDevice? microphone;
    private MMDevice? localOutput;

    internal MicrophoneMonitor(AudioDeviceService devices, LogService log)
    {
        this.devices = devices;
        this.log = log;
    }

    internal bool IsRunning => capture is not null;
    internal event EventHandler? StateChanged;

    internal void Toggle(string microphoneId, string outputId)
    {
        if (IsRunning)
        {
            Stop();
            return;
        }

        try
        {
            microphone = devices.OpenDevice(microphoneId);
            localOutput = devices.OpenDevice(outputId);
            capture = new WasapiCapture(microphone);
            buffer = new BufferedWaveProvider(capture.WaveFormat)
            {
                BufferDuration = TimeSpan.FromSeconds(2),
                DiscardOnBufferOverflow = true,
                ReadFully = false
            };
            capture.DataAvailable += CaptureOnDataAvailable;
            capture.RecordingStopped += CaptureOnRecordingStopped;
            output = new WasapiOut(localOutput, AudioClientShareMode.Shared, false, 60);
            output.Init(buffer);
            output.Play();
            capture.StartRecording();
            log.Write("MONITOR START 100%");
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
        catch
        {
            Stop();
            throw;
        }
    }

    internal void Stop()
    {
        var activeCapture = capture;
        capture = null;
        if (activeCapture is not null)
        {
            activeCapture.DataAvailable -= CaptureOnDataAvailable;
            activeCapture.RecordingStopped -= CaptureOnRecordingStopped;
            try { activeCapture.StopRecording(); } catch { }
            activeCapture.Dispose();
        }
        try { output?.Stop(); } catch { }
        output?.Dispose();
        microphone?.Dispose();
        localOutput?.Dispose();
        output = null;
        buffer = null;
        microphone = null;
        localOutput = null;
        log.Write("MONITOR STOP");
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void CaptureOnDataAvailable(object? sender, WaveInEventArgs eventArgs)
    {
        try { buffer?.AddSamples(eventArgs.Buffer, 0, eventArgs.BytesRecorded); } catch { }
    }

    private void CaptureOnRecordingStopped(object? sender, StoppedEventArgs eventArgs)
    {
        if (eventArgs.Exception is not null)
            log.Write("MONITOR ERROR " + eventArgs.Exception);
    }

    public void Dispose() => Stop();
}
