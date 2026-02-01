using Android.Content;
using AudioTourApp.Models;
using AudioTourApp.Platforms.Android;

namespace AudioTourApp.Services;

public class GpsService
{
    private readonly GeofenceService _geofence;
    private readonly NarrationService _narration;
    private bool _isTracking;

    public event Action<Location>? OnLocationUpdated;
    public event Action<string>? OnError;

    public string SelectedLanguageCode { get; set; } = "vi";

    private BroadcastListenerReceiver? _receiver;

    public GpsService(GeofenceService geofence, NarrationService narration)
    {
        _geofence = geofence;
        _narration = narration;

        _geofence.OnNativeGeofenceTriggered += async poi =>
        {
            await _narration.EnqueueAsync(new NarrationEvent
            {
                Poi = poi,
                LanguageCode = SelectedLanguageCode,
                TriggerType = TriggerType.Gps,
            });
        };
    }

    public bool IsTracking => _isTracking;

    public void SuppressAutomaticTriggers(TimeSpan duration)
        => _geofence.SuppressAutomaticTriggers(duration);

    public async Task StartTrackingAsync()
    {
        if (_isTracking)
            return;

        var status = await CheckAndRequestPermissionsAsync();
        if (status != PermissionStatus.Granted)
        {
            OnError?.Invoke("Can cap quyen truy cap vi tri de su dung tinh nang GPS");
            return;
        }

        _isTracking = true;
        await StartAndroidTrackingAsync();
        await _geofence.RegisterNativeGeofencesAsync();
    }

    private async Task StartAndroidTrackingAsync()
    {
        var backgroundStatus = await Permissions.CheckStatusAsync<Permissions.LocationAlways>();
        if (backgroundStatus != PermissionStatus.Granted)
            backgroundStatus = await Permissions.RequestAsync<Permissions.LocationAlways>();

        var context = global::Android.App.Application.Context;
        var intent = new Intent(context, typeof(LocationForegroundService));
        intent.SetAction(LocationForegroundService.ActionStart);

        if (OperatingSystem.IsAndroidVersionAtLeast(26))
            context.StartForegroundService(intent);
        else
            context.StartService(intent);

        _receiver = new BroadcastListenerReceiver(async (lat, lng) =>
        {
            var location = new Location { Latitude = lat, Longitude = lng };
            OnLocationUpdated?.Invoke(location);

            var poi = await _geofence.CheckLocationAsync(lat, lng);
            if (poi != null)
            {
                await _narration.EnqueueAsync(new NarrationEvent
                {
                    Poi = poi,
                    LanguageCode = SelectedLanguageCode,
                    TriggerType = TriggerType.Gps,
                });
            }
        });

        RegisterLocationReceiver(context, _receiver);
    }

    private static void RegisterLocationReceiver(Context context, BroadcastReceiver receiver)
    {
        var filter = new IntentFilter("LOCATION_UPDATE");
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
            context.RegisterReceiver(receiver, filter, ReceiverFlags.NotExported);
        else
            context.RegisterReceiver(receiver, filter);
    }

    private class BroadcastListenerReceiver : BroadcastReceiver
    {
        private readonly Func<double, double, Task> _onLocation;

        public BroadcastListenerReceiver(Func<double, double, Task> onLocation)
        {
            _onLocation = onLocation;
        }

        public override void OnReceive(Context? context, Intent? intent)
        {
            var lat = intent?.GetDoubleExtra("lat", 0) ?? 0;
            var lng = intent?.GetDoubleExtra("lng", 0) ?? 0;
            if (lat != 0 || lng != 0)
                _ = _onLocation(lat, lng);
        }
    }

    public void StopTracking()
    {
        _isTracking = false;
        _ = _geofence.UnregisterNativeGeofencesAsync();

        var context = global::Android.App.Application.Context;
        if (_receiver != null)
        {
            context.UnregisterReceiver(_receiver);
            _receiver = null;
        }

        var stopIntent = new Intent(context, typeof(LocationForegroundService));
        stopIntent.SetAction(LocationForegroundService.ActionStop);
        context.StartService(stopIntent);
    }

    private static async Task<PermissionStatus> CheckAndRequestPermissionsAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (status == PermissionStatus.Granted)
            return status;

        return await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
    }
}
