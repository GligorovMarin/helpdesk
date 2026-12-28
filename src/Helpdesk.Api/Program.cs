using Helpdesk.Api.Auth;
using Helpdesk.Api.Data;
using Helpdesk.Api.Sla;
using Helpdesk.Api.Users;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<HelpdeskDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TokenService>();

// The signing key comes from configuration; the app refuses to start without a long enough one.
builder.Services.AddOptions<JwtOptions>()
    .BindConfiguration("Jwt")
    .Validate(o => o.Key.Length >= 32, "Jwt:Key must be set and at least 32 characters long.")
    .ValidateOnStart();

builder.Services.AddBusinessCalendar();

builder.Services.AddSingleton<IConfigureOptions<JwtBearerOptions>, ConfigureJwtBearer>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

// Every endpoint needs a signed-in user unless it says AllowAnonymous.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(Policies.Staff, policy => policy.RequireRole(nameof(Role.Agent), nameof(Role.Admin)));

var app = builder.Build();

// In development the database is brought up to date on start. Elsewhere migrations are run on purpose, not on every start.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>().Database.Migrate();
}

await AdminSeed.EnsureAdminAsync(app.Services);

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => new { status = "ok" }).AllowAnonymous();
app.MapAuth();
app.MapGet("/staff/ping", () => new { status = "ok" }).RequireAuthorization(Policies.Staff);

app.Run();

public partial class Program;
