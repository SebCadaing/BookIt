using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ClinicBooking.Api.Infrastructure.Persistence;

/// <summary>
/// Used only by <c>dotnet ef</c>. Generating migrations does not connect to the database,
/// so the placeholder connection string is enough unless ConnectionStrings__Default is set.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Host=localhost;Database=clinic_booking_design_time";

        var options = new DbContextOptionsBuilder<AppDbContext>().ConfigureNpgsql(connectionString);
        return new AppDbContext((DbContextOptions<AppDbContext>)options.Options);
    }
}
