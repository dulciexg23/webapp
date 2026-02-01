using Microsoft.Extensions.Logging;
using CommunityToolkit.Maui;
using AudioTourApp.Services;
using AudioTourApp.ViewModels;
using AudioTourApp.Views;
using System.Diagnostics;
using ZXing.Net.Maui.Controls;

namespace AudioTourApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            try
            {
                Debug.WriteLine($"[UnhandledException] {e.ExceptionObject}");
            }
            catch
            {
            }
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            try
            {
                Debug.WriteLine($"[UnobservedTaskException] {e.Exception}");
            }
            catch
            {
            }
        };

        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseMauiCommunityToolkitMediaElement()
            .UseBarcodeReader()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Services (Singleton — dùng chung toàn app)
        builder.Services.AddSingleton<DatabaseService>();
        builder.Services.AddSingleton<ApiService>();
        builder.Services.AddSingleton<AudioCacheService>();
        builder.Services.AddSingleton<GeofenceService>();
        builder.Services.AddSingleton<NarrationService>();
        builder.Services.AddSingleton<GpsService>();
        builder.Services.AddSingleton<QrService>();

        // ViewModel — Singleton để chia sẻ state giữa các tabs
        builder.Services.AddSingleton<MainViewModel>();

        // Views — Transient nhưng dùng chung MainViewModel
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<HistoryPage>();
        builder.Services.AddTransient<SettingsPage>();

        return builder.Build();
    }
}
