namespace NoteDetectionApp;

public interface IAudioInputService
{
    void Start();
    void Stop();
}

// Temporary fallback for platforms you haven't wired yet
public sealed class NoopAudioInputService : IAudioInputService
{
    public void Start() { }
    public void Stop() { }
}