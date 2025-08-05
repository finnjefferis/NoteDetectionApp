using Microsoft.Maui.ApplicationModel;
using NoteDetectionEngine;
using NoteDetectionApp.Views;

namespace NoteDetectionApp;

public partial class MainPage : ContentPage
{
    private readonly NoteDetectorEngine _engine;
    private readonly IAudioInputService _audio;
    private volatile bool _isPlaying;

    public MainPage(NoteDetectorEngine engine, IAudioInputService audio)
    {
        InitializeComponent();
        _engine = engine;
        _audio = audio;

        _engine.FastGuessDetected += (s, e) =>
            MainThread.BeginInvokeOnMainThread(() => FastLabel.Text = $"⚡ {e.Note} ({e.Frequency:F2} Hz)");

        _engine.NoteConfirmed += (s, e) =>
            MainThread.BeginInvokeOnMainThread(() =>
            {
                ConfirmedLabel.Text = $"✓ {e.Note} ({e.Frequency:F2} Hz)";
                if (_isPlaying)
                    Fretboard.HighlightNote(e.Note, OctaveSwitch.IsToggled);
            });

        _engine.Diagnostics += (s, d) =>
            MainThread.BeginInvokeOnMainThread(() =>
            {
                _isPlaying = d.IsPlaying;
                PlayingDot.BackgroundColor = d.IsPlaying ? Colors.DarkGreen : Colors.DarkRed;
                if (!d.IsPlaying)
                {
                    FastLabel.Text = string.Empty;
                    ConfirmedLabel.Text = string.Empty;
                    Fretboard.ClearHighlights();
                }
            });
    }

    private async void OnStartClicked(object sender, EventArgs e)
    {
#if ANDROID
        var status = await Permissions.RequestAsync<Permissions.Microphone>();
        if (status != PermissionStatus.Granted)
        {
            await DisplayAlert("Microphone", "Microphone permission is required.", "OK");
            return;
        }
#endif
        _engine.Reset();
        _audio.Start();
    }

    private void OnStopClicked(object sender, EventArgs e)
    {
        _audio.Stop();
        PlayingDot.BackgroundColor = Colors.DarkRed;
        Fretboard.ClearHighlights();
        FastLabel.Text = string.Empty;
        ConfirmedLabel.Text = string.Empty;
    }
}