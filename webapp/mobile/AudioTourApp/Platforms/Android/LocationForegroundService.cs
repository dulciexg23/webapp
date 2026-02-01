using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using System.Runtime.Versioning;

namespace AudioTourApp.Platforms.Android;

[Service(ForegroundServiceType = global::Android.Content.PM.ForegroundService.TypeLocation)]
public class LocationForegroundService : Service
{
    public const string ActionStart = "ACTION_START_LOCATION";
    public const string ActionStop = "ACTION_STOP_LOCATION";

    private const int NotificationId = 1001;
    private const string ChannelId = "location_channel";
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(8);

    private CancellationTokenSource? _cts;

    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        if (intent?.Action == ActionStop)
        {
            StopTracking();
            StopSelf();
            return StartCommandResult.NotSticky;
        }

        CreateNotificationChannel();
        var notification = BuildNotification("Dang theo doi GPS...");
        StartForegroundCompat(notification);

        StartTracking();
        return StartCommandResult.Sticky;
    }

    private void StartTracking()
    {
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        _ = Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var location = await Microsoft.Maui.Devices.Sensors.Geolocation.Default
                        .GetLocationAsync(new Microsoft.Maui.Devices.Sensors.GeolocationRequest
                        {
                            DesiredAccuracy = Microsoft.Maui.Devices.Sensors.GeolocationAccuracy.High,
                            Timeout = TimeSpan.FromSeconds(15),
                        }, token);

                    if (location != null)
                    {
                        var broadcastIntent = new Intent("LOCATION_UPDATE");
                        broadcastIntent.PutExtra("lat", location.Latitude);
                        broadcastIntent.PutExtra("lng", location.Longitude);
                        broadcastIntent.PutExtra("accuracy", location.Accuracy ?? 0);
                        SendBroadcast(broadcastIntent);

                        UpdateNotification($"GPS: {location.Latitude:F4}, {location.Longitude:F4}");
                    }
                }
                catch (System.OperationCanceledException)
                {
                    break;
                }
                catch
                {
                }

                try
                {
                    await Task.Delay(PollInterval, token);
                }
                catch (System.OperationCanceledException)
                {
                    break;
                }
            }
        }, token);
    }

    private void StopTracking() => _cts?.Cancel();

    private void CreateNotificationChannel()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
            return;

        CreateNotificationChannelCore();
    }

    [SupportedOSPlatform("android26.0")]
    private void CreateNotificationChannelCore()
    {
        var manager = GetSystemService(NotificationService) as NotificationManager;
        if (manager is null)
            return;

        var channel = new NotificationChannel(ChannelId, "Vinh Khanh Tour GPS", NotificationImportance.Low)
        {
            Description = "Theo doi vi tri de kich hoat thuyet minh tu dong",
        };

        manager.CreateNotificationChannel(channel);
    }

    private Notification BuildNotification(string text)
    {
        var pendingIntent = PendingIntent.GetActivity(
            this,
            0,
            new Intent(this, typeof(MainActivity)),
            GetActivityPendingIntentFlags()) ?? throw new InvalidOperationException("Could not create notification pending intent.");

        var builder = new NotificationCompat.Builder(this, ChannelId);
        builder.SetContentTitle("Vinh Khanh Tour");
        builder.SetContentText(text);
        builder.SetSmallIcon(Resource.Drawable.abc_ab_share_pack_mtrl_alpha);
        builder.SetOngoing(true);
        builder.SetContentIntent(pendingIntent);

        return builder.Build() ?? throw new InvalidOperationException("Could not build foreground notification.");
    }

    private void UpdateNotification(string text)
    {
        var notificationManager = GetSystemService(NotificationService) as NotificationManager;
        notificationManager?.Notify(NotificationId, BuildNotification(text));
    }

    private void StartForegroundCompat(Notification notification)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(29))
        {
            StartForeground(NotificationId, notification, global::Android.Content.PM.ForegroundService.TypeLocation);
            return;
        }

        StartForeground(NotificationId, notification);
    }

    private static PendingIntentFlags GetActivityPendingIntentFlags()
    {
        var flags = PendingIntentFlags.UpdateCurrent;
        if (OperatingSystem.IsAndroidVersionAtLeast(23))
            flags |= PendingIntentFlags.Immutable;

        return flags;
    }

    public override void OnDestroy()
    {
        StopTracking();
        base.OnDestroy();
    }
}
