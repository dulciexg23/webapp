using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using VinhKhanhApi.Models;

namespace VinhKhanhApi.Controllers;

[ApiController]
[Route("api/languages")]
public class LanguagesController(MySqlDataSource db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        await using var conn = await db.OpenConnectionAsync();
        var langs = await conn.QueryAsync<Language>(
            """
            SELECT code, name, native_name AS NativeName, is_active AS IsActive
            FROM languages
            ORDER BY code
            """);

        return Ok(langs);
    }
}
