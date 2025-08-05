#if WINDOWS
using System.Data;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NoteDetectionEngine;

namespace NoteDetectionApp.Platforms.Windows;

public sealed class WindowsAudioInputService : IAudioInputService
{
    private WasapiCapture? _capture;
    private readonly NoteDetectorEngine _engine;

    public WindowsAudioInputService(NoteDetectorEngine engine) => _engine = engine;

    public void Start()
    {
        if (_capture != null) return;

        var mm = new MMDeviceEnumerator();
        var dev = mm.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Console);
        _capture = new WasapiCapture(dev); // shared mode
        _capture.DataAvailable += OnData;
        _capture.RecordingStopped += (_, __) => Stop();
        _capture.StartRecording();
    }

    private void OnData(object? sender, WaveInEventArgs e)
    {
        if (_capture == null) return;
        var wf = _capture.WaveFormat;
        int ch = wf.Channels;
        int bps = wf.BitsPerSample / 8;
        int totalSamples = e.BytesRecorded / bps;
        int frames = ch == 0 ? 0 : totalSamples / ch;
        if (frames <= 0) return;

        var mono = new float[frames];
        if (wf.Encoding == WaveFormatEncoding.IeeeFloat && bps == 4)
        {
            var floats = new float[totalSamples];
            Buffer.BlockCopy(e.Buffer, 0, floats, 0, e.BytesRecorded);
            for (int n = 0; n < frames; n++)
            {
                float sum = 0;
                for (int c = 0; c < ch; c++) sum += floats[n * ch + c];
                mono[n] = sum / ch;
            }
        }
        else if (wf.Encoding == WaveFormatEncoding.Pcm && bps == 2)
        {
            for (int n = 0; n < frames; n++)
            {
                int idx = n * ch;
                int acc = 0;
                for (int c = 0; c < ch; c++) acc += BitConverter.ToInt16(e.Buffer, (idx + c) * 2);
                mono[n] = (acc / (float)ch) / 32768f;
            }
        }
        else
        {
            for (int i = 0; i < frames; i++)
            {
                short s = BitConverter.ToInt16(e.Buffer, i * 2);
                mono[i] = s / 32768f;
            }
        }

        _engine.ProcessSamples(mono, wf.SampleRate, "WASAPI");
    }

    public void Stop()
    {
        if (_capture == null) return;
        _capture.DataAvailable -= OnData;
        try { _capture.StopRecording(); } catch { }
        _capture.Dispose();
        _capture = null;
    }
}
#endif