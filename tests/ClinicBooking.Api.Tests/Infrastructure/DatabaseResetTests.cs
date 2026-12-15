using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Api.Tests.Infrastructure;

/// <summary>
/// Both tests assert an empty table first and then write a row. Whichever runs second
/// only passes if the database was reset between tests.
/// </summary>
public class DatabaseResetTests(PostgresFixture database) : ApiTestBase(database)
{
    [Fact]
    public Task Test_A_sees_an_empty_table_then_writes_a_row() => AssertEmptyThenWriteAsync();

    [Fact]
    public Task Test_B_sees_an_empty_table_then_writes_a_row() => AssertEmptyThenWriteAsync();

    private async Task AssertEmptyThenWriteAsync()
    {
        var ct = TestContext.Current.CancellationToken;

        await ExecuteDbAsync(async db =>
        {
            (await db.DataProtectionKeys.CountAsync(ct)).ShouldBe(0);

            db.DataProtectionKeys.Add(new DataProtectionKey { FriendlyName = "test-key", Xml = "<key />" });
            await db.SaveChangesAsync(ct);
        });
    }
}
