using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using VinhKhanhApi.Models;

namespace VinhKhanhApi.Controllers;

[ApiController]
[Route("api/tours")]
public class ToursController(MySqlDataSource db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        await using var conn = await db.OpenConnectionAsync();
        var tours = await conn.QueryAsync<Tour>(
            """
            SELECT t.id, t.name, t.description, t.street_name AS StreetName,
                   t.is_active AS IsActive, t.created_at AS CreatedAt, t.updated_at AS UpdatedAt,
                   COUNT(p.id) AS TotalPois
            FROM tours t
            LEFT JOIN pois p ON p.tour_id = t.id
            GROUP BY t.id, t.name, t.description, t.street_name, t.is_active, t.created_at, t.updated_at
            ORDER BY t.id
            """);

        return Ok(tours);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        await using var conn = await db.OpenConnectionAsync();
        var tour = await conn.QueryFirstOrDefaultAsync<Tour>(
            """
            SELECT t.id, t.name, t.description, t.street_name AS StreetName,
                   t.is_active AS IsActive, t.created_at AS CreatedAt, t.updated_at AS UpdatedAt,
                   COUNT(p.id) AS TotalPois
            FROM tours t
            LEFT JOIN pois p ON p.tour_id = t.id
            WHERE t.id = @Id
            GROUP BY t.id, t.name, t.description, t.street_name, t.is_active, t.created_at, t.updated_at
            """,
            new { Id = id });

        if (tour is null)
            return NotFound(new { error = "Không tìm thấy tour" });

        var pois = await conn.QueryAsync<Poi>(
            """
            SELECT id, name, description, lat, lng, radius, priority,
                   qr_code AS QrCode, tour_id AS TourId,
                   is_active AS IsActive, created_at AS CreatedAt, updated_at AS UpdatedAt
            FROM pois
            WHERE tour_id = @Id
            ORDER BY priority, id
            """,
            new { Id = id });

        return Ok(new
        {
            tour.Id,
            tour.Name,
            tour.Description,
            tour.StreetName,
            tour.IsActive,
            tour.CreatedAt,
            tour.UpdatedAt,
            TotalPois = pois.Count(),
            Pois = pois,
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTourRequest req)
    {
        await using var conn = await db.OpenConnectionAsync();
        await conn.ExecuteAsync(
            """
            INSERT INTO tours (name, description, street_name)
            VALUES (@Name, @Description, @StreetName)
            """,
            new { req.Name, req.Description, req.StreetName });

        var id = await conn.ExecuteScalarAsync<long>("SELECT LAST_INSERT_ID()");
        var tour = await conn.QuerySingleAsync<Tour>(
            """
            SELECT t.id, t.name, t.description, t.street_name AS StreetName,
                   t.is_active AS IsActive, t.created_at AS CreatedAt, t.updated_at AS UpdatedAt,
                   COUNT(p.id) AS TotalPois
            FROM tours t
            LEFT JOIN pois p ON p.tour_id = t.id
            WHERE t.id = @Id
            GROUP BY t.id, t.name, t.description, t.street_name, t.is_active, t.created_at, t.updated_at
            """,
            new { Id = id });

        return StatusCode(201, new
        {
            tour.Id,
            tour.Name,
            tour.Description,
            tour.StreetName,
            tour.IsActive,
            tour.CreatedAt,
            tour.UpdatedAt,
            TotalPois = 0,
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateTourRequest req)
    {
        await using var conn = await db.OpenConnectionAsync();
        var exists = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM tours WHERE id = @Id",
            new { Id = id });

        if (exists == 0)
            return NotFound(new { error = "Không tìm thấy tour" });

        await conn.ExecuteAsync(
            """
            UPDATE tours SET
                name = COALESCE(@Name, name),
                description = COALESCE(@Description, description),
                street_name = COALESCE(@StreetName, street_name),
                is_active = COALESCE(@IsActive, is_active),
                updated_at = NOW()
            WHERE id = @Id
            """,
            new { Id = id, req.Name, req.Description, req.StreetName, req.IsActive });

        var tour = await conn.QuerySingleAsync<Tour>(
            """
            SELECT t.id, t.name, t.description, t.street_name AS StreetName,
                   t.is_active AS IsActive, t.created_at AS CreatedAt, t.updated_at AS UpdatedAt,
                   COUNT(p.id) AS TotalPois
            FROM tours t
            LEFT JOIN pois p ON p.tour_id = t.id
            WHERE t.id = @Id
            GROUP BY t.id, t.name, t.description, t.street_name, t.is_active, t.created_at, t.updated_at
            """,
            new { Id = id });

        return Ok(tour);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await using var conn = await db.OpenConnectionAsync();
        await conn.ExecuteAsync("DELETE FROM tours WHERE id = @Id", new { Id = id });
        return NoContent();
    }
}
