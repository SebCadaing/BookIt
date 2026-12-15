using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Api.Infrastructure.Persistence;

public static class PersistenceExtensions
{
    public const string ConnectionStringName = "Default";

    /// <summary>Shared by the runtime registration and the design-time factory so both build the same model.</summary>
    internal static DbContextOptionsBuilder ConfigureNpgsql(this DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();

    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        // Resolved lazily so configuration added after startup (tests, user-secrets) is honoured.
        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            var connectionString = serviceProvider.GetRequiredService<IConfiguration>()
                .GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException($"Connection string 'ConnectionStrings:{ConnectionStringName}' is not configured.");
            options.ConfigureNpgsql(connectionString);
        });

        services.AddDataProtection()
            .SetApplicationName("ClinicBooking")
            .PersistKeysToDbContext<AppDbContext>();

        return services;
    }
}
