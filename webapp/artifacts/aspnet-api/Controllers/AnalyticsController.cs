using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using VinhKhanhApi.Models;

namespace VinhKhanhApi.Controllers;

[ApiController]
[Route("api/analytics")]
public class AnalyticsController(MySqlDataSource db) : ControllerBase
{
    [HttpGet("top-pois")]
    public async Task<IActionResult> TopPois([FromQuery] int limit = 10)
    {
        await using var conn = await db.OpenConnectionAsync();
        var rows = await conn.QueryAsync<PoiStat>(
            """
            SELECT h.poi_id AS PoiId, p.name AS PoiName,
                   CAST(COUNT(h.id) AS SIGNED) AS TotalPlays,
                   AVG(h.listen_duration_seconds) AS AvgListenDuration
            FROM history h
            LEFT JOIN pois p ON p.id = h.poi_id
            GROUP BY h.poi_id, p.name
            ORDER BY COUNT(h.id) DESC
            LIMIT @Limit
            """,
            new { Limit = limit });

        return Ok(rows);
    }

    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        var summary = await BuildSummaryAsync();
        return Ok(summary);
    }

    [HttpGet("overview")]
    public async Task<IActionResult> Overview([FromQuery] int days = 7, [FromQuery] int topLimit = 5)
    {
        days = Math.Clamp(days, 3, 30);
        topLimit = Math.Clamp(topLimit, 3, 20);

        await using var conn = await db.OpenConnectionAsync();

        var summary = await BuildSummaryAsync(conn);

        var playsByDay = (await conn.QueryAsync<AnalyticsTrendPoint>(
            """
            SELECT DATE_FORMAT(day_bucket, '%Y-%m-%d') AS Date,
                   DATE_FORMAT(day_bucket, '%d/%m') AS Label,
                   CAST(total_plays AS SIGNED) AS TotalPlays
            FROM (
                SELECT DATE(created_at) AS day_bucket, COUNT(*) AS total_plays
                FROM history
                WHERE created_at >= UTC_TIMESTAMP() - INTERVAL @Days DAY
                GROUP BY DATE(created_at)
            ) x
            ORDER BY day_bucket
            """,
            new { Days = days })).ToList();

        var triggerBreakdown = (await conn.QueryAsync<AnalyticsBreakdownItem>(
            """
            SELECT trigger_type AS `Key`,
                   CASE trigger_type
                       WHEN 'gps' THEN 'GPS'
                       WHEN 'qr' THEN 'QR'
                       WHEN 'manual' THEN 'Thu cong'
                       ELSE trigger_type
                   END AS Label,
                   CAST(COUNT(*) AS SIGNED) AS Total
            FROM history
            GROUP BY trigger_type
            ORDER BY COUNT(*) DESC
            """)).ToList();

        var languageBreakdown = (await conn.QueryAsync<AnalyticsBreakdownItem>(
            """
            SELECT h.language_code AS `Key`,
                   COALESCE(l.native_name, l.name, h.language_code) AS Label,
                   CAST(COUNT(*) AS SIGNED) AS Total
            FROM history h
            LEFT JOIN languages l ON l.code = h.language_code
            GROUP BY h.language_code, l.native_name, l.name
            ORDER BY COUNT(*) DESC
            """)).ToList();

        var audioCoverage = (await conn.QueryAsync<AudioCoverageStat>(
            """
            SELECT a.language_code AS LanguageCode,
                   COALESCE(l.native_name, l.name, a.language_code) AS Label,
                   CAST(COUNT(*) AS SIGNED) AS TotalFiles,
                   CAST(COUNT(DISTINCT a.poi_id) AS SIGNED) AS UniquePois
            FROM audio_files a
            LEFT JOIN languages l ON l.code = a.language_code
            GROUP BY a.language_code, l.native_name, l.name
            ORDER BY COUNT(*) DESC, a.language_code
            """)).ToList();

        var topPois = (await conn.QueryAsync<PoiStat>(
            """
            SELECT h.poi_id AS PoiId, p.name AS PoiName,
                   CAST(COUNT(h.id) AS SIGNED) AS TotalPlays,
                   AVG(h.listen_duration_seconds) AS AvgListenDuration
            FROM history h
            LEFT JOIN pois p ON p.id = h.poi_id
            GROUP BY h.poi_id, p.name
            ORDER BY COUNT(h.id) DESC
            LIMIT @Limit
            """,
            new { Limit = topLimit })).ToList();

        var recentHistory = (await conn.QueryAsync<HistoryListItem>(
            """
            SELECT h.id, h.poi_id AS PoiId, p.name AS Name,
                   h.language_code AS LanguageCode, h.trigger_type AS TriggerType,
                   h.listen_duration_seconds AS ListenDurationSeconds,
                   h.session_id AS SessionId, h.device_id AS DeviceId,
                   h.created_at AS CreatedAt
            FROM history h
            LEFT JOIN pois p ON p.id = h.poi_id
            ORDER BY h.created_at DESC
            LIMIT 12
            """)).ToList();

        return Ok(new AnalyticsOverviewResponse
        {
            Summary = summary,
            PlaysByDay = playsByDay,
            TriggerBreakdown = triggerBreakdown,
            LanguageBreakdown = languageBreakdown,
            AudioCoverage = audioCoverage,
            TopPois = topPois,
            RecentHistory = recentHistory,
        });
    }

    private async Task<AnalyticsSummaryResponse> BuildSummaryAsync()
    {
        await using var conn = await db.OpenConnectionAsync();
        return await BuildSummaryAsync(conn);
    }

    private static async Task<AnalyticsSummaryResponse> BuildSummaryAsync(MySqlConnection conn)
    {
        var totalPois = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM pois");
        var totalPlays = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM history");
        var totalTours = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tours");
        var totalAudio = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM audio_files");
        var avgDur = await conn.ExecuteScalarAsync<double?>("SELECT AVG(listen_duration_seconds) FROM history");

        var topLang = await conn.QueryFirstOrDefaultAsync<string?>(
            """
            SELECT language_code
            FROM history
            GROUP BY language_code
            ORDER BY COUNT(*) DESC
            LIMIT 1
            """);

        var totalPlaysToday = await conn.ExecuteScalarAsync<int>(
            """
            SELECT COUNT(*)
            FROM history
            WHERE DATE(created_at) = UTC_DATE()
            """);

        var triggerCounts = (await conn.QueryAsync<AnalyticsBreakdownItem>(
            """
            SELECT trigger_type AS `Key`,
                   trigger_type AS Label,
                   CAST(COUNT(*) AS SIGNED) AS Total
            FROM history
            GROUP BY trigger_type
            """)).ToDictionary(x => x.Key, x => x.Total, StringComparer.OrdinalIgnoreCase);

        var poisWithAudio = await conn.ExecuteScalarAsync<int>("SELECT COUNT(DISTINCT poi_id) FROM audio_files");

        return new AnalyticsSummaryResponse
        {
            TotalPois = totalPois,
            TotalPlays = totalPlays,
            TotalTours = totalTours,
            TotalAudioFiles = totalAudio,
            TopLanguage = topLang,
            AvgListenDuration = Math.Round(avgDur ?? 0, 1),
            TotalPlaysToday = totalPlaysToday,
            GpsPlays = triggerCounts.GetValueOrDefault("gps"),
            QrPlays = triggerCounts.GetValueOrDefault("qr"),
            ManualPlays = triggerCounts.GetValueOrDefault("manual"),
            PoisWithAudio = poisWithAudio,
            AudioCoverageRate = totalPois == 0 ? 0 : Math.Round((double)poisWithAudio / totalPois * 100, 1),
        };
    }
}
