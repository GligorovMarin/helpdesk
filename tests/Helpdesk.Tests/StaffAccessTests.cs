using System.Net;
using Helpdesk.Api.Users;

namespace Helpdesk.Tests;

[Collection("database")]
public class StaffAccessTests(DatabaseFixture database) : IDisposable
{
    private readonly ApiFactory factory = new() { ConnectionString = database.ConnectionString };

    public void Dispose() => factory.Dispose();

    [Theory]
    [InlineData(Role.Customer, HttpStatusCode.Forbidden)]
    [InlineData(Role.Agent, HttpStatusCode.OK)]
    [InlineData(Role.Admin, HttpStatusCode.OK)]
    public async Task Only_staff_can_use_a_staff_endpoint(Role role, HttpStatusCode expected)
    {
        await database.ResetAsync();
        await TestAccounts.AddUserAsync(database, "person@example.com", role);
        var client = await TestAccounts.SignedInClientAsync(factory, "person@example.com");

        var response = await client.GetAsync("/staff/ping");

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task A_staff_endpoint_needs_a_token()
    {
        var response = await factory.CreateClient().GetAsync("/staff/ping");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
