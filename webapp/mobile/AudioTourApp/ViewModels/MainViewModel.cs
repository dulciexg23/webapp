using System.Text;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AudioTourApp.Models;
using AudioTourApp.Services;
using Microsoft.Maui.Controls;

namespace AudioTourApp.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private const double DefaultLat = 10.74920;
    private const double DefaultLng = 106.66830;

    private readonly GpsService _gps;
    private readonly NarrationService _narration;
    private readonly DatabaseService _db;
    private readonly ApiService _api;
    private readonly AudioCacheService _audioCache;
    private readonly QrService _qr;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private List<Poi> _allPois = [];
    private bool _isInitialized;
    private DatabaseService.OfflineSnapshot? _offlineSnapshot;
    private Location? _lastKnownLocation;
    private NarrationEvent? _lastNarrationEvent;

    [ObservableProperty]
    private bool _isTracking;

    [ObservableProperty]
    private string _statusText = "Sẵn sàng";

    [ObservableProperty]
    private string _currentPoiName = string.Empty;

    [ObservableProperty]
    private bool _isNarrating;

    [ObservableProperty]
    private bool _hasNarrationPreview;

    [ObservableProperty]
    private string _narrationBannerTitle = string.Empty;

    [ObservableProperty]
    private string _narrationBannerText = string.Empty;

    [ObservableProperty]
    private double _currentLat = DefaultLat;

    [ObservableProperty]
    private double _currentLng = DefaultLng;

    [ObservableProperty]
    private List<Poi> _nearbyPois = [];

    [ObservableProperty]
    private List<string> _nearbyPoiTags = [];

    [ObservableProperty]
    private string _selectedLanguage = "vi";

    [ObservableProperty]
    private int _poiOfflineCount;

    [ObservableProperty]
    private int _unsyncedHistoryCount;

    [ObservableProperty]
    private string _apiServerUrl = string.Empty;

    [ObservableProperty]
    private string _serverStatus = "Chưa kiểm tra";

    [ObservableProperty]
    private bool _isCheckingServer;

    [ObservableProperty]
    private List<NarrationHistory> _narrationHistory = [];

    [ObservableProperty]
    private HtmlWebViewSource _mapHtmlSource = new() { Html = "<html><body style='background:#f8fafc'></body></html>" };

    [ObservableProperty]
    private string _primaryActionText = "Đi bộ";

    public List<string> SupportedLanguages { get; } = ["vi", "en", "zh", "ko", "ja", "fr"];

    public MainViewModel(
        GpsService gps,
        NarrationService narration,
        DatabaseService db,
        ApiService api,
        AudioCacheService audioCache,
        QrService qr)
    {
        _gps = gps;
        _narration = narration;
        _db = db;
        _api = api;
        _audioCache = audioCache;
        _qr = qr;

        _gps.OnLocationUpdated += OnLocationUpdated;
        _gps.OnError += OnGpsError;
        _narration.OnNarrationStarted += OnNarrationStarted;
        _narration.OnNarrationFinished += OnNarrationFinished;
        _narration.OnAudioError += OnNarrationAudioError;

        ApiServerUrl = _api.GetSavedUrl();
    }

    public async Task InitializeAsync()
    {
        _offlineSnapshot = await _db.GetOfflineSnapshotAsync();
        await RefreshCountsAsync();

        if (!_isInitialized)
        {
            _isInitialized = true;
            if (PoiOfflineCount == 0)
            {
                try
                {
                    await SyncDataInternalAsync(showStatus: false);
                }
                catch
                {
                    StatusText = "Chưa đồng bộ được dữ liệu, đang dùng chế độ cục bộ";
                }
            }
        }

        await LoadLocalPoisAsync();
        await RefreshPoiPresentationAsync(CurrentLat, CurrentLng);
    }

    [RelayCommand]
    public void SetLanguage(string langCode)
    {
        if (!string.IsNullOrWhiteSpace(langCode))
            SelectedLanguage = langCode;
    }

    [RelayCommand]
    public async Task ToggleTrackingAsync()
    {
        if (!IsTracking)
        {
            StatusText = "Đang khởi động GPS...";
            _gps.SelectedLanguageCode = SelectedLanguage;
            await _gps.StartTrackingAsync();
            IsTracking = true;
            StatusText = "Đang theo dõi vị trí";
        }
        else
        {
            _gps.StopTracking();
            _narration.StopAll();
            IsTracking = false;
            StatusText = "Đã dừng GPS";
        }

        await RefreshPoiPresentationAsync(CurrentLat, CurrentLng);
    }

    [RelayCommand]
    public async Task SyncDataAsync()
    {
        await SyncDataInternalAsync(showStatus: true);
    }

    [RelayCommand]
    public async Task SyncHistoryAsync()
    {
        StatusText = "Dang dong bo lich su...";

        var pending = await _db.GetUnsyncedHistoryAsync();
        var restoredCount = 0;

        if (pending.Count == 0)
        {
            var serverHistory = await _api.FetchHistoryAsync(limit: 1);
            if (serverHistory.Count == 0)
            {
                pending = await _db.GetHistoryAsync(limit: 200);
                restoredCount = pending.Count;
            }
        }

        var syncedCount = 0;

        foreach (var item in pending)
        {
            if (!await _api.RecordHistoryAsync(item))
                continue;

            item.IsSynced = true;
            await _db.UpdateHistoryAsync(item);
            syncedCount++;
        }

        await RefreshCountsAsync();
        StatusText = syncedCount > 0
            ? restoredCount > 0
                ? $"Da phuc hoi {syncedCount} muc lich su len server"
                : $"Da dong bo {syncedCount} muc lich su"
            : "Khong co lich su can dong bo";
    }

    private async Task SyncDataInternalAsync(bool showStatus)
    {
        if (showStatus)
            StatusText = "Đang đồng bộ dữ liệu...";

        var pois = await _api.FetchPoisAsync();
        await _db.SyncPoisAsync(pois.Select(p => new Poi
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            Lat = p.Lat,
            Lng = p.Lng,
            Radius = p.Radius,
            Priority = p.Priority,
            QrCode = p.QrCode,
            TourId = p.TourId,
            IsActive = p.IsActive,
        }));

        foreach (var poi in pois)
        {
            var translations = await _api.FetchTranslationsAsync(poi.Id);
            await _db.SyncTranslationsAsync(translations.Select(t => new Translation
            {
                PoiId = t.PoiId,
                LanguageCode = t.LanguageCode,
                Title = t.Title,
                NarrativeText = t.NarrativeText,
            }));

            var audioFiles = await _api.FetchAudioFilesAsync(poi.Id);
            await _db.SyncAudioFilesAsync(audioFiles.Select(audioFile => new AudioFile
            {
                PoiId = audioFile.PoiId,
                LanguageCode = audioFile.LanguageCode,
                FileUrl = audioFile.FileUrl,
                DurationSeconds = audioFile.DurationSeconds,
            }));

            _ = Task.Run(() => CacheAudioFilesInBackgroundAsync(audioFiles));
        }

        _offlineSnapshot = await _db.GetOfflineSnapshotAsync();
        await RefreshCountsAsync();
        await LoadLocalPoisAsync();
        await RefreshPoiPresentationAsync(CurrentLat, CurrentLng);

        if (showStatus)
            StatusText = $"Đã đồng bộ {pois.Count} địa điểm";
    }

    [RelayCommand]
    public async Task ScanQrCodeAsync()
    {
        StatusText = "Đang mở camera quét QR...";

        var code = await _qr.ScanAsync();
        if (string.IsNullOrWhiteSpace(code))
        {
            StatusText = IsTracking ? "Đang theo dõi vị trí" : "Sẵn sàng";
            return;
        }

        var poi = await _db.GetPoiByQrCodeAsync(code);
        if (poi == null)
        {
            try
            {
                var apiPoi = await _api.FetchPoiByQrCodeAsync(code);
                if (apiPoi != null)
                {
                    poi = new Poi
                    {
                        Id = apiPoi.Id,
                        Name = apiPoi.Name,
                        Description = apiPoi.Description,
                        Lat = apiPoi.Lat,
                        Lng = apiPoi.Lng,
                        Radius = apiPoi.Radius,
                        Priority = apiPoi.Priority,
                        QrCode = apiPoi.QrCode,
                        TourId = apiPoi.TourId,
                        IsActive = apiPoi.IsActive,
                    };
                }
            }
            catch
            {
            }
        }

        if (poi == null)
        {
            StatusText = $"Không tìm thấy mã QR: {code}";
            return;
        }

        _gps.SuppressAutomaticTriggers(TimeSpan.FromSeconds(25));
        CurrentLat = poi.Lat;
        CurrentLng = poi.Lng;
        await RefreshPoiPresentationAsync(CurrentLat, CurrentLng);

        StatusText = $"Đang phát qua QR: {poi.Name}";
        await _narration.EnqueueAsync(new NarrationEvent
        {
            Poi = poi,
            LanguageCode = SelectedLanguage,
            TriggerType = TriggerType.Qr,
        });
    }

    [RelayCommand]
    public async Task ReplayLastNarrationAsync()
    {
        if (_lastNarrationEvent is null)
            return;

        _gps.SuppressAutomaticTriggers(TimeSpan.FromSeconds(25));
        StatusText = $"Dang phat lai: {_lastNarrationEvent.Poi.Name}";

        await _narration.EnqueueAsync(new NarrationEvent
        {
            Poi = _lastNarrationEvent.Poi,
            LanguageCode = _lastNarrationEvent.LanguageCode,
            TriggerType = TriggerType.Manual,
        });
    }

    [RelayCommand]
    public async Task SaveApiUrlAsync()
    {
        var url = ApiServerUrl?.Trim();
        if (string.IsNullOrEmpty(url))
            return;

        _api.SetBaseUrl(url);
        ApiServerUrl = _api.GetSavedUrl();
        StatusText = "Đã lưu URL server";
        await CheckServerAsync();
    }

    [RelayCommand]
    public async Task CheckServerAsync()
    {
        IsCheckingServer = true;
        ServerStatus = "Đang kiểm tra...";
        try
        {
            var ok = await _api.CheckHealthAsync();
            ServerStatus = ok ? "Kết nối OK" : "Không phản hồi";
        }
        catch (Exception ex)
        {
            ServerStatus = $"Lỗi: {ex.Message.Split('\n')[0]}";
        }
        finally
        {
            IsCheckingServer = false;
        }
    }

    [RelayCommand]
    public void ResetApiUrlToDefault()
    {
        ApiServerUrl = ApiService.DefaultBaseUrl;
    }

    private async Task RefreshCountsAsync()
    {
        PoiOfflineCount = await _db.CountPoisAsync();
        UnsyncedHistoryCount = await _db.CountUnsyncedHistoryAsync();
        NarrationHistory = await _db.GetHistoryAsync();
    }

    private async Task LoadLocalPoisAsync()
    {
        _allPois = await _db.GetAllPoisAsync();
    }

    private async Task CacheAudioFilesInBackgroundAsync(IEnumerable<ApiAudioFile> audioFiles)
    {
        foreach (var audioFile in audioFiles)
        {
            try
            {
                var resolvedPath = await _audioCache.CacheAudioAsync(
                    audioFile.PoiId,
                    audioFile.LanguageCode,
                    audioFile.FileUrl);

                if (resolvedPath == audioFile.FileUrl)
                    continue;

                await _db.SyncAudioFilesAsync(
                [
                    new AudioFile
                    {
                        PoiId = audioFile.PoiId,
                        LanguageCode = audioFile.LanguageCode,
                        FileUrl = resolvedPath,
                        DurationSeconds = audioFile.DurationSeconds,
                    },
                ]);

                Debug.WriteLine($"[MainViewModel] Cached audio for poi={audioFile.PoiId} lang={audioFile.LanguageCode}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MainViewModel] CacheAudioFilesInBackgroundAsync failed for poi={audioFile.PoiId}: {ex}");
            }
        }
    }

    private async Task RefreshPoiPresentationAsync(double lat, double lng)
    {
        await _refreshLock.WaitAsync();
        try
        {
            if (_allPois.Count == 0)
                _allPois = await _db.GetAllPoisAsync();

            var orderedPois = _allPois
                .Select(p => new
                {
                    Poi = p,
                    Distance = Math.Round(GeofenceService.Haversine(lat, lng, p.Lat, p.Lng)),
                })
                .OrderBy(x => x.Distance)
                .ThenBy(x => x.Poi.Priority)
                .ToList();

            NearbyPois = orderedPois.Take(4).Select(x => x.Poi).ToList();
            NearbyPoiTags = orderedPois.Take(4)
                .Select(x => $"{ShortName(x.Poi.Name)} {x.Distance:0}m")
                .ToList();

            MapHtmlSource = new HtmlWebViewSource
            {
                Html = BuildEnhancedMapHtml(lat, lng, orderedPois.Select(x => (x.Poi, x.Distance)).ToList()),
            };
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private static string BuildMapHtml(double lat, double lng, List<(Poi poi, double distance)> pois)
    {
        var latText = lat.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var lngText = lng.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var sb = new StringBuilder();
        foreach (var (poi, distance) in pois.Take(24))
        {
            var poiLat = poi.Lat.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var poiLng = poi.Lng.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var poiRadius = poi.Radius.ToString(System.Globalization.CultureInfo.InvariantCulture);

            sb.AppendLine("L.circle([" + poiLat + ", " + poiLng + "], {");
            sb.AppendLine("    radius: " + poiRadius + ",");
            sb.AppendLine("    color: '#ef4444',");
            sb.AppendLine("    fillColor: '#fb923c',");
            sb.AppendLine("    fillOpacity: 0.15,");
            sb.AppendLine("    weight: 2");
            sb.AppendLine("}).addTo(map);");
            sb.AppendLine();
            sb.AppendLine("L.marker([" + poiLat + ", " + poiLng + "], {");
            sb.AppendLine("    icon: redIcon");
            sb.AppendLine(
                "}).addTo(map).bindPopup('" +
                EscapeJs(poi.Name) +
                " · " +
                distance.ToString("0", System.Globalization.CultureInfo.InvariantCulture) +
                "m');");
        }

        var template = """
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no" />
            <link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css" />
            <style>
                html, body, #map { height: 100%; margin: 0; padding: 0; }
                body { font-family: Arial, sans-serif; background: #f8fafc; }
                .leaflet-control-attribution { font-size: 9px; }
            </style>
        </head>
        <body>
            <div id="map"></div>
            <script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
            <script>
                const map = L.map('map', { zoomControl: true }).setView([__LAT__, __LNG__], 17);
                L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
                    maxZoom: 19,
                    attribution: '&copy; OpenStreetMap'
                }).addTo(map);

                const redIcon = L.divIcon({
                    html: '<div style="width:18px;height:18px;background:#fff;border-radius:50%;border:3px solid #dc2626;box-shadow:0 2px 8px rgba(0,0,0,0.25)"></div>',
                    className: '',
                    iconSize: [18, 18],
                    iconAnchor: [9, 9]
                });

                const userIcon = L.divIcon({
                    html: '<div style="width:18px;height:18px;background:#2563eb;border-radius:50%;border:3px solid white;box-shadow:0 2px 8px rgba(0,0,0,0.28)"></div>',
                    className: '',
                    iconSize: [18, 18],
                    iconAnchor: [9, 9]
                });

                L.marker([__LAT__, __LNG__], { icon: userIcon })
                    .addTo(map)
                    .bindPopup('Vị trí hiện tại');

                __POI_MARKERS__
            </script>
        </body>
        </html>
        """;

        return template
            .Replace("__LAT__", latText)
            .Replace("__LNG__", lngText)
            .Replace("__POI_MARKERS__", sb.ToString());
    }

    private static string EscapeJs(string value)
        => value.Replace("\\", "\\\\").Replace("'", "\\'");

    private static string BuildEnhancedMapHtml(double lat, double lng, List<(Poi poi, double distance)> pois)
    {
        var latText = lat.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var lngText = lng.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var highlightPoi = pois.OrderBy(x => x.distance).ThenBy(x => x.poi.Priority).FirstOrDefault();
        var markers = new StringBuilder();

        foreach (var (poi, distance) in pois.Take(24))
        {
            var poiLat = poi.Lat.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var poiLng = poi.Lng.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var poiRadius = poi.Radius.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var isPrimary = poi.Id == highlightPoi.poi?.Id;
            var accent = isPrimary ? "#f97316" : "#fb7185";
            var fill = isPrimary ? "#fdba74" : "#fecdd3";

            markers.AppendLine("L.circle([" + poiLat + ", " + poiLng + "], {");
            markers.AppendLine("  radius: " + poiRadius + ",");
            markers.AppendLine("  color: '" + accent + "',");
            markers.AppendLine("  fillColor: '" + fill + "',");
            markers.AppendLine("  fillOpacity: 0.18,");
            markers.AppendLine("  weight: " + (isPrimary ? "3" : "2"));
            markers.AppendLine("}).addTo(map);");
            markers.AppendLine("L.marker([" + poiLat + ", " + poiLng + "], { icon: " + (isPrimary ? "highlightIcon" : "poiIcon") + " })");
            markers.AppendLine("  .addTo(map)");
            markers.AppendLine("  .bindPopup('" + EscapeJs($"{poi.Name} · {distance:0}m") + "');");
        }

        return """
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no" />
            <link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css" />
            <style>
                html, body, #map { height: 100%; margin: 0; padding: 0; }
                body {
                    font-family: Arial, sans-serif;
                    background:
                        radial-gradient(circle at top, rgba(251,191,36,0.28), transparent 36%),
                        linear-gradient(180deg, #fffaf2 0%, #f8fafc 55%, #eef2ff 100%);
                }
                #map { filter: saturate(1.06) contrast(1.02); }
                .leaflet-control-attribution {
                    font-size: 9px;
                    background: rgba(255,255,255,0.78);
                    border-radius: 999px;
                    padding: 0 6px;
                }
                .leaflet-control-zoom a {
                    border-radius: 14px !important;
                    border: 1px solid rgba(15,23,42,0.08) !important;
                    box-shadow: 0 10px 24px rgba(15,23,42,0.12);
                }
                .map-overlay {
                    position: absolute;
                    top: 14px;
                    left: 14px;
                    right: 14px;
                    z-index: 999;
                    display: flex;
                    justify-content: space-between;
                    gap: 12px;
                }
                .map-card {
                    background: rgba(255,255,255,0.8);
                    backdrop-filter: blur(16px);
                    border: 1px solid rgba(255,255,255,0.72);
                    border-radius: 18px;
                    box-shadow: 0 18px 40px rgba(15,23,42,0.14);
                    padding: 10px 12px;
                    color: #0f172a;
                }
                .map-title {
                    color: #f97316;
                    font-size: 12px;
                    font-weight: 800;
                    letter-spacing: 0.08em;
                    text-transform: uppercase;
                }
                .map-subtitle {
                    margin-top: 4px;
                    font-size: 13px;
                    font-weight: 700;
                }
                .map-kicker {
                    margin-top: 4px;
                    color: #64748b;
                    font-size: 11px;
                }
                .pulse {
                    width: 22px;
                    height: 22px;
                    position: relative;
                }
                .pulse::before,
                .pulse::after {
                    content: '';
                    position: absolute;
                    inset: 0;
                    border-radius: 999px;
                }
                .pulse::before {
                    background: rgba(59,130,246,0.24);
                    animation: pulse 2.2s ease-out infinite;
                }
                .pulse::after {
                    inset: 4px;
                    background: #2563eb;
                    border: 3px solid white;
                    box-shadow: 0 10px 24px rgba(37,99,235,0.38);
                }
                @keyframes pulse {
                    0% { transform: scale(0.9); opacity: 1; }
                    100% { transform: scale(2.2); opacity: 0; }
                }
            </style>
        </head>
        <body>
            <div class="map-overlay">
                <div class="map-card">
                    <div class="map-title">GPS Live</div>
                    <div class="map-subtitle">Vi tri hien tai</div>
                    <div class="map-kicker">Theo doi geofence va audio tu dong</div>
                </div>
                <div class="map-card">
                    <div class="map-title">POI gan nhat</div>
                    <div class="map-subtitle">__HIGHLIGHT_NAME__</div>
                    <div class="map-kicker">__HIGHLIGHT_DISTANCE__</div>
                </div>
            </div>
            <div id="map"></div>
            <script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
            <script>
                const map = L.map('map', { zoomControl: true }).setView([__LAT__, __LNG__], 17);
                L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
                    maxZoom: 19,
                    attribution: '&copy; OpenStreetMap'
                }).addTo(map);

                const poiIcon = L.divIcon({
                    html: '<div style="width:18px;height:18px;background:#fff;border-radius:50%;border:3px solid #fb7185;box-shadow:0 10px 24px rgba(244,63,94,0.28)"></div>',
                    className: '',
                    iconSize: [18, 18],
                    iconAnchor: [9, 9]
                });

                const highlightIcon = L.divIcon({
                    html: '<div style="width:22px;height:22px;background:#fff;border-radius:50%;border:4px solid #f97316;box-shadow:0 14px 30px rgba(249,115,22,0.35)"></div>',
                    className: '',
                    iconSize: [22, 22],
                    iconAnchor: [11, 11]
                });

                const userIcon = L.divIcon({
                    html: '<div class="pulse"></div>',
                    className: '',
                    iconSize: [22, 22],
                    iconAnchor: [11, 11]
                });

                L.marker([__LAT__, __LNG__], { icon: userIcon })
                    .addTo(map)
                    .bindPopup('Vi tri hien tai');

                __POI_MARKERS__
            </script>
        </body>
        </html>
        """
            .Replace("__LAT__", latText)
            .Replace("__LNG__", lngText)
            .Replace("__HIGHLIGHT_NAME__", EscapeHtml(highlightPoi.poi?.Name ?? "Chua co du lieu"))
            .Replace("__HIGHLIGHT_DISTANCE__", highlightPoi.poi == null ? "Chua co POI gan ban" : $"{highlightPoi.distance:0}m · uu tien {highlightPoi.poi.Priority}")
            .Replace("__POI_MARKERS__", markers.ToString());
    }

    private static string EscapeHtml(string value)
        => value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private static string ShortName(string value)
    {
        var words = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length <= 2 ? value : string.Join(' ', words.Take(2));
    }

    private void OnLocationUpdated(Location location)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            _lastKnownLocation = location;

            if (IsNarrating)
                return;

            CurrentLat = Math.Round(location.Latitude, 6);
            CurrentLng = Math.Round(location.Longitude, 6);
            await RefreshPoiPresentationAsync(CurrentLat, CurrentLng);
        });
    }

    private void OnGpsError(string error)
    {
        MainThread.BeginInvokeOnMainThread(() => StatusText = error);
    }

    private void OnNarrationStarted(NarrationEvent evt)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            CurrentPoiName = evt.Poi.Name;
            CurrentLat = evt.Poi.Lat;
            CurrentLng = evt.Poi.Lng;
            _lastNarrationEvent = evt;
            IsNarrating = true;
            HasNarrationPreview = true;
            NarrationBannerTitle = evt.TriggerType == TriggerType.Qr
                ? $"QR dang phat: {evt.Poi.Name}"
                : $"Dang thuyet minh: {evt.Poi.Name}";
            NarrationBannerText = "Dang tai noi dung thuyet minh...";
            var translation = await _db.GetTranslationAsync(evt.Poi.Id, evt.LanguageCode);
            if (!string.IsNullOrWhiteSpace(translation?.NarrativeText))
            {
                var preview = translation.NarrativeText.Trim();
                NarrationBannerText = preview.Length > 140
                    ? preview[..140] + "..."
                    : preview;
            }
            else
            {
                NarrationBannerText = "Khong tim thay transcript local. App van thu phat audio hoac TTS.";
            }
            StatusText = $"Đang thuyết minh: {evt.Poi.Name}";
            await RefreshPoiPresentationAsync(CurrentLat, CurrentLng);
        });
    }

    private void OnNarrationFinished(NarrationEvent evt)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            CurrentPoiName = string.Empty;
            IsNarrating = false;
            if (IsTracking && _lastKnownLocation != null)
            {
                CurrentLat = Math.Round(_lastKnownLocation.Latitude, 6);
                CurrentLng = Math.Round(_lastKnownLocation.Longitude, 6);
                await RefreshPoiPresentationAsync(CurrentLat, CurrentLng);
            }
            StatusText = IsTracking ? "Đang theo dõi vị trí" : "Sẵn sàng";
        });
    }

    private void OnNarrationAudioError(string error)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            HasNarrationPreview = true;
            NarrationBannerTitle = "Audio error";
            NarrationBannerText = error;
            StatusText = error;
        });
    }

    partial void OnSelectedLanguageChanged(string value)
    {
        _gps.SelectedLanguageCode = value;
    }

    partial void OnIsTrackingChanged(bool value)
    {
        PrimaryActionText = value ? "Dừng GPS" : "Đi bộ";
    }
}
