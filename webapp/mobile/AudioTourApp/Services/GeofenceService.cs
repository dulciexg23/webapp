using AudioTourApp.Models;
using AudioTourApp.Platforms.Android;

namespace AudioTourApp.Services;

/// <summary>
/// Geofence engine cho POI:
/// - Native geofence của Android để tiết kiệm pin
/// - Fallback Haversine để bắt trường hợp "đến gần điểm"
/// - Chống spam bằng debounce + cooldown + hysteresis khi ra khỏi vùng
/// </summary>
public class GeofenceService
{
    private readonly DatabaseService _db;
    private readonly NativeGeofenceService _nativeGeofence;
    private readonly object _stateLock = new();

    private const int CooldownMinutes = 5;
    private const int DebounceSeconds = 20;
    private const int GlobalDebounceSeconds = 30;
    private const double NearPointBufferMeters = 15;
    private const double ExitHysteresisMeters = 10;

    private readonly Dictionary<int, DateTime> _lastPlayedMap = new();
    private readonly Dictionary<int, DateTime> _lastTriggeredMap = new();
    private readonly Dictionary<int, bool> _insideTriggerZoneMap = new();
    private DateTime? _lastAnyTriggerAt;
    private DateTime? _suppressAutomaticTriggersUntil;

    public GeofenceService(DatabaseService db)
    {
        _db = db;

        var ctx = global::Android.App.Application.Context;
        _nativeGeofence = new NativeGeofenceService(ctx);

        GeofenceBroadcastReceiver.OnGeofenceEntered += async (poiIds, lat, lng) =>
        {
            if (poiIds.Count == 0)
                return;

            foreach (var poiId in poiIds)
                MarkInsideZone(poiId, true);

            var pois = (await Task.WhenAll(poiIds.Select(_db.GetPoiByIdAsync)))
                .Where(poi => poi != null)
                .Cast<Poi>()
                .ToList();

            if (pois.Count == 0)
                return;

            IEnumerable<Poi> orderedPois = pois.OrderBy(p => p.Priority).ThenBy(p => p.Id);
            if (lat.HasValue && lng.HasValue)
                orderedPois = OrderPoisForTriggerSelection(pois, lat.Value, lng.Value);

            foreach (var poi in orderedPois)
            {
                if (!TryAcceptTrigger(poi.Id))
                    continue;

                OnNativeGeofenceTriggered?.Invoke(poi);
                return;
            }
        };
    }

    public event Action<Poi>? OnNativeGeofenceTriggered;

    public async Task RegisterNativeGeofencesAsync()
    {
        var pois = await _db.GetAllPoisAsync();
        var regions = pois.Select(p => (p.Id, p.Lat, p.Lng, (float)p.Radius));
        await _nativeGeofence.RegisterGeofencesAsync(regions);
    }

    public Task UnregisterNativeGeofencesAsync() => _nativeGeofence.UnregisterAllAsync();

    public async Task<Poi?> CheckLocationAsync(double lat, double lng)
    {
        var pois = await _db.GetAllPoisAsync();
        var candidates = new List<(Poi poi, double distance)>();

        foreach (var poi in pois)
        {
            var distance = Haversine(lat, lng, poi.Lat, poi.Lng);
            var triggerDistance = GetEffectiveTriggerDistanceMeters(poi);
            var exitDistance = triggerDistance + ExitHysteresisMeters;
            var isInsideNow = distance <= triggerDistance;
            var wasInside = IsInsideZone(poi.Id);

            if (isInsideNow)
            {
                MarkInsideZone(poi.Id, true);

                // Chỉ xét trigger khi vừa mới đi vào vùng để tránh spam theo từng poll.
                if (!wasInside)
                    candidates.Add((poi, distance));

                continue;
            }

            // Chỉ reset trạng thái khi ra xa hơn một chút để tránh nhấp nháy ở rìa geofence.
            if (wasInside && distance > exitDistance)
                MarkInsideZone(poi.Id, false);
        }

        if (candidates.Count == 0)
            return null;

        foreach (var poi in OrderPoisForTriggerSelection(candidates.Select(x => x.poi), lat, lng))
        {
            if (!TryAcceptTrigger(poi.Id))
                continue;

            return poi;
        }

        return null;
    }

