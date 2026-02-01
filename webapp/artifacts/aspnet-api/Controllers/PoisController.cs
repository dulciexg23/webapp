using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using VinhKhanhApi.Models;

namespace VinhKhanhApi.Controllers;

[ApiController]
[Route("api/pois")]
public class PoisController(MySqlDataSource db) : ControllerBase
{
    private const string PoiSelect = """
        SELECT id, name, description, lat, lng, radius, priority,
               qr_code AS QrCode, tour_id AS TourId,
               is_active AS IsActive, created_at AS CreatedAt, updated_at AS UpdatedAt
        FROM pois
        """;

    private static double Haversine(double lat1, double lng1, double lat2, double lng2)
    {
        const double earthRadius = 6371000;
        var dLat = (lat2 - lat1) * Math.PI / 180;
        var dLng = (lng2 - lng1) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
              + Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180)
              * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        return earthRadius * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    [HttpGet("nearby")]
    public async Task<IActionResult> GetNearby(
        [FromQuery] double? lat,
        [FromQuery] double? lng,
        [FromQuery] double radius = 50,
        [FromQuery] string languageCode = "vi")
    {
        if (lat is null || lng is null)
            return BadRequest(new { error = "lat và lng là bắt buộc" });

        await using var conn = await db.OpenConnectionAsync();
        var pois = await conn.QueryAsync<Poi>($"{PoiSelect} WHERE is_active = 1");

        var nearby = new List<object>();
        foreach (var poi in pois)
        {
            var distance = Haversine(lat.Value, lng.Value, poi.Lat, poi.Lng);
            if (distance > radius)
                continue;

            var translation = await conn.QueryFirstOrDefaultAsync<Translation>(
                """
                SELECT narrative_text AS NarrativeText
                FROM translations
                WHERE poi_id = @PoiId AND language_code = @Lang
                """,
                new { PoiId = poi.Id, Lang = languageCode });

            var audio = await conn.QueryFirstOrDefaultAsync<AudioFile>(
                """
                SELECT file_url AS FileUrl
                FROM audio_files
                WHERE poi_id = @PoiId AND language_code = @Lang
                """,
                new { PoiId = poi.Id, Lang = languageCode });

            nearby.Add(new
            {
                poi.Id,
                poi.Name,
                poi.Description,
                poi.Lat,
                poi.Lng,
                poi.Radius,
                poi.Priority,
                poi.QrCode,
                poi.TourId,
                poi.IsActive,
                Distance = (int)Math.Round(distance),
                NarrativeText = translation?.NarrativeText,
                AudioUrl = audio?.FileUrl,
            });
        }

        return Ok(nearby.OrderBy(x => ((dynamic)x).Priority).ThenBy(x => ((dynamic)x).Distance));
    }

