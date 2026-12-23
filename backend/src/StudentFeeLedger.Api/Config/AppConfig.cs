using System.Text;

namespace StudentFeeLedger.Api.Config;

/// <summary>
/// Resolves the PostgreSQL / Redis connection settings from environment variables so the app can
/// be pointed at any server without touching code.
/// </summary>
public class AppConfig
{
    public string PostgresConnectionString { get; }
    public string RedisConnectionString { get; }
    public bool SeedDemoData { get; }
    public string CacheKeyPrefix { get; }

    public AppConfig(IConfiguration configuration)
    {
        PostgresConnectionString = Resolve(
            configuration,
            new[]
            {
                "ConnectionStrings:Postgres",
                "ConnectionStrings:PostgreSQL",
                "ConnectionStrings:Default",
                "POSTGRES_CONNECTION",
                "POSTGRES_CONNECTION_STRING",
                "POSTGRES_URL",
                "DATABASE_URL"
            },
            "Host=localhost;Port=5432;Database=student_fee_ledger;Username=postgres;Password=postgres");

        RedisConnectionString = Resolve(
            configuration,
            new[]
            {
                "ConnectionStrings:Redis",
                "REDIS_CONNECTION",
                "REDIS_CONNECTION_STRING",
                "REDIS_URL"
            },
            "localhost:6379");

        SeedDemoData = !string.Equals(
            configuration["SEED_DEMO_DATA"],
            "false",
            StringComparison.OrdinalIgnoreCase);

        CacheKeyPrefix = string.IsNullOrWhiteSpace(configuration["CACHE_KEY_PREFIX"])
            ? "sfl:v1"
            : configuration["CACHE_KEY_PREFIX"]!.Trim();
    }

    private static string Resolve(IConfiguration configuration, string[] keys, string fallback)
    {
        foreach (var key in keys)
        {
            var value = configuration[key];
            if (!string.IsNullOrWhiteSpace(value))
            {
                return Normalize(value.Trim());
            }
        }

        return fallback;
    }

    private static string Normalize(string value)
    {
        if (value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return FromPostgresUrl(value);
        }

        if (value.StartsWith("redis://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("rediss://", StringComparison.OrdinalIgnoreCase))
        {
            return FromRedisUrl(value);
        }

        return value;
    }

    private static string FromPostgresUrl(string url)
    {
        var uri = new Uri(url);
        var userInfo = uri.UserInfo.Split(':', 2);
        var user = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var database = uri.AbsolutePath.Trim('/');
        var host = uri.Host;
        var port = uri.IsDefaultPort ? 5432 : uri.Port;

        var builder = new StringBuilder();
        builder.Append($"Host={host};Port={port};Database={database};");
        if (!string.IsNullOrEmpty(user)) builder.Append($"Username={user};");
        if (!string.IsNullOrEmpty(password)) builder.Append($"Password={password};");
        builder.Append("Include Error Detail=true;Pooling=true;Maximum Pool Size=50;");
        return builder.ToString();
    }

    private static string FromRedisUrl(string url)
    {
        var uri = new Uri(url);
        var host = uri.Host;
        var port = uri.IsDefaultPort ? 6379 : uri.Port;
        var password = string.IsNullOrEmpty(uri.UserInfo)
            ? null
            : Uri.UnescapeDataString(uri.UserInfo.Split(':', 2)[^0]);

        if (string.IsNullOrEmpty(password)) return $"{host}:{port}";
        return $"{host}:{port},password={password}";
    }
}
