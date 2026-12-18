using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Helpdesk.Tests;

// Starts the real API with test settings: the test database, a test signing key and, if given, a fixed clock.
public class ApiFactory : WebApplicationFactory<Program>
{
    public string? ConnectionString { get; init; }
    public string JwtKey { get; init; } = "a-test-only-signing-key-of-at-least-32-chars";
    public TimeProvider? Clock { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Jwt:Key", JwtKey);
        if (ConnectionString is not null)
            builder.UseSetting("ConnectionStrings:Default", ConnectionString);

        if (Clock is not null)
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton(Clock);
            });
    }
}

public class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
