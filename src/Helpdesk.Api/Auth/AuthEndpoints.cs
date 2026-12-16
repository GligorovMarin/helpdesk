using Helpdesk.Api.Data;
using Helpdesk.Api.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Helpdesk.Api.Auth;

public record RegisterRequest(string? Email, string? Password);

public static class AuthEndpoints
{
    private const int MinPasswordLength = 10;

    public static void MapAuth(this WebApplication app)
    {
        app.MapPost("/auth/register", async (RegisterRequest request, HelpdeskDbContext db, IPasswordHasher<User> hasher) =>
        {
            var email = request.Email?.Trim().ToLowerInvariant();
            var password = request.Password;

            var errors = new Dictionary<string, string[]>();
            if (!LooksLikeAnEmail(email))
                errors["email"] = ["Enter a valid email address."];
            if (password is null || password.Length < MinPasswordLength)
                errors["password"] = [$"Use at least {MinPasswordLength} characters."];
            if (errors.Count > 0 || email is null || password is null)
                return Results.ValidationProblem(errors);

            var user = new User { Email = email, PasswordHash = "", Role = Role.Customer };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Users.Add(user);

            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "That email is already registered.");
            }

            return Results.Json(new { user.Id, user.Email, Role = user.Role.ToString() }, statusCode: 201);
        });
    }

    private static bool LooksLikeAnEmail(string? email)
    {
        if (string.IsNullOrEmpty(email) || email.Length > 254 || email.Any(char.IsWhiteSpace))
            return false;

        var at = email.IndexOf('@');
        return at > 0 && at == email.LastIndexOf('@') && email.IndexOf('.', at) > at + 1 && !email.EndsWith('.');
    }
}
