using Helpdesk.Api.Users;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Tests;

[Collection("database")]
public class UserTests(DatabaseFixture database)
{
    [Fact]
    public async Task Two_users_cannot_share_an_email()
    {
        await database.ResetAsync();

        await using var first = database.NewContext();
        first.Users.Add(NewUser("ana@example.com"));
        await first.SaveChangesAsync();

        await using var second = database.NewContext();
        second.Users.Add(NewUser("ana@example.com"));
        await Assert.ThrowsAsync<DbUpdateException>(() => second.SaveChangesAsync());
    }

    private static User NewUser(string email) =>
        new() { Email = email, PasswordHash = "not-a-real-hash", Role = Role.Customer };
}
