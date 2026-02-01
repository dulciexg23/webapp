namespace AudioTourApp.Models;

/// <summary>
/// Cách kích hoạt thuyết minh
/// </summary>
public enum TriggerType
{
    Gps,    // GPS / Geofence tự động
    Qr,     // Quét mã QR
    Manual  // Người dùng chọn thủ công
}

/// <summary>
/// Sự kiện thuyết minh cần phát
/// </summary>
public class NarrationEvent
{
    public Poi Poi { get; set; } = null!;
    public string LanguageCode { get; set; } = "vi";
    public TriggerType TriggerType { get; set; }
    public DateTime TriggeredAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Lịch sử nghe thuyết minh (để sync lên server)
/// </summary>
public class NarrationHistory
{
    [SQLite.PrimaryKey, SQLite.AutoIncrement]
    public int Id { get; set; }
    public int PoiId { get; set; }
    public string LanguageCode { get; set; } = "vi";
    public string TriggerType { get; set; } = "gps";
    public int? ListenDurationSeconds { get; set; }
    public string? SessionId { get; set; }
    public string? DeviceId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsSynced { get; set; } = false;
}