    [HttpGet("qr/{qrCode}")]
    public async Task<IActionResult> GetByQr(string qrCode)
    {
        await using var conn = await db.OpenConnectionAsync();
        var poi = await conn.QueryFirstOrDefaultAsync<Poi>(
            $"{PoiSelect} WHERE qr_code = @QrCode",
            new { QrCode = qrCode });

        if (poi is null)
            return NotFound(new { error = "Không tìm thấy POI với mã QR này" });

        var translations = await conn.QueryAsync<Translation>(
            """
            SELECT id, poi_id AS PoiId, language_code AS LanguageCode, title,
                   narrative_text AS NarrativeText, created_at AS CreatedAt, updated_at AS UpdatedAt
            FROM translations
            WHERE poi_id = @Id
            ORDER BY language_code
            """,
            new { poi.Id });

        var audioFiles = await conn.QueryAsync<AudioFile>(
            """
            SELECT id, poi_id AS PoiId, language_code AS LanguageCode,
                   file_url AS FileUrl, duration_seconds AS DurationSeconds,
                   file_size AS FileSize, created_at AS CreatedAt
            FROM audio_files
            WHERE poi_id = @Id
            ORDER BY language_code
            """,
            new { poi.Id });

        return Ok(new
        {
            poi.Id,
            poi.Name,
            poi.Description,
            poi.Lat,
            poi.Lng,
            poi.Radius,
            poi.Priority,
            poi.QrCode,
            poi.TourId,
            poi.IsActive,
            Translations = translations,
            AudioFiles = audioFiles,
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? tourId)
    {
        await using var conn = await db.OpenConnectionAsync();
        var sql = tourId.HasValue
            ? $"{PoiSelect} WHERE tour_id = @TourId ORDER BY priority, id"
            : $"{PoiSelect} ORDER BY priority, id";

        var pois = await conn.QueryAsync<Poi>(sql, new { TourId = tourId });
        return Ok(pois);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        await using var conn = await db.OpenConnectionAsync();
        var poi = await conn.QueryFirstOrDefaultAsync<Poi>(
            $"{PoiSelect} WHERE id = @Id",
            new { Id = id });

        if (poi is null)
            return NotFound(new { error = "Không tìm thấy POI" });

        var translations = await conn.QueryAsync<Translation>(
            """
            SELECT id, poi_id AS PoiId, language_code AS LanguageCode, title,
                   narrative_text AS NarrativeText, created_at AS CreatedAt, updated_at AS UpdatedAt
            FROM translations
            WHERE poi_id = @Id
            ORDER BY language_code
            """,
            new { Id = id });

        var audioFiles = await conn.QueryAsync<AudioFile>(
            """
            SELECT id, poi_id AS PoiId, language_code AS LanguageCode,
                   file_url AS FileUrl, duration_seconds AS DurationSeconds,
                   file_size AS FileSize, created_at AS CreatedAt
            FROM audio_files
            WHERE poi_id = @Id
            ORDER BY language_code
            """,
            new { Id = id });

        return Ok(new
        {
            poi.Id,
            poi.Name,
            poi.Description,
            poi.Lat,
            poi.Lng,
            poi.Radius,
            poi.Priority,
            poi.QrCode,
            poi.TourId,
            poi.IsActive,
            poi.CreatedAt,
            poi.UpdatedAt,
            Translations = translations,
            AudioFiles = audioFiles,
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePoiRequest req)
    {
        await using var conn = await db.OpenConnectionAsync();
        await conn.ExecuteAsync(
            """
            INSERT INTO pois (name, description, lat, lng, radius, priority, qr_code, tour_id, is_active)
            VALUES (@Name, @Description, @Lat, @Lng, @Radius, @Priority, @QrCode, @TourId, @IsActive)
            """,
            new
            {
                req.Name,
                req.Description,
                req.Lat,
                req.Lng,
                req.Radius,
                req.Priority,
                req.QrCode,
                req.TourId,
                req.IsActive,
            });

        var id = await conn.ExecuteScalarAsync<long>("SELECT LAST_INSERT_ID()");
        var poi = await conn.QuerySingleAsync<Poi>($"{PoiSelect} WHERE id = @Id", new { Id = id });
        return StatusCode(201, poi);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePoiRequest req)
    {
        await using var conn = await db.OpenConnectionAsync();
        var exists = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM pois WHERE id = @Id",
            new { Id = id });

        if (exists == 0)
            return NotFound(new { error = "Không tìm thấy POI" });

        await conn.ExecuteAsync(
            """
            UPDATE pois SET
                name        = COALESCE(@Name, name),
                description = COALESCE(@Description, description),
                lat         = COALESCE(@Lat, lat),
                lng         = COALESCE(@Lng, lng),
                radius      = COALESCE(@Radius, radius),
                priority    = COALESCE(@Priority, priority),
                qr_code     = COALESCE(@QrCode, qr_code),
                tour_id     = COALESCE(@TourId, tour_id),
                is_active   = COALESCE(@IsActive, is_active),
                updated_at  = NOW()
            WHERE id = @Id
            """,
            new
            {
                Id = id,
                req.Name,
                req.Description,
                req.Lat,
                req.Lng,
                req.Radius,
                req.Priority,
                req.QrCode,
                req.TourId,
                req.IsActive,
            });

        var poi = await conn.QuerySingleAsync<Poi>($"{PoiSelect} WHERE id = @Id", new { Id = id });
        return Ok(poi);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await using var conn = await db.OpenConnectionAsync();
        await conn.ExecuteAsync("DELETE FROM pois WHERE id = @Id", new { Id = id });
        return NoContent();
    }
}
