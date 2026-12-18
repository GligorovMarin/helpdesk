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
    public string HostEnvironment { get; init; } = "Testing";
    public Dictionary<string, string> Settings { get; init; } = [];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(HostEnvironment);
        builder.UseSetting("Jwt:Key", JwtKey);
        if (ConnectionString is not null)
            builder.UseSetting("ConnectionStrings:Default", ConnectionString);

        foreach (var (key, value) in Settings)
            builder.UseSetting(key, value);

        if (Clock is not null)
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton(Clock);
            });
    }
}

// A clock the test controls: it stands still until the test moves it.
public class TestClock(DateTimeOffset now) : TimeProvider
{
    public void Advance(TimeSpan time) => now += time;

    public override DateTimeOffset GetUtcNow() => now;
}
