using System.Net;
using ClinicBooking.Api.Tests.Infrastructure;

namespace ClinicBooking.Api.Tests.Health;

public class HealthLiveTests(PostgresFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task Live_probe_returns_200()
    {
        var response = await Client.GetAsync("/health/live", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
