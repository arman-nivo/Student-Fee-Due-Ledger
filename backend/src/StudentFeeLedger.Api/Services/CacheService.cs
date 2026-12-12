using System.Text.Json;
using StackExchange.Redis;
using StudentFeeLedger.Api.Config;

namespace StudentFeeLedger.Api.Services;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key) where T : class;
    Task SetAsync<T>(string key, T value, TimeSpan ttl) where T : class;
    Task RemoveAsync(string key);
    Task<bool> IsAvailableAsync();
}

/// <summary>
/// Names of every cache key the application uses. The prefix can be changed per environment
/// (CACHE_KEY_PREFIX) so that several deployments - or several test databases - never share keys.
/// </summary>
public class CacheKeys
{
    private readonly string _prefix;

    public CacheKeys(AppConfig config)
    {
        _prefix = config.CacheKeyPrefix;
    }

    public string Branches => $"{_prefix}:branches";
    public string Programs => $"{_prefix}:programs";

    public string Collection(Guid branchId, string date) => $"{_prefix}:collection:{branchId}:{date}";
    public string DueReport(Guid branchId) => $"{_prefix}:due-report:{branchId}";
}

/// <summary>
/// Cache-aside wrapper around Redis. Every operation fails soft: if Redis is down the request is
/// still served from PostgreSQL, the cache is simply cold.
/// </summary>
public class RedisCacheService : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly Lazy<IConnectionMultiplexer> _connection;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(string connectionString, ILogger<RedisCacheService> logger)
    {
        _logger = logger;
        _connection = new Lazy<IConnectionMultiplexer>(() =>
        {
            var options = ConfigurationOptions.Parse(connectionString);
            options.AbortOnConnectFail = false;
            options.ConnectRetry = 3;
            options.ConnectTimeout = 2000;
            options.ClientName = "student-fee-ledger";
            return ConnectionMultiplexer.Connect(options);
        });
    }

    public async Task<T?> GetAsync<T>(string key) where T : class
    {
        try
        {
            var db = _connection.Value.GetDatabase();
            var value = await db.StringGetAsync(key);
            if (value.IsNullOrEmpty) return null;
            return JsonSerializer.Deserialize<T>((string)value!, JsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis GET failed for {Key}, falling back to the database", key);
            return null;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan ttl) where T : class
    {
        try
        {
            var db = _connection.Value.GetDatabase();
            var payload = JsonSerializer.Serialize(value, JsonOptions);
            await db.StringSetAsync(key, payload, ttl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis SET failed for {Key}", key);
        }
    }

    public async Task RemoveAsync(string key)
    {
        try
        {
            var db = _connection.Value.GetDatabase();
            await db.KeyDeleteAsync(key);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis DEL failed for {Key}", key);
        }
    }

    public async Task<bool> IsAvailableAsync()
    {
        try
        {
            var server = _connection.Value.GetEndPoints().FirstOrDefault();
            if (server is null) return false;
            await _connection.Value.GetServer(server).PingAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
