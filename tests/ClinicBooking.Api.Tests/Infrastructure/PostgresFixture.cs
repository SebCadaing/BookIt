using Npgsql;
using Respawn;
using Respawn.Graph;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(ClinicBooking.Api.Tests.Infrastructure.PostgresFixture))]

namespace ClinicBooking.Api.Tests.Infrastructure;

/// <summary>
/// One PostgreSQL container for the whole test run. Tests share it and reset data between tests.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("clinic_booking_test")
        .Build();

    private Respawner? _respawner;

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        try
        {
            await _container.StartAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Could not start the PostgreSQL test container. Integration tests need Docker to be running "
                + "(in WSL, enable Docker Desktop's WSL integration for this distro).",
                ex);
        }
    }

    /// <summary>
    /// Deletes all rows, keeping the schema and the migration history. Call after the schema exists,
    /// that is, after the application has started and applied its migrations.
    /// </summary>
    public async ValueTask ResetAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        _respawner ??= await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = ["public"],
            TablesToIgnore = [new Table("__EFMigrationsHistory")],
        });

        await _respawner.ResetAsync(connection);
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
