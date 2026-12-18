using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Helpdesk.Tests;

[Collection("database")]
public class ProtectedEndpointTests : IDisposable
{
    private readonly DatabaseFixture database;
    private readonly TestClock clock = new(new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero));
    private readonly ApiFactory factory;

    public ProtectedEndpointTests(DatabaseFixture database)
    {
        this.database = database;
        factory = new ApiFactory { ConnectionString = database.ConnectionString, Clock = clock };
    }

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task A_request_without_a_token_is_unauthorized()
    {
        var response = await factory.CreateClient().GetAsync("/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_valid_token_identifies_the_caller()
    {
        await database.ResetAsync();
        var (client, userId) = await RegisterAndLogIn();

        var response = await client.GetAsync("/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(userId, body.GetProperty("id").GetString());
        Assert.Equal("Customer", body.GetProperty("role").GetString());
    }

    [Fact]
    public async Task A_token_stops_working_when_it_expires()
    {
        await database.ResetAsync();
        var (client, _) = await RegisterAndLogIn();

        clock.Advance(TimeSpan.FromMinutes(59));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/auth/me")).StatusCode);

        clock.Advance(TimeSpan.FromMinutes(2));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/me")).StatusCode);
    }

    [Fact]
    public async Task A_token_signed_with_another_key_is_rejected()
    {
        var forged = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "helpdesk",
            Audience = "helpdesk",
            Claims = new Dictionary<string, object> { ["sub"] = Guid.NewGuid().ToString(), ["role"] = "Admin" },
            IssuedAt = clock.GetUtcNow().UtcDateTime,
            NotBefore = clock.GetUtcNow().UtcDateTime,
            Expires = clock.GetUtcNow().AddHours(1).UtcDateTime,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes("a-different-key-that-is-long-enough-xx")), SecurityAlgorithms.HmacSha256)
        });
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", forged);

        var response = await client.GetAsync("/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<(HttpClient Client, string? UserId)> RegisterAndLogIn()
    {
        var client = factory.CreateClient();
        var registered = await client.PostAsJsonAsync("/auth/register", new { email = "ana@example.com", password = "S3cure-pass!" });
        var userId = JsonDocument.Parse(await registered.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetString();

        var login = await client.PostAsJsonAsync("/auth/login", new { email = "ana@example.com", password = "S3cure-pass!" });
        var token = JsonDocument.Parse(await login.Content.ReadAsStringAsync()).RootElement.GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, userId);
    }
}
