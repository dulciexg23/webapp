using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using VinhKhanhApi.Models;

namespace VinhKhanhApi.Controllers;

[ApiController]
[Route("api/audio")]
public class AudioController(MySqlDataSource db, IHttpClientFactory http) : ControllerBase
{
    private const string Select = """
        SELECT id, poi_id AS PoiId, language_code AS LanguageCode,
               file_url AS FileUrl, duration_seconds AS DurationSeconds,
               file_size AS FileSize, created_at AS CreatedAt
        FROM audio_files
        """;

    private static readonly Dictionary<string, string> TtsLangMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["vi"] = "vi",
        ["en"] = "en",
        ["zh"] = "zh-TW",
        ["ko"] = "ko",
        ["ja"] = "ja",
        ["fr"] = "fr",
    };

    [HttpGet("play")]
    public async Task<IActionResult> Play([FromQuery] int poiId, [FromQuery] string lang = "vi")
    {
        await using var conn = await db.OpenConnectionAsync();

        var file = await conn.QueryFirstOrDefaultAsync<AudioFile>(
            $"{Select} WHERE poi_id = @PoiId AND language_code = @Lang",
            new { PoiId = poiId, Lang = lang });

        if (!string.IsNullOrWhiteSpace(file?.FileUrl))
            return await ProxyUrl(file.FileUrl);

        var text = await conn.QueryFirstOrDefaultAsync<string>(
            """
            SELECT narrative_text
            FROM translations
            WHERE poi_id = @PoiId
              AND language_code = @Lang
              AND narrative_text IS NOT NULL
              AND narrative_text <> ''
            """,
            new { PoiId = poiId, Lang = lang });

        if (string.IsNullOrWhiteSpace(text))
        {
            text = await conn.QueryFirstOrDefaultAsync<string>(
                """
                SELECT narrative_text
                FROM translations
                WHERE poi_id = @PoiId
                  AND language_code IN ('en', 'vi')
                  AND narrative_text IS NOT NULL
                  AND narrative_text <> ''
                ORDER BY (language_code = 'en') DESC
                LIMIT 1
                """,
                new { PoiId = poiId });
        }

        if (string.IsNullOrWhiteSpace(text))
            return NotFound(new { error = "Không có nội dung cho POI này" });

        var ttsLang = TtsLangMap.TryGetValue(lang, out var mappedLang) ? mappedLang : lang;
        var snippet = text[..Math.Min(text.Length, 200)];
        var encoded = Uri.EscapeDataString(snippet);
        var ttsUrl = $"https://translate.googleapis.com/translate_tts?ie=UTF-8&tl={ttsLang}&q={encoded}&client=tw-ob";
        return await ProxyUrl(ttsUrl);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? poiId, [FromQuery] string? languageCode)
    {
        await using var conn = await db.OpenConnectionAsync();
        IEnumerable<AudioFile> files;

        if (poiId.HasValue && languageCode is not null)
        {
            files = await conn.QueryAsync<AudioFile>(
                $"{Select} WHERE poi_id = @PoiId AND language_code = @LanguageCode",
                new { PoiId = poiId, LanguageCode = languageCode });
        }
        else if (poiId.HasValue)
        {
            files = await conn.QueryAsync<AudioFile>(
                $"{Select} WHERE poi_id = @PoiId",
                new { PoiId = poiId });
        }
        else if (languageCode is not null)
        {
            files = await conn.QueryAsync<AudioFile>(
                $"{Select} WHERE language_code = @LanguageCode",
                new { LanguageCode = languageCode });
        }
        else
        {
            files = await conn.QueryAsync<AudioFile>(Select);
        }

        return Ok(files);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAudioRequest req)
    {
        await using var conn = await db.OpenConnectionAsync();
        await conn.ExecuteAsync(
            """
            INSERT INTO audio_files (poi_id, language_code, file_url, duration_seconds, file_size)
            VALUES (@PoiId, @LanguageCode, @FileUrl, @DurationSeconds, @FileSize)
            """,
            new { req.PoiId, req.LanguageCode, req.FileUrl, req.DurationSeconds, req.FileSize });

        var id = await conn.ExecuteScalarAsync<long>("SELECT LAST_INSERT_ID()");
        var file = await conn.QuerySingleAsync<AudioFile>($"{Select} WHERE id = @Id", new { Id = id });
        return StatusCode(201, file);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await using var conn = await db.OpenConnectionAsync();
        await conn.ExecuteAsync("DELETE FROM audio_files WHERE id = @Id", new { Id = id });
        return NoContent();
    }

    private async Task<IActionResult> ProxyUrl(string url)
    {
        try
        {
            var client = http.CreateClient();
            client.DefaultRequestHeaders.Add(
                "User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120.0");
            client.DefaultRequestHeaders.Add("Referer", "https://translate.google.com/");

            var response = await client.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return StatusCode(502, new { error = "Không lấy được audio từ nguồn" });

            var bytes = await response.Content.ReadAsByteArrayAsync();
            Response.Headers["Cache-Control"] = "public, max-age=3600";
            return File(bytes, "audio/mpeg");
        }
        catch (Exception ex)
        {
            return StatusCode(502, new { error = ex.Message });
        }
    }
}
