using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using VinhKhanhApi.Models;

namespace VinhKhanhApi.Controllers;

[ApiController]
[Route("api/history")]
public class HistoryController(MySqlDataSource db) : ControllerBase
{
    private const int DedupWindowSeconds = 90;

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int limit = 50,
        [FromQuery] string? languageCode = null,
        [FromQuery] int? poiId = null)
    {
        await using var conn = await db.OpenConnectionAsync();

        var where = new List<string>();
        if (!string.IsNullOrWhiteSpace(languageCode))
            where.Add("h.language_code = @LanguageCode");
        if (poiId.HasValue)
            where.Add("h.poi_id = @PoiId");

        var sql = $"""
            SELECT h.id, h.poi_id AS PoiId, p.name AS Name,
                   h.language_code AS LanguageCode, h.trigger_type AS TriggerType,
                   h.listen_duration_seconds AS ListenDurationSeconds,
                   h.session_id AS SessionId, h.device_id AS DeviceId,
                   h.created_at AS CreatedAt
            FROM history h
            LEFT JOIN pois p ON p.id = h.poi_id
            {(where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : "")}
            ORDER BY h.created_at DESC
            LIMIT @Limit
            """;

        var rows = await conn.QueryAsync<HistoryListItem>(sql, new
        {
            LanguageCode = languageCode,
            PoiId = poiId,
            Limit = limit,
        });

        return Ok(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateHistoryRequest req)
    {
        await using var conn = await db.OpenConnectionAsync();

        var existing = await conn.QueryFirstOrDefaultAsync<History>(
            """
            SELECT id, poi_id AS PoiId, language_code AS LanguageCode,
                   trigger_type AS TriggerType,
                   listen_duration_seconds AS ListenDurationSeconds,
                   session_id AS SessionId, device_id AS DeviceId,
                   created_at AS CreatedAt
            FROM history
            WHERE poi_id = @PoiId
              AND language_code = @LanguageCode
              AND trigger_type = @TriggerType
              AND created_at >= UTC_TIMESTAMP() - INTERVAL @WindowSeconds SECOND
              AND (
                    (@DeviceId IS NOT NULL AND device_id = @DeviceId)
                 OR (@SessionId IS NOT NULL AND session_id = @SessionId)
              )
            ORDER BY created_at DESC
            LIMIT 1
            """,
            new
            {
                req.PoiId,
                req.LanguageCode,
                req.TriggerType,
                req.SessionId,
                req.DeviceId,
                WindowSeconds = DedupWindowSeconds,
            });

        if (existing != null)
            return Ok(existing);

        await conn.ExecuteAsync(
            """
            INSERT INTO history (
                poi_id, language_code, trigger_type,
                listen_duration_seconds, session_id, device_id
            )
            VALUES (
                @PoiId, @LanguageCode, @TriggerType,
                @ListenDurationSeconds, @SessionId, COALESCE(@DeviceId, @SessionId)
            )
            """,
            new
            {
                req.PoiId,
                req.LanguageCode,
                req.TriggerType,
                req.ListenDurationSeconds,
                req.SessionId,
                req.DeviceId,
            });

        var id = await conn.ExecuteScalarAsync<long>("SELECT LAST_INSERT_ID()");
        var row = await conn.QuerySingleAsync<History>(
            """
            SELECT id, poi_id AS PoiId, language_code AS LanguageCode,
                   trigger_type AS TriggerType,
                   listen_duration_seconds AS ListenDurationSeconds,
                   session_id AS SessionId, device_id AS DeviceId,
                   created_at AS CreatedAt
            FROM history
            WHERE id = @Id
            """,
            new { Id = id });

        return StatusCode(201, row);
    }
}
