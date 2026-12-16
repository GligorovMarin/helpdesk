using Helpdesk.Api.Data;
using Helpdesk.Api.Users;
using Microsoft.AspNetCore.Identity;

namespace Helpdesk.Api.Auth;

public record RegisterRequest(string Email, string Password);

public static class AuthEndpoints
{
    public static void MapAuth(this WebApplication app)
    {
        app.MapPost("/auth/register", async (RegisterRequest request, HelpdeskDbContext db, IPasswordHasher<User> hasher) =>
        {
            var user = new User { Email = request.Email, PasswordHash = "", Role = Role.Customer };
            user.PasswordHash = hasher.HashPassword(user, request.Password);

            db.Users.Add(user);
            await db.SaveChangesAsync();

            return Results.Json(new { user.Id, user.Email, Role = user.Role.ToString() }, statusCode: 201);
        });
    }
}
