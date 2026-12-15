using ClinicBooking.Api.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ClinicBooking.Api.Tests.Infrastructure;

/// <summary>
/// Base class for integration tests: a fresh in-process API on a clean database, per test.
/// </summary>
public abstract class ApiTestBase(PostgresFixture database) : IAsyncLifetime
{
    protected ApiFactory Factory { get; private set; } = null!;

    protected HttpClient Client { get; private set; } = null!;

    protected FakeTimeProvider Time => Factory.Time;

    public async ValueTask InitializeAsync()
    {
        Factory = new ApiFactory(database.ConnectionString);
        Client = Factory.CreateClient(); // starts the host, which applies migrations
        await database.ResetAsync();
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await Factory.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    protected async Task ExecuteDbAsync(Func<AppDbContext, Task> action)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
