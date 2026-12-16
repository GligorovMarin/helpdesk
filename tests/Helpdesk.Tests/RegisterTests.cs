using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Helpdesk.Api.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Tests;

[Collection("database")]
public class RegisterTests : IDisposable
{
    private readonly DatabaseFixture database;
    private readonly ApiFactory factory;

    public RegisterTests(DatabaseFixture database)
    {
        this.database = database;
        factory = new ApiFactory(database.ConnectionString);
    }

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Registering_creates_a_customer()
    {
        await database.ResetAsync();

        var response = await factory.CreateClient()
            .PostAsJsonAsync("/auth/register", new { email = "ana@example.com", password = "S3cure-pass!" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("ana@example.com", body.GetProperty("email").GetString());
        Assert.Equal("Customer", body.GetProperty("role").GetString());
        Assert.False(body.TryGetProperty("passwordHash", out _));

        await using var db = database.NewContext();
        var user = await db.Users.SingleAsync();
        Assert.Equal(Role.Customer, user.Role);
    }

    [Fact]
    public async Task The_password_is_stored_as_a_hash()
    {
        await database.ResetAsync();

        await factory.CreateClient()
            .PostAsJsonAsync("/auth/register", new { email = "ana@example.com", password = "S3cure-pass!" });

        await using var db = database.NewContext();
        var stored = (await db.Users.SingleAsync()).PasswordHash;
        Assert.DoesNotContain("S3cure-pass!", stored);
        var check = new PasswordHasher<User>().VerifyHashedPassword(new User { Email = "", PasswordHash = "" }, stored, "S3cure-pass!");
        Assert.Equal(PasswordVerificationResult.Success, check);
    }
}
