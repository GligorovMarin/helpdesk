using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Helpdesk.Tests;

[Collection("database")]
public class LoginTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    private readonly DatabaseFixture database;
    private readonly ApiFactory factory;

    public LoginTests(DatabaseFixture database)
    {
        this.database = database;
        factory = new ApiFactory { ConnectionString = database.ConnectionString, Clock = new FixedClock(Now) };
    }

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Logging_in_returns_a_token_for_that_user()
    {
        await database.ResetAsync();
        var client = factory.CreateClient();
        var registered = await client.PostAsJsonAsync("/auth/register", new { email = "ana@example.com", password = "S3cure-pass!" });
        var userId = JsonDocument.Parse(await registered.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetString();

        var response = await client.PostAsJsonAsync("/auth/login", new { email = "Ana@example.com", password = "S3cure-pass!" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        var token = new JsonWebTokenHandler().ReadJsonWebToken(body.GetProperty("accessToken").GetString());
        Assert.Equal(userId, token.Subject);
        Assert.Equal("Customer", token.Claims.Single(c => c.Type == "role").Value);
        Assert.Equal(Now.UtcDateTime, token.IssuedAt);
        Assert.Equal(Now.AddHours(1).UtcDateTime, token.ValidTo);
    }

    [Fact]
    public async Task A_wrong_password_and_an_unknown_email_get_the_same_answer()
    {
        await database.ResetAsync();
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/auth/register", new { email = "ana@example.com", password = "S3cure-pass!" });

        var wrongPassword = await client.PostAsJsonAsync("/auth/login", new { email = "ana@example.com", password = "not-the-password" });
        var unknownEmail = await client.PostAsJsonAsync("/auth/login", new { email = "nobody@example.com", password = "S3cure-pass!" });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(await Shape(wrongPassword), await Shape(unknownEmail));
    }

    // The problem body carries a per-request trace id, so compare only the fields that should match.
    private static async Task<string> Shape(HttpResponseMessage response)
    {
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        return $"{body.GetProperty("status")} {body.GetProperty("title")}";
    }
}
