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
        factory = new ApiFactory { ConnectionString = database.ConnectionString };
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

    [Fact]
    public async Task A_second_registration_with_the_same_email_is_a_conflict()
    {
        await database.ResetAsync();
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/auth/register", new { email = "ana@example.com", password = "S3cure-pass!" });

        var response = await client.PostAsJsonAsync("/auth/register", new { email = "ana@example.com", password = "Other-pass-123" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task The_email_is_compared_without_case_and_stored_in_lower_case()
    {
        await database.ResetAsync();
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/auth/register", new { email = " Ana@Example.com ", password = "S3cure-pass!" });

        var response = await client.PostAsJsonAsync("/auth/register", new { email = "ana@example.com", password = "S3cure-pass!" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await using var db = database.NewContext();
        Assert.Equal("ana@example.com", (await db.Users.SingleAsync()).Email);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("two@@example.com")]
    [InlineData("no-dot@example")]
    public async Task An_invalid_email_is_rejected(string email)
    {
        await database.ResetAsync();

        var response = await factory.CreateClient()
            .PostAsJsonAsync("/auth/register", new { email, password = "S3cure-pass!" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var db = database.NewContext();
        Assert.Empty(await db.Users.ToListAsync());
    }

    [Fact]
    public async Task A_short_password_is_rejected()
    {
        await database.ResetAsync();

        var response = await factory.CreateClient()
            .PostAsJsonAsync("/auth/register", new { email = "ana@example.com", password = "short" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_body_with_missing_fields_is_rejected()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/auth/register", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
