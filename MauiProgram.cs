using Microsoft.Maui;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.Controls.Hosting;
using NoteDetectionEngine;

namespace NoteDetectionApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Engine
        builder.Services.AddSingleton<NoteDetectorEngine>();

        // Platform audio capture
#if WINDOWS
        builder.Services.AddSingleton<IAudioInputService, Platforms.Windows.WindowsAudioInputService>();
#elif ANDROID
        builder.Services.AddSingleton<IAudioInputService, Platforms.Android.AndroidAudioInputService>();
#else
        builder.Services.AddSingleton<IAudioInputService, NoopAudioInputService>();
#endif

        return builder.Build();
    }
}