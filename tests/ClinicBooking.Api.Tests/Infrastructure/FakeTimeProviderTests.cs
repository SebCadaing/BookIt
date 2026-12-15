using Microsoft.Extensions.DependencyInjection;

namespace ClinicBooking.Api.Tests.Infrastructure;

public class FakeTimeProviderTests(PostgresFixture database) : ApiTestBase(database)
{
    [Fact]
    public void Application_uses_the_fake_clock()
    {
        var applicationClock = Factory.Services.GetRequiredService<TimeProvider>();

        applicationClock.ShouldBeSameAs(Time);
    }

    [Fact]
    public void Advancing_the_fake_clock_is_visible_to_the_application()
    {
        var applicationClock = Factory.Services.GetRequiredService<TimeProvider>();
        var before = applicationClock.GetUtcNow();

        Time.Advance(TimeSpan.FromHours(3));

        applicationClock.GetUtcNow().ShouldBe(before.AddHours(3));
    }
}
