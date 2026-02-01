namespace VinhKhanhApi.Models;

public class Tour
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string StreetName { get; set; } = "";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int TotalPois { get; set; }
}

public class Poi
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public float Lat { get; set; }
    public float Lng { get; set; }
    public float Radius { get; set; }
    public int Priority { get; set; }
    public string? QrCode { get; set; }
    public int? TourId { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class Language
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string NativeName { get; set; } = "";
    public bool IsActive { get; set; }
}

public class Translation
{
    public int Id { get; set; }
    public int PoiId { get; set; }
    public string LanguageCode { get; set; } = "";
    public string? Title { get; set; }
    public string NarrativeText { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class AudioFile
{
    public int Id { get; set; }
    public int PoiId { get; set; }
    public string LanguageCode { get; set; } = "";
    public string FileUrl { get; set; } = "";
    public int? DurationSeconds { get; set; }
    public int? FileSize { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class History
{
    public int Id { get; set; }
    public int PoiId { get; set; }
    public string LanguageCode { get; set; } = "";
    public string TriggerType { get; set; } = "";
    public int? ListenDurationSeconds { get; set; }
    public string? SessionId { get; set; }
    public string? DeviceId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PoiStat
{
    public int PoiId { get; set; }
    public string PoiName { get; set; } = "";
    public int TotalPlays { get; set; }
    public double? AvgListenDuration { get; set; }
}

public class AnalyticsSummaryResponse
{
    public int TotalPois { get; set; }
    public int TotalPlays { get; set; }
    public int TotalTours { get; set; }
    public int TotalAudioFiles { get; set; }
    public string? TopLanguage { get; set; }
    public double AvgListenDuration { get; set; }
    public int TotalPlaysToday { get; set; }
    public int GpsPlays { get; set; }
    public int QrPlays { get; set; }
    public int ManualPlays { get; set; }
    public int PoisWithAudio { get; set; }
    public double AudioCoverageRate { get; set; }
}

public class AnalyticsBreakdownItem
{
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public int Total { get; set; }
}

public class AnalyticsTrendPoint
{
    public string Date { get; set; } = "";
    public string Label { get; set; } = "";
    public int TotalPlays { get; set; }
}

public class AudioCoverageStat
{
    public string LanguageCode { get; set; } = "";
    public string Label { get; set; } = "";
    public int TotalFiles { get; set; }
    public int UniquePois { get; set; }
}

public class HistoryListItem : History
{
    public string? Name { get; set; }
}

public class AnalyticsOverviewResponse
{
    public AnalyticsSummaryResponse Summary { get; set; } = new();
    public List<AnalyticsTrendPoint> PlaysByDay { get; set; } = [];
    public List<AnalyticsBreakdownItem> TriggerBreakdown { get; set; } = [];
    public List<AnalyticsBreakdownItem> LanguageBreakdown { get; set; } = [];
    public List<AudioCoverageStat> AudioCoverage { get; set; } = [];
    public List<PoiStat> TopPois { get; set; } = [];
    public List<HistoryListItem> RecentHistory { get; set; } = [];
}

public record CreateTourRequest(string Name, string? Description, string StreetName);
public record UpdateTourRequest(string? Name, string? Description, string? StreetName, bool? IsActive);

public record CreatePoiRequest(string Name, string? Description, float Lat, float Lng,
    float Radius, int Priority, string? QrCode, int? TourId, bool IsActive = true);
public record UpdatePoiRequest(string? Name, string? Description, float? Lat, float? Lng,
    float? Radius, int? Priority, string? QrCode, int? TourId, bool? IsActive);

public record CreateTranslationRequest(int PoiId, string LanguageCode, string? Title, string NarrativeText);
public record UpdateTranslationRequest(string? Title, string? NarrativeText);
public record PatchTranslationRequest(string NarrativeText);

public record CreateAudioRequest(int PoiId, string LanguageCode, string FileUrl,
    int? DurationSeconds, int? FileSize);

public record CreateHistoryRequest(int PoiId, string LanguageCode, string TriggerType,
    int? ListenDurationSeconds, string? SessionId, string? DeviceId);
