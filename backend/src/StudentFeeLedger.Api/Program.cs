using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Common;
using StudentFeeLedger.Api.Config;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Services;

var builder = WebApplication.CreateBuilder(args);

if (string.IsNullOrWhiteSpace(builder.Configuration["ASPNETCORE_URLS"]))
{
    builder.WebHost.UseUrls("http://0.0.0.0:8080");
}

var appConfig = new AppConfig(builder.Configuration);

builder.Services.AddSingleton(appConfig);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Student Fee & Due Ledger API",
        Version = "v1",
        Description = "Branch wise fee collection ledger for a training institute."
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
{
    // NOTE: the automatic retry execution strategy is intentionally NOT enabled.
    // It cannot be combined with the explicit transactions this service relies on for
    // row locking, and a silently retried money transaction is exactly what we do not want.
    // Idempotency keys plus the database row locks already make the write paths safe.
    options.UseNpgsql(appConfig.PostgresConnectionString, npgsql =>
    {
        npgsql.CommandTimeout(30);
    });
});

builder.Services.AddScoped<BranchService>();
builder.Services.AddScoped<ProgramService>();
builder.Services.AddScoped<StudentService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<CollectionService>();
builder.Services.AddSingleton<CacheKeys>();
builder.Services.AddSingleton<ICacheService>(sp =>
    new RedisCacheService(appConfig.RedisConnectionString, sp.GetRequiredService<ILogger<RedisCacheService>>()));

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .AllowAnyOrigin()
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

app.UseMiddleware<ApiExceptionMiddleware>();
app.UseCors();
app.UseSwagger();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Student Fee Ledger API v1"));
app.MapControllers();

app.MapGet("/health", async (AppDbContext db, ICacheService cache) =>
{
    var dbOk = await db.Database.CanConnectAsync();
    var redisOk = await cache.IsAvailableAsync();
    return Results.Ok(new
    {
        status = dbOk ? "ok" : "degraded",
        postgres = dbOk ? "up" : "down",
        redis = redisOk ? "up" : "down",
        utcNow = DateTimeOffset.UtcNow
    });
});

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    for (var attempt = 1; attempt <= 10; attempt++)
    {
        try
        {
            await db.Database.MigrateAsync();
            break;
        }
        catch (Exception ex) when (attempt < 10)
        {
            logger.LogWarning(ex, "Database not ready yet (attempt {Attempt}), retrying...", attempt);
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }

    if (appConfig.SeedDemoData)
    {
        await DemoSeeder.SeedAsync(db);
    }
}

app.Run();

/// <summary>Exposed so the integration tests can boot the real application.</summary>
public partial class Program;
