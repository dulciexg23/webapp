using SQLite;

namespace AudioTourApp.Models;

/// <summary>
/// Điểm thuyết minh (Point of Interest)
/// Lưu trữ cục bộ trong SQLite để hoạt động offline
/// </summary>
[Table("pois")]
public class Poi
{
    [PrimaryKey]
    public int Id { get; set; }

    [NotNull]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Vĩ độ</summary>
    [NotNull]
    public double Lat { get; set; }

    /// <summary>Kinh độ</summary>
    [NotNull]
    public double Lng { get; set; }

    /// <summary>Bán kính geofence (mét)</summary>
    public double Radius { get; set; } = 30;

    /// <summary>Độ ưu tiên phát thuyết minh (1 = cao nhất)</summary>
    public int Priority { get; set; } = 5;

    /// <summary>Mã QR để kích hoạt nội dung</summary>
    public string? QrCode { get; set; }

    public int? TourId { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Thời điểm phát thuyết minh lần cuối (chống spam)</summary>
    [Ignore]
    public DateTime? LastPlayedAt { get; set; }
}

/// <summary>Nội dung thuyết minh theo ngôn ngữ</summary>
[Table("translations")]
public class Translation
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public int PoiId { get; set; }

    [NotNull]
    public string LanguageCode { get; set; } = "vi";

    public string? Title { get; set; }

    [NotNull]
    public string NarrativeText { get; set; } = string.Empty;
}

/// <summary>File audio thu sẵn (offline)</summary>
[Table("audio_files")]
public class AudioFile
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public int PoiId { get; set; }

    [NotNull]
    public string LanguageCode { get; set; } = "vi";

    /// <summary>Đường dẫn local hoặc URL</summary>
    [NotNull]
    public string FileUrl { get; set; } = string.Empty;

    public int? DurationSeconds { get; set; }
}
