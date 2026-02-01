using Dapper;
using MySqlConnector;

namespace VinhKhanhApi.Infrastructure;

public sealed class MySqlSchemaBootstrapper(MySqlDataSource dataSource, ILogger<MySqlSchemaBootstrapper> logger)
{
    public async Task EnsureAsync()
    {
        await using var conn = await dataSource.OpenConnectionAsync();

        await EnsureColumnAsync(conn, "languages", "native_name",
            "ALTER TABLE languages ADD COLUMN native_name VARCHAR(100) NULL AFTER name");
        await EnsureColumnAsync(conn, "languages", "is_active",
            "ALTER TABLE languages ADD COLUMN is_active TINYINT(1) NOT NULL DEFAULT 1 AFTER native_name");

        await conn.ExecuteAsync("""
            UPDATE languages
            SET native_name = CASE code
                WHEN 'vi' THEN 'Tiếng Việt'
                WHEN 'en' THEN 'English'
                WHEN 'zh' THEN '中文'
                WHEN 'ko' THEN '한국어'
                WHEN 'ja' THEN '日本語'
                WHEN 'fr' THEN 'Français'
                ELSE name
            END
            WHERE native_name IS NULL OR native_name = ''
            """);
        await conn.ExecuteAsync("UPDATE languages SET is_active = 1 WHERE is_active IS NULL");

        await EnsureColumnAsync(conn, "tours", "street_name",
            "ALTER TABLE tours ADD COLUMN street_name VARCHAR(255) NULL AFTER description");
        await conn.ExecuteAsync("""
            UPDATE tours
            SET street_name = COALESCE(NULLIF(street_name, ''), 'Phố ẩm thực Vĩnh Khánh')
            """);

        await EnsureColumnAsync(conn, "history", "trigger_type",
            "ALTER TABLE history ADD COLUMN trigger_type VARCHAR(20) NOT NULL DEFAULT 'gps' AFTER language_code");
        await EnsureColumnAsync(conn, "history", "listen_duration_seconds",
            "ALTER TABLE history ADD COLUMN listen_duration_seconds INT NULL AFTER trigger_type");
        await EnsureColumnAsync(conn, "history", "session_id",
            "ALTER TABLE history ADD COLUMN session_id VARCHAR(200) NULL AFTER listen_duration_seconds");
        await EnsureColumnAsync(conn, "history", "created_at",
            "ALTER TABLE history ADD COLUMN created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP AFTER session_id");

        await conn.ExecuteAsync("""
            UPDATE history
            SET session_id = COALESCE(NULLIF(session_id, ''), device_id)
            WHERE session_id IS NULL OR session_id = ''
            """);
        await conn.ExecuteAsync("""
            UPDATE history
            SET created_at = COALESCE(created_at, played_at)
            """);

        logger.LogInformation("MySQL schema bootstrap completed");
    }

    private static async Task EnsureColumnAsync(
        MySqlConnection conn,
        string tableName,
        string columnName,
        string alterSql)
    {
        var exists = await conn.ExecuteScalarAsync<int>(
            """
            SELECT COUNT(*)
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @TableName
              AND COLUMN_NAME = @ColumnName
            """,
            new { TableName = tableName, ColumnName = columnName });

        if (exists == 0)
            await conn.ExecuteAsync(alterSql);
    }
}
