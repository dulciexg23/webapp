using System.Net.Http.Json;
using AudioTourApp.Models;

namespace AudioTourApp.Services;

/// <summary>
/// REST client for the backend API. The base URL is stored in Preferences
/// so it can be changed in Settings without rebuilding the app.
///
/// Default URLs:
///   - Android emulator: http://10.0.2.2:18080/api
///   - Real device/dev host: https://your-domain/api
///   - Production: https://your-deployed-domain/api
/// </summary>
public class ApiService
{
    public const string LegacyEmulatorBaseUrl = "http://10.0.2.2:8080/api";
    public const string LegacyShortEmulatorBaseUrl = "http://10.0.2.2/api";
    public const string EmulatorBaseUrl = "http://10.0.2.2:18080/api";
    public const string DefaultBaseUrl = EmulatorBaseUrl;

    private const string PrefKey = "ApiBaseUrl";

    private HttpClient _http;

    public ApiService()
    {
        _http = BuildClient(GetSavedUrl());
    }

    public string GetSavedUrl()
    {
        var saved = Preferences.Get(PrefKey, DefaultBaseUrl);

        if (saved == LegacyEmulatorBaseUrl || saved == LegacyShortEmulatorBaseUrl)
        {
            Preferences.Set(PrefKey, DefaultBaseUrl);
            return DefaultBaseUrl;
        }

        return saved;
    }

    public void SetBaseUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        url = url.TrimEnd('/');
        Preferences.Set(PrefKey, url);
        _http = BuildClient(url);
    }

    private static HttpClient BuildClient(string baseUrl)
        => new HttpClient
        {
            BaseAddress = new Uri(baseUrl + "/"),
            Timeout = TimeSpan.FromSeconds(30),
        };

    public async Task<List<ApiPoi>> FetchPoisAsync(int? tourId = null)
    {
        var url = tourId.HasValue ? $"pois?tourId={tourId}" : "pois";
        return await _http.GetFromJsonAsync<List<ApiPoi>>(url) ?? [];
    }

    public async Task<List<ApiTranslation>> FetchTranslationsAsync(int poiId)
        => await _http.GetFromJsonAsync<List<ApiTranslation>>($"translations?poiId={poiId}") ?? [];

    public async Task<List<ApiAudioFile>> FetchAudioFilesAsync(int poiId)
        => await _http.GetFromJsonAsync<List<ApiAudioFile>>($"audio?poiId={poiId}") ?? [];

    public async Task<List<ApiNearbyPoi>> FetchNearbyPoisAsync(
        double lat,
        double lng,
        double radius = 50,
        string lang = "vi")
        => await _http.GetFromJsonAsync<List<ApiNearbyPoi>>(
            $"pois/nearby?lat={lat}&lng={lng}&radius={radius}&languageCode={lang}") ?? [];

    public async Task<ApiPoiDetail?> FetchPoiByQrCodeAsync(string qrCode)
    {
        var resp = await _http.GetAsync($"pois/qr/{qrCode}");
        if (!resp.IsSuccessStatusCode) return null;
        return await resp.Content.ReadFromJsonAsync<ApiPoiDetail>();
    }

    public async Task<List<ApiTour>> FetchToursAsync()
        => await _http.GetFromJsonAsync<List<ApiTour>>("tours") ?? [];

    public async Task<List<ApiLanguage>> FetchLanguagesAsync()
        => await _http.GetFromJsonAsync<List<ApiLanguage>>("languages") ?? [];

    public async Task<bool> CheckHealthAsync()
    {
        try
        {
            var resp = await _http.GetAsync("health");
            return resp.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> RecordHistoryAsync(NarrationHistory history)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("history", new
            {
                poiId = history.PoiId,
                languageCode = history.LanguageCode,
                triggerType = history.TriggerType,
                listenDurationSeconds = history.ListenDurationSeconds,
                sessionId = history.SessionId,
                deviceId = history.DeviceId,
            });

            return response.IsSuccessStatusCode;
        }
        catch
        {
            // Ignore network errors when posting history.
            return false;
        }
    }

    public async Task<List<ApiHistoryItem>> FetchHistoryAsync(int limit = 10)
    {
        try
        {
            return await _http.GetFromJsonAsync<List<ApiHistoryItem>>($"history?limit={limit}") ?? [];
        }
        catch
        {
            return [];
        }
    }
}

public record ApiPoi(
    int Id,
    string Name,
    string? Description,
    double Lat,
    double Lng,
    double Radius,
    int Priority,
    string? QrCode,
    int? TourId,
    bool IsActive);

public record ApiPoiDetail(
    int Id,
    string Name,
    string? Description,
    double Lat,
    double Lng,
    double Radius,
    int Priority,
    string? QrCode,
    int? TourId,
    bool IsActive,
    List<ApiTranslation> Translations,
    List<ApiAudioFile> AudioFiles);

public record ApiNearbyPoi(
    int Id,
    string Name,
    double Lat,
    double Lng,
    double Distance,
    string? NarrativeText,
    string? AudioUrl);

public record ApiTranslation(
    int Id,
    int PoiId,
    string LanguageCode,
    string? Title,
    string NarrativeText);

public record ApiAudioFile(
    int Id,
    int PoiId,
    string LanguageCode,
    string FileUrl,
    int? DurationSeconds);

public record ApiTour(
    int Id,
    string Name,
    string? Description,
    string StreetName,
    bool IsActive,
    int TotalPois);

public record ApiLanguage(
    string Code,
    string Name,
    string NativeName,
    bool IsActive);

public record ApiHistoryItem(
    int Id,
    int PoiId,
    string LanguageCode,
    string TriggerType,
    int? ListenDurationSeconds,
    string? SessionId,
    string? DeviceId,
    DateTime CreatedAt,
    string? Name);
