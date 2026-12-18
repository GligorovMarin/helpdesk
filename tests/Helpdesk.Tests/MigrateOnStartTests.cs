using Helpdesk.Api.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Helpdesk.Tests;

// Uses its own throwaway database, so it never disturbs the one the other tests share.
public class MigrateOnStartTests : IAsyncLifetime
{
    private static readonly string ConnectionString =
        new NpgsqlConnectionStringBuilder(DatabaseFixture.BaseConnectionString) { Database = "helpdesk_test_startup" }.ConnectionString;

    private static HelpdeskDbContext NewContext() =>
        new(new DbContextOptionsBuilder<HelpdeskDbContext>().UseNpgsql(ConnectionString).Options);

    public Task InitializeAsync() => DropAsync();

    public Task DisposeAsync() => DropAsync();

    [Fact]
    public async Task Starting_in_development_creates_the_tables()
    {
        using (var factory = new ApiFactory { ConnectionString = ConnectionString, HostEnvironment = "Development" })
            factory.CreateClient();

        await using var db = NewContext();
        Assert.False(await db.Users.AnyAsync());
    }

    [Fact]
    public async Task Starting_in_production_leaves_the_database_alone()
    {
        using (var factory = new ApiFactory { ConnectionString = ConnectionString, HostEnvironment = "Production" })
            factory.CreateClient();

        await using var db = NewContext();
        Assert.False(await db.Database.CanConnectAsync());
    }

    private static async Task DropAsync()
    {
        await using var db = NewContext();
        await db.Database.EnsureDeletedAsync();
    }
}
