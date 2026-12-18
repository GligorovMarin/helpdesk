using Helpdesk.Api.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Helpdesk.Tests;

// Gives tests a real PostgreSQL database, rebuilt from the migrations once per test run.
public class DatabaseFixture : IAsyncLifetime
{
    public static string BaseConnectionString { get; } = Environment.GetEnvironmentVariable("HELPDESK_TEST_DB")
        ?? "Host=localhost;Port=5440;Database=helpdesk_test;Username=helpdesk;Password=helpdesk";

    public string ConnectionString { get; } = BaseConnectionString;

    public DatabaseFixture()
    {
        // The setup deletes data, so it must never run against the development database.
        var name = new NpgsqlConnectionStringBuilder(ConnectionString).Database;
        if (name is null || !name.Contains("test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Refusing to use database '{name}': its name must contain 'test'.");
    }

    public HelpdeskDbContext NewContext() =>
        new(new DbContextOptionsBuilder<HelpdeskDbContext>().UseNpgsql(ConnectionString).Options);

    public async Task InitializeAsync()
    {
        await using var db = NewContext();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    public async Task ResetAsync()
    {
        await using var db = NewContext();
        await db.Users.ExecuteDeleteAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

[CollectionDefinition("database")]
public class DatabaseCollection : ICollectionFixture<DatabaseFixture>;
