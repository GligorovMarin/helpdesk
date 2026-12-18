using Helpdesk.Api.Auth;
using Helpdesk.Api.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Api.Users;

public static class AdminSeed
{
    // Creates the first admin from Admin:Email and Admin:Password, only if both are set and no admin exists yet.
    public static async Task EnsureAdminAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var email = config["Admin:Email"]?.Trim().ToLowerInvariant();
        var password = config["Admin:Password"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            return;

        if (password.Length < PasswordRules.MinLength)
            throw new InvalidOperationException($"Admin:Password must be at least {PasswordRules.MinLength} characters long.");

        var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
        if (await db.Users.AnyAsync(u => u.Role == Role.Admin))
            return;

        var admin = new User { Email = email, PasswordHash = "", Role = Role.Admin };
        admin.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>().HashPassword(admin, password);
        db.Users.Add(admin);
        await db.SaveChangesAsync();
    }
}
