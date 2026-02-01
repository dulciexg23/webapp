using Android.App;
using Android.Content;
using Android.Gms.Extensions;
using Android.Gms.Location;
using System.Diagnostics;

namespace AudioTourApp.Platforms.Android;

public class NativeGeofenceService
{
    private readonly Context _context;
    private readonly IGeofencingClient _client;

    private const int PendingIntentRequestCode = 3201;
    private const int NotificationResponsivenessMs = 5_000;

    public NativeGeofenceService(Context context)
    {
        _context = context.ApplicationContext ?? context;
        _client = LocationServices.GetGeofencingClient(_context);
    }

    public async Task RegisterGeofencesAsync(IEnumerable<(int id, double lat, double lng, float radiusMeters)> pois)
    {
        var geofences = pois
            .Select(poi => BuildGeofence(poi.id, poi.lat, poi.lng, poi.radiusMeters))
            .Where(geofence => geofence != null)
            .Cast<IGeofence>()
            .ToList();

        if (geofences.Count == 0)
            return;

        try
        {
            await UnregisterAllAsync();

            var request = new GeofencingRequest.Builder()
                .SetInitialTrigger(GeofencingRequest.InitialTriggerEnter)
                .AddGeofences(geofences)
                .Build();

            await _client.AddGeofences(request, CreatePendingIntent());
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[NativeGeofenceService] RegisterGeofencesAsync failed: {ex}");
        }
    }

    public async Task UnregisterAllAsync()
    {
        try
        {
            await _client.RemoveGeofences(CreatePendingIntent());
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[NativeGeofenceService] UnregisterAllAsync failed: {ex}");
        }
    }

    private IGeofence? BuildGeofence(int poiId, double lat, double lng, float radiusMeters)
    {
        if (poiId <= 0)
            return null;

        var effectiveRadius = radiusMeters > 0 ? radiusMeters : 30f;

        return new GeofenceBuilder()
            .SetRequestId(poiId.ToString())
            .SetCircularRegion(lat, lng, effectiveRadius)
            .SetTransitionTypes(Geofence.GeofenceTransitionEnter)
            .SetNotificationResponsiveness(NotificationResponsivenessMs)
            .SetExpirationDuration(Geofence.NeverExpire)
            .Build();
    }

    private PendingIntent CreatePendingIntent()
    {
        var intent = new Intent(_context, typeof(GeofenceBroadcastReceiver));
        intent.SetAction("com.vinhkhanh.audiotour.GEOFENCE_EVENT");

        var pendingIntent = PendingIntent.GetBroadcast(
            _context,
            PendingIntentRequestCode,
            intent,
            GetBroadcastPendingIntentFlags());

        return pendingIntent ?? throw new InvalidOperationException("Could not create geofence pending intent.");
    }

    private static PendingIntentFlags GetBroadcastPendingIntentFlags()
    {
        var flags = PendingIntentFlags.UpdateCurrent;
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
            flags |= PendingIntentFlags.Mutable;

        return flags;
    }
}

[BroadcastReceiver(Enabled = true, Exported = false)]
public class GeofenceBroadcastReceiver : BroadcastReceiver
{
    public static event Action<IReadOnlyList<int>, double?, double?>? OnGeofenceEntered;

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (intent == null)
            return;

        var geofencingEvent = GeofencingEvent.FromIntent(intent);
        if (geofencingEvent == null || geofencingEvent.HasError)
            return;

        if (geofencingEvent.GeofenceTransition != Geofence.GeofenceTransitionEnter)
            return;

        var triggeringGeofences = geofencingEvent.TriggeringGeofences;
        if (triggeringGeofences == null)
            return;

        var poiIds = triggeringGeofences
            .OfType<IGeofence>()
            .Select(geofence => int.TryParse(geofence.RequestId, out var poiId) ? poiId : 0)
            .Where(poiId => poiId > 0)
            .Distinct()
            .ToList();

        if (poiIds.Count == 0)
            return;

        var triggeringLocation = geofencingEvent.TriggeringLocation;
        var lat = triggeringLocation?.Latitude;
        var lng = triggeringLocation?.Longitude;

        OnGeofenceEntered?.Invoke(poiIds, lat, lng);
    }
}
