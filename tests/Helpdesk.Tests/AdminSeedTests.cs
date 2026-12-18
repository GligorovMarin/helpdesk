using System.Net;
using System.Net.Http.Json;
using Helpdesk.Api.Users;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Tests;

[Collection("database")]
public class AdminSeedTests(DatabaseFixture database)
{
    private ApiFactory FactoryWith(params (string Key, string Value)[] settings) => new()
    {
        ConnectionString = database.ConnectionString,
        Settings = settings.ToDictionary(s => s.Key, s => s.Value)
    };

    [Fact]
    public async Task The_first_admin_is_created_from_configuration_and_can_log_in()
    {
        await database.ResetAsync();
        using var factory = FactoryWith(("Admin:Email", " Boss@Example.com "), ("Admin:Password", "S3cure-pass!"));

        var client = factory.CreateClient();

        await using var db = database.NewContext();
        var admin = await db.Users.SingleAsync();
        Assert.Equal("boss@example.com", admin.Email);
        Assert.Equal(Role.Admin, admin.Role);
        var login = await client.PostAsJsonAsync("/auth/login", new { email = "boss@example.com", password = "S3cure-pass!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task A_second_admin_is_not_created_when_one_exists()
    {
        await database.ResetAsync();
        await TestAccounts.AddUserAsync(database, "boss@example.com", Role.Admin);
        using var factory = FactoryWith(("Admin:Email", "other@example.com"), ("Admin:Password", "S3cure-pass!"));

        factory.CreateClient();

        await using var db = database.NewContext();
        Assert.Equal("boss@example.com", (await db.Users.SingleAsync()).Email);
    }

    [Fact]
    public async Task Nothing_is_created_without_configuration()
    {
        await database.ResetAsync();
        using var factory = FactoryWith();

        factory.CreateClient();

        await using var db = database.NewContext();
        Assert.Empty(await db.Users.ToListAsync());
    }

    [Fact]
    public async Task A_short_admin_password_stops_the_app_from_starting()
    {
        await database.ResetAsync();
        using var factory = FactoryWith(("Admin:Email", "boss@example.com"), ("Admin:Password", "short"));

        Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
    }
}
