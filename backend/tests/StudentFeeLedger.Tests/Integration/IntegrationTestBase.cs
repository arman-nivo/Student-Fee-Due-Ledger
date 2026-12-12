using StudentFeeLedger.Tests.Infrastructure;

namespace StudentFeeLedger.Tests.Integration;

public abstract class IntegrationTestBase : IAsyncLifetime
{
    private TestDatabase _database = null!;
    private ApiFactory _factory = null!;

    protected ApiClient Api { get; private set; } = null!;
    protected HttpClient Http { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        _database = await TestDatabase.CreateAsync();
        _factory = new ApiFactory(_database);
        Http = _factory.CreateClient();
        Api = new ApiClient(Http);

        var health = await Api.GetAsync<HealthResponse>("/health");
        if (!health.IsSuccess)
        {
            throw new InvalidOperationException("The test host did not start: " + health.Raw);
        }
    }

    public Task DisposeAsync()
    {
        _factory?.Dispose();
        return _database.DisposeAsync().AsTask();
    }
}

public record HealthResponse(string Status, string Postgres, string Redis);
