using Audio2Mic.Services;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Audio2Mic.Audio;

/// <summary>
/// Captures the user-selected physical microphone and feeds it into VoiceMeeter
/// Input. This keeps the real microphone in the B1 mix even when VoiceMeeter has
/// no A1 hardware output configured.
/// </summary>
internal sealed class MicrophoneRelay : IDisposable
{
    private readonly AudioDeviceService devices;
    private readonly LogService log;
    private WasapiCapture? capture;
    private WasapiOut? output;
    private BufferedWaveProvider? buffer;
    private MMDevice? microphone;
    private MMDevice? voiceMeeterInput;

    internal MicrophoneRelay(AudioDeviceService devices, LogService log)
    {
        this.devices = devices;
        this.log = log;
    }

    internal bool IsRunning => capture is not null && output?.PlaybackState == PlaybackState.Playing;

    internal bool Start(string microphoneId, string voiceMeeterInputId, out string message)
    {
        Stop();
        try
        {
            microphone = devices.OpenDevice(microphoneId);
            voiceMeeterInput = devices.OpenDevice(voiceMeeterInputId);
            capture = new WasapiCapture(microphone, false, 30);
            buffer = new BufferedWaveProvider(capture.WaveFormat)
            {
                BufferDuration = TimeSpan.FromMilliseconds(350),
                DiscardOnBufferOverflow = true,
                ReadFully = true
            };

            ISampleProvider samples = buffer.ToSampleProvider();
            var targetFormat = voiceMeeterInput.AudioClient.MixFormat;
            if (samples.WaveFormat.Channels == 1 && targetFormat.Channels == 2)
                samples = new MonoToStereoSampleProvider(samples);
            else if (samples.WaveFormat.Channels == 2 && targetFormat.Channels == 1)
                samples = new StereoToMonoSampleProvider(samples);
            else if (samples.WaveFormat.Channels != targetFormat.Channels)
                throw new NotSupportedException(
                    $"麦克风的 {samples.WaveFormat.Channels} 声道与虚拟输入的 {targetFormat.Channels} 声道不兼容。");

            if (samples.WaveFormat.SampleRate != targetFormat.SampleRate)
                samples = new WdlResamplingSampleProvider(samples, targetFormat.SampleRate);

            capture.DataAvailable += CaptureOnDataAvailable;
            capture.RecordingStopped += CaptureOnRecordingStopped;
            output = new WasapiOut(voiceMeeterInput, AudioClientShareMode.Shared, false, 50);
            output.PlaybackStopped += OutputOnPlaybackStopped;
            output.Init(new SampleToWaveProvider(samples));
            output.Play();
            capture.StartRecording();

            message = "实体麦克风与 VoiceMeeter B1 均已就绪。";
            log.Write($"MIC RELAY START {microphone.FriendlyName} -> {voiceMeeterInput.FriendlyName}");
            return true;
        }
        catch (Exception exception)
        {
            message = "实体麦克风接入失败；请重新选择设备。";
            log.Write("MIC RELAY ERROR " + exception);
            Stop();
            return false;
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

        var activeOutput = output;
        output = null;
        if (activeOutput is not null)
        {
            activeOutput.PlaybackStopped -= OutputOnPlaybackStopped;
            try { activeOutput.Stop(); } catch { }
            activeOutput.Dispose();
        }

        buffer = null;
        microphone?.Dispose();
        voiceMeeterInput?.Dispose();
        microphone = null;
        voiceMeeterInput = null;
    }

    private void CaptureOnDataAvailable(object? sender, WaveInEventArgs eventArgs)
    {
        try { buffer?.AddSamples(eventArgs.Buffer, 0, eventArgs.BytesRecorded); }
        catch (Exception exception) { log.Write("MIC RELAY BUFFER ERROR " + exception.Message); }
    }

    private void CaptureOnRecordingStopped(object? sender, StoppedEventArgs eventArgs)
    {
        if (eventArgs.Exception is not null)
            log.Write("MIC RELAY CAPTURE STOPPED " + eventArgs.Exception);
    }

    private void OutputOnPlaybackStopped(object? sender, StoppedEventArgs eventArgs)
    {
        if (eventArgs.Exception is not null)
            log.Write("MIC RELAY OUTPUT STOPPED " + eventArgs.Exception);
    }

    public void Dispose() => Stop();
}
