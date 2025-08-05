#if ANDROID
using Android.Media;
using NoteDetectionEngine;
using System.Threading;

namespace NoteDetectionApp.Platforms.Android;

public sealed class AndroidAudioInputService : IAudioInputService
{
    private AudioRecord? _rec;
    private Thread? _thread;
    private CancellationTokenSource? _cts;
    private readonly NoteDetectorEngine _engine;
    private int _sampleRate = 44100;

    public AndroidAudioInputService(NoteDetectorEngine engine) => _engine = engine;

    public void Start()
    {
        if (_thread != null) return;

        int minBuf = AudioRecord.GetMinBufferSize(_sampleRate, ChannelIn.Mono, Encoding.Pcm16bit);
        int bufSize = Math.Max(minBuf, _sampleRate / 10 * 2); // ~100ms

        _rec = new AudioRecord(AudioSource.Mic, _sampleRate, ChannelIn.Mono, Encoding.Pcm16bit, bufSize);
        if (_rec.State != State.Initialized)
            throw new InvalidOperationException("AudioRecord failed to initialize");

        _cts = new CancellationTokenSource();
        _rec.StartRecording();

        _thread = new Thread(() => CaptureLoop(bufSize, _cts.Token)) { IsBackground = true };
        _thread.Start();
    }

    private void CaptureLoop(int bufSize, CancellationToken token)
    {
        var buf = new byte[bufSize];
        while (!token.IsCancellationRequested && _rec != null)
        {
            int read = _rec.Read(buf, 0, buf.Length);
            if (read <= 0) continue;

            int samples = read / 2;
            var mono = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                short s = BitConverter.ToInt16(buf, i * 2);
                mono[i] = s / 32768f;
            }

            _engine.ProcessSamples(mono, _sampleRate, "Android");
        }
    }

    public void Stop()
    {
        _cts?.Cancel();
        _thread?.Join(200);
        _thread = null;
        _cts?.Dispose();
        _cts = null;

        if (_rec != null)
        {
            try { _rec.Stop(); } catch { }
            _rec.Release();
            _rec.Dispose();
            _rec = null;
        }
    }
}
#endif