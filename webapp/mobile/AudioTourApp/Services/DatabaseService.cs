using SQLite;
using AudioTourApp.Models;

namespace AudioTourApp.Services;

/// <summary>
/// Quản lý SQLite local - lưu POI, nội dung thuyết minh offline
/// </summary>
public class DatabaseService
{
    private SQLiteAsyncConnection? _db;
    private readonly string _dbPath;
    private bool _schemaReady;

    public sealed record OfflineSnapshot(
        int PoiCount,
        int TranslationCount,
        int AudioFileCount,
        int CachedAudioCount,
        int UnsyncedHistoryCount);

    public DatabaseService()
    {
        _dbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "audiotour.db3"
        );
    }

    private async Task<SQLiteAsyncConnection> GetDbAsync()
    {
        if (_db == null)
        {
            _db = new SQLiteAsyncConnection(_dbPath, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);
            await _db.CreateTableAsync<Poi>();
            await _db.CreateTableAsync<Translation>();
            await _db.CreateTableAsync<AudioFile>();
            await _db.CreateTableAsync<NarrationHistory>();
            await EnsureSchemaAsync(_db);
        }
        else if (!_schemaReady)
        {
            await EnsureSchemaAsync(_db);
        }

        return _db;
    }

    // ─── Thống kê ─────────────────────────────────────────────────────────────

    public async Task<int> CountPoisAsync()
    {
        var db = await GetDbAsync();
        return await db.Table<Poi>().CountAsync();
    }

    public async Task<int> CountUnsyncedHistoryAsync()
    {
        var db = await GetDbAsync();
        return await db.Table<NarrationHistory>().Where(h => !h.IsSynced).CountAsync();
    }

    public async Task<int> CountTranslationsAsync()
    {
        var db = await GetDbAsync();
        return await db.Table<Translation>().CountAsync();
    }

    public async Task<int> CountAudioFilesAsync()
    {
        var db = await GetDbAsync();
        return await db.Table<AudioFile>().CountAsync();
    }

    public async Task<int> CountCachedAudioAsync()
    {
        var db = await GetDbAsync();
        var items = await db.Table<AudioFile>().ToListAsync();
        return items.Count(audio =>
            Path.IsPathRooted(audio.FileUrl) &&
            File.Exists(audio.FileUrl));
    }

    public async Task<OfflineSnapshot> GetOfflineSnapshotAsync()
    {
        var poiCount = await CountPoisAsync();
        var translationCount = await CountTranslationsAsync();
        var audioFileCount = await CountAudioFilesAsync();
        var cachedAudioCount = await CountCachedAudioAsync();
        var unsyncedHistoryCount = await CountUnsyncedHistoryAsync();

        return new OfflineSnapshot(
            poiCount,
            translationCount,
            audioFileCount,
            cachedAudioCount,
            unsyncedHistoryCount);
    }

    // ─── POI ─────────────────────────────────────────────────────────────────

    public async Task<List<Poi>> GetAllPoisAsync()
    {
        var db = await GetDbAsync();
        return await db.Table<Poi>().Where(p => p.IsActive).ToListAsync();
    }

    public async Task<Poi?> GetPoiByIdAsync(int id)
    {
        var db = await GetDbAsync();
        return await db.Table<Poi>().Where(p => p.Id == id).FirstOrDefaultAsync();
    }

    public async Task<Poi?> GetPoiByQrCodeAsync(string qrCode)
    {
        var db = await GetDbAsync();
        return await db.Table<Poi>().Where(p => p.QrCode == qrCode && p.IsActive).FirstOrDefaultAsync();
    }

    public async Task SyncPoisAsync(IEnumerable<Poi> pois)
    {
        var db = await GetDbAsync();
        foreach (var poi in pois)
        {
            var existing = await db.Table<Poi>().Where(p => p.Id == poi.Id).FirstOrDefaultAsync();
            if (existing == null)
                await db.InsertAsync(poi);
            else
                await db.UpdateAsync(poi);
        }
    }

    // ─── Translation ──────────────────────────────────────────────────────────

    public async Task<Translation?> GetTranslationAsync(int poiId, string languageCode)
    {
        var db = await GetDbAsync();
        return await db.Table<Translation>()
            .Where(t => t.PoiId == poiId && t.LanguageCode == languageCode)
            .FirstOrDefaultAsync();
    }

    public async Task SyncTranslationsAsync(IEnumerable<Translation> translations)
    {
        var db = await GetDbAsync();
        foreach (var t in translations)
        {
            var existing = await db.Table<Translation>()
                .Where(x => x.PoiId == t.PoiId && x.LanguageCode == t.LanguageCode)
                .FirstOrDefaultAsync();
            if (existing == null)
                await db.InsertAsync(t);
            else
            {
                t.Id = existing.Id;
                await db.UpdateAsync(t);
            }
        }
    }

    // ─── Narration History ───────────────────────────────────────────────────

    public async Task<List<NarrationHistory>> GetHistoryAsync(int limit = 50)
    {
        var db = await GetDbAsync();
        return await db.Table<NarrationHistory>()
            .OrderByDescending(h => h.CreatedAt)
            .Take(limit)
            .ToListAsync();
    }

    public async Task AddHistoryAsync(NarrationHistory entry)
    {
        var db = await GetDbAsync();
        await db.InsertAsync(entry);
    }

    public async Task<bool> HasRecentDuplicateHistoryAsync(
        int poiId,
        string languageCode,
        string triggerType,
        string? sessionId,
        string? deviceId,
        TimeSpan window)
    {
        var db = await GetDbAsync();

        var query = db.Table<NarrationHistory>()
            .Where(h =>
                h.PoiId == poiId &&
                h.LanguageCode == languageCode &&
                h.TriggerType == triggerType);

        var candidates = await query.ToListAsync();
        var nowUtc = DateTime.UtcNow;

        return candidates.Any(h =>
        {
            var sameSource =
                (!string.IsNullOrWhiteSpace(deviceId) && h.DeviceId == deviceId) ||
                (!string.IsNullOrWhiteSpace(sessionId) && h.SessionId == sessionId);

            if (!sameSource)
                return false;

            var createdAtUtc = NormalizeStoredUtc(h.CreatedAt);
            return createdAtUtc <= nowUtc &&
                   nowUtc - createdAtUtc <= window;
        });
    }

    public async Task<List<NarrationHistory>> GetUnsyncedHistoryAsync(int limit = 50)
    {
        var db = await GetDbAsync();
        return await db.Table<NarrationHistory>()
            .Where(h => !h.IsSynced)
            .OrderBy(h => h.CreatedAt)
            .Take(limit)
            .ToListAsync();
    }

    public async Task UpdateHistoryAsync(NarrationHistory entry)
    {
        var db = await GetDbAsync();
        await db.UpdateAsync(entry);
    }

    // ─── Audio File ───────────────────────────────────────────────────────────

    public async Task<AudioFile?> GetAudioFileAsync(int poiId, string languageCode)
    {
        var db = await GetDbAsync();
        return await db.Table<AudioFile>()
            .Where(a => a.PoiId == poiId && a.LanguageCode == languageCode)
            .FirstOrDefaultAsync();
    }

    public async Task SyncAudioFilesAsync(IEnumerable<AudioFile> files)
    {
        var db = await GetDbAsync();
        foreach (var f in files)
        {
            var existing = await db.Table<AudioFile>()
                .Where(x => x.PoiId == f.PoiId && x.LanguageCode == f.LanguageCode)
                .FirstOrDefaultAsync();
            if (existing == null)
                await db.InsertAsync(f);
            else
            {
                f.Id = existing.Id;
                await db.UpdateAsync(f);
            }
        }
    }

    private async Task EnsureSchemaAsync(SQLiteAsyncConnection db)
    {
        if (_schemaReady)
            return;

        await EnsureColumnAsync(db, "NarrationHistory", "DeviceId", "TEXT");

        await db.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_pois_active_priority ON pois (IsActive, Priority)");
        await db.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS idx_translations_poi_lang ON translations (PoiId, LanguageCode)");
        await db.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS idx_audio_poi_lang ON audio_files (PoiId, LanguageCode)");
        await db.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_history_sync_created ON NarrationHistory (IsSynced, CreatedAt)");
        await db.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_history_dedupe_lookup ON NarrationHistory (PoiId, LanguageCode, TriggerType, CreatedAt)");

        _schemaReady = true;
    }

    private static async Task EnsureColumnAsync(
        SQLiteAsyncConnection db,
        string tableName,
        string columnName,
        string columnType)
    {
        var columns = await db.QueryAsync<SqliteColumnInfo>($"PRAGMA table_info([{tableName}])");
        if (columns.Any(c => string.Equals(c.name, columnName, StringComparison.OrdinalIgnoreCase)))
            return;

        await db.ExecuteAsync($"ALTER TABLE [{tableName}] ADD COLUMN [{columnName}] {columnType}");
    }

    private sealed class SqliteColumnInfo
    {
        public string name { get; set; } = string.Empty;
    }

    private static DateTime NormalizeStoredUtc(DateTime value)
    {
        if (value.Kind == DateTimeKind.Utc)
            return value;

        if (value.Kind == DateTimeKind.Local)
            return value.ToUniversalTime();

        return DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime();
    }
}
