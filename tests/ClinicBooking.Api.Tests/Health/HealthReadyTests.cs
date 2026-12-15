using System.Net;
using ClinicBooking.Api.Tests.Infrastructure;
using Testcontainers.PostgreSql;

namespace ClinicBooking.Api.Tests.Health;

public class HealthReadyTests(PostgresFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task Ready_returns_200_when_the_database_is_reachable_and_migrated()
    {
        var response = await Client.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Ready_returns_503_when_the_database_is_down_but_live_stays_200()
    {
        var ct = TestContext.Current.CancellationToken;
        var stoppedDatabase = new PostgreSqlBuilder("postgres:17-alpine").Build();
        await stoppedDatabase.StartAsync(ct);
        var connectionString = stoppedDatabase.GetConnectionString() + ";Timeout=3";
        await stoppedDatabase.StopAsync(ct);
        await stoppedDatabase.DisposeAsync();

        await using var factory = new ApiFactory(connectionString, autoMigrate: false);
        using var client = factory.CreateClient();

        var ready = await client.GetAsync("/health/ready", ct);
        var live = await client.GetAsync("/health/live", ct);

        ready.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        live.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ready.Content.ReadAsStringAsync(ct)).ShouldNotContain("Host=", Case.Insensitive);
    }
}
