using MySqlConnector;
using VinhKhanhApi.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

static string BuildMySqlConnectionString(WebApplicationBuilder appBuilder)
{
    var configured = Environment.GetEnvironmentVariable("MYSQL_CONNECTION_STRING")
        ?? appBuilder.Configuration.GetConnectionString("MySql");

    if (!string.IsNullOrWhiteSpace(configured))
        return configured;

    var portText = Environment.GetEnvironmentVariable("MYSQL_PORT") ?? "3306";

    return new MySqlConnectionStringBuilder
    {
        Server = Environment.GetEnvironmentVariable("MYSQL_HOST") ?? "127.0.0.1",
        Port = uint.TryParse(portText, out var port) ? port : 3306,
        Database = Environment.GetEnvironmentVariable("MYSQL_DATABASE") ?? "vinh_khanh_tour",
        UserID = Environment.GetEnvironmentVariable("MYSQL_USER") ?? "root",
        Password = Environment.GetEnvironmentVariable("MYSQL_PASSWORD") ?? "",
        CharacterSet = "utf8mb4",
        TreatTinyAsBoolean = true,
        AllowUserVariables = true,
    }.ConnectionString;
}

var dataSource = new MySqlDataSourceBuilder(BuildMySqlConnectionString(builder)).Build();
builder.Services.AddSingleton(dataSource);
builder.Services.AddSingleton<MySqlSchemaBootstrapper>();
builder.Services.AddHttpClient();

builder.Services.AddControllers()
    .AddJsonOptions(opt =>
    {
        opt.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        opt.JsonSerializerOptions.DefaultIgnoreCondition =
            System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.AddCors(opt => opt.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var apiPort = Environment.GetEnvironmentVariable("PORT") ?? "18080";
builder.WebHost.UseUrls($"http://0.0.0.0:{apiPort}");

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var bootstrapper = scope.ServiceProvider.GetRequiredService<MySqlSchemaBootstrapper>();
    await bootstrapper.EnsureAsync();
}

app.UseCors();
app.MapControllers();

app.Logger.LogInformation("MySQL API listening on port {Port}", apiPort);

app.Run();
