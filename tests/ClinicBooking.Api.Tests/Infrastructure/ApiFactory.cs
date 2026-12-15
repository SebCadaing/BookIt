using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace ClinicBooking.Api.Tests.Infrastructure;

/// <summary>
/// Hosts the real API in-process against the shared PostgreSQL test container,
/// with a controllable clock.
/// </summary>
public sealed class ApiFactory(string connectionString, bool autoMigrate = true) : WebApplicationFactory<Program>
{
    /// <summary>The clock the application sees. Starts at a fixed instant; tests advance it explicitly.</summary>
    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2030, 1, 15, 0, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("Database:AutoMigrate", autoMigrate ? "true" : "false");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Time);
        });
    }
}
