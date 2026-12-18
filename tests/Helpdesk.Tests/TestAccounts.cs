using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Helpdesk.Api.Users;
using Microsoft.AspNetCore.Identity;

namespace Helpdesk.Tests;

// Creates users with a chosen role straight in the database, the way the first admin would be created.
public static class TestAccounts
{
    public const string Password = "S3cure-pass!";

    public static async Task AddUserAsync(DatabaseFixture database, string email, Role role)
    {
        await using var db = database.NewContext();
        var user = new User { Email = email, PasswordHash = "", Role = role };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
    }

    public static async Task<HttpClient> SignedInClientAsync(ApiFactory factory, string email)
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/auth/login", new { email, password = Password });
        var token = JsonDocument.Parse(await login.Content.ReadAsStringAsync()).RootElement.GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
