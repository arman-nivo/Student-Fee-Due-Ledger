using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace StudentFeeLedger.Tests.Infrastructure;

/// <summary>Boots the real API against a throw away database.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly TestDatabase _database;
    private readonly string _cachePrefix;

    public ApiFactory(TestDatabase database)
    {
        _database = database;
        _cachePrefix = "sfl:test:" + Guid.NewGuid().ToString("N").Substring(0, 8);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("POSTGRES_CONNECTION", _database.ConnectionString);
        builder.UseSetting("REDIS_CONNECTION", TestDatabase.RedisConnectionString);
        builder.UseSetting("SEED_DEMO_DATA", "false");
        builder.UseSetting("CACHE_KEY_PREFIX", _cachePrefix);
        builder.UseEnvironment("Testing");
    }
}
