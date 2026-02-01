using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using VinhKhanhApi.Models;

namespace VinhKhanhApi.Controllers;

[ApiController]
[Route("api/translations")]
public class TranslationsController(MySqlDataSource db) : ControllerBase
{
    private const string Select = """
        SELECT id, poi_id AS PoiId, language_code AS LanguageCode, title,
               narrative_text AS NarrativeText, created_at AS CreatedAt, updated_at AS UpdatedAt
        FROM translations
        """;

    [HttpGet]
    public async Task<IActionResult> GetByPoi([FromQuery] int? poiId, [FromQuery] string? languageCode)
    {
        await using var conn = await db.OpenConnectionAsync();
        IEnumerable<Translation> rows;

        if (poiId.HasValue && !string.IsNullOrWhiteSpace(languageCode))
        {
            rows = await conn.QueryAsync<Translation>(
                $"{Select} WHERE poi_id = @PoiId AND language_code = @LanguageCode ORDER BY language_code",
                new { PoiId = poiId, LanguageCode = languageCode });
        }
        else if (poiId.HasValue)
        {
            rows = await conn.QueryAsync<Translation>(
                $"{Select} WHERE poi_id = @PoiId ORDER BY language_code",
                new { PoiId = poiId });
        }
        else if (!string.IsNullOrWhiteSpace(languageCode))
        {
            rows = await conn.QueryAsync<Translation>(
                $"{Select} WHERE language_code = @LanguageCode ORDER BY poi_id, language_code",
                new { LanguageCode = languageCode });
        }
        else
        {
            rows = await conn.QueryAsync<Translation>(
                $"{Select} ORDER BY poi_id, language_code");
        }

        return Ok(rows);
    }

    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Patch(int id, [FromBody] PatchTranslationRequest req)
    {
        await using var conn = await db.OpenConnectionAsync();
        var exists = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM translations WHERE id = @Id",
            new { Id = id });

        if (exists == 0)
            return NotFound(new { error = "Không tìm thấy bản dịch" });

        await conn.ExecuteAsync(
            """
            UPDATE translations SET
                narrative_text = @NarrativeText,
                updated_at = NOW()
            WHERE id = @Id
            """,
            new { Id = id, req.NarrativeText });

        var row = await conn.QuerySingleAsync<Translation>($"{Select} WHERE id = @Id", new { Id = id });
        return Ok(row);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTranslationRequest req)
    {
        await using var conn = await db.OpenConnectionAsync();
        await conn.ExecuteAsync(
            """
            INSERT INTO translations (poi_id, language_code, title, narrative_text)
            VALUES (@PoiId, @LanguageCode, @Title, @NarrativeText)
            ON DUPLICATE KEY UPDATE
                title = VALUES(title),
                narrative_text = VALUES(narrative_text),
                updated_at = NOW()
            """,
            new { req.PoiId, req.LanguageCode, req.Title, req.NarrativeText });

        var row = await conn.QuerySingleAsync<Translation>(
            $"{Select} WHERE poi_id = @PoiId AND language_code = @LanguageCode",
            new { req.PoiId, req.LanguageCode });

        return StatusCode(201, row);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateTranslationRequest req)
    {
        await using var conn = await db.OpenConnectionAsync();
        var exists = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM translations WHERE id = @Id",
            new { Id = id });

        if (exists == 0)
            return NotFound(new { error = "Không tìm thấy bản dịch" });

        await conn.ExecuteAsync(
            """
            UPDATE translations SET
                title = COALESCE(@Title, title),
                narrative_text = COALESCE(@NarrativeText, narrative_text),
                updated_at = NOW()
            WHERE id = @Id
            """,
            new { Id = id, req.Title, req.NarrativeText });

        var row = await conn.QuerySingleAsync<Translation>($"{Select} WHERE id = @Id", new { Id = id });
        return Ok(row);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await using var conn = await db.OpenConnectionAsync();
        await conn.ExecuteAsync("DELETE FROM translations WHERE id = @Id", new { Id = id });
        return NoContent();
    }
}