    public void ResetCooldown(int poiId)
    {
        lock (_stateLock)
        {
            _lastPlayedMap.Remove(poiId);
            _lastTriggeredMap.Remove(poiId);
            _insideTriggerZoneMap.Remove(poiId);
        }
    }

    public void ResetAllCooldowns()
    {
        lock (_stateLock)
        {
            _lastPlayedMap.Clear();
            _lastTriggeredMap.Clear();
            _insideTriggerZoneMap.Clear();
        }
    }

    public void SuppressAutomaticTriggers(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
            return;

        lock (_stateLock)
        {
            var candidate = DateTime.UtcNow.Add(duration);
            if (!_suppressAutomaticTriggersUntil.HasValue || candidate > _suppressAutomaticTriggersUntil.Value)
                _suppressAutomaticTriggersUntil = candidate;
        }
    }

    public static double GetEffectiveTriggerDistanceMeters(Poi poi)
    {
        var radius = poi.Radius > 0 ? poi.Radius : 30;
        return Math.Max(radius, Math.Min(radius + NearPointBufferMeters, radius * 1.5));
    }

    public static double Haversine(double lat1, double lng1, double lat2, double lng2)
    {
        const double earthRadiusMeters = 6371000;
        var dLat = ToRad(lat2 - lat1);
        var dLng = ToRad(lng2 - lng1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
              + Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2))
              * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);

        return earthRadiusMeters * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static double ToRad(double deg) => deg * Math.PI / 180;

    private static IEnumerable<Poi> OrderPoisForTriggerSelection(IEnumerable<Poi> pois, double lat, double lng)
    {
        return pois
            .Select(poi =>
            {
                var distance = Haversine(lat, lng, poi.Lat, poi.Lng);
                return new
                {
                    Poi = poi,
                    Distance = distance,
                    IsInsideActualRadius = distance <= GetActualRadiusMeters(poi)
                };
            })
            .OrderByDescending(x => x.IsInsideActualRadius)
            .ThenBy(x => x.Distance)
            .ThenBy(x => x.Poi.Priority)
            .ThenBy(x => x.Poi.Id)
            .Select(x => x.Poi);
    }

    private static double GetActualRadiusMeters(Poi poi)
    {
        return poi.Radius > 0 ? poi.Radius : 30;
    }

    private bool TryAcceptTrigger(int poiId)
    {
        lock (_stateLock)
        {
            var now = DateTime.UtcNow;

            if (_suppressAutomaticTriggersUntil.HasValue && now < _suppressAutomaticTriggersUntil.Value)
                return false;

            if (_lastAnyTriggerAt.HasValue &&
                now - _lastAnyTriggerAt.Value < TimeSpan.FromSeconds(GlobalDebounceSeconds))
            {
                return false;
            }

            if (_lastTriggeredMap.TryGetValue(poiId, out var lastTriggeredAt) &&
                now - lastTriggeredAt < TimeSpan.FromSeconds(DebounceSeconds))
            {
                return false;
            }

            if (_lastPlayedMap.TryGetValue(poiId, out var lastPlayedAt) &&
                now - lastPlayedAt < TimeSpan.FromMinutes(CooldownMinutes))
            {
                return false;
            }

            _lastTriggeredMap[poiId] = now;
            _lastPlayedMap[poiId] = now;
            _lastAnyTriggerAt = now;
            return true;
        }
    }

    private bool IsInsideZone(int poiId)
    {
        lock (_stateLock)
        {
            return _insideTriggerZoneMap.TryGetValue(poiId, out var inside) && inside;
        }
    }

    private void MarkInsideZone(int poiId, bool inside)
    {
        lock (_stateLock)
        {
            _insideTriggerZoneMap[poiId] = inside;
        }
    }
}
