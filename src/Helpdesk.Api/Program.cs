using Helpdesk.Api.Auth;
using Helpdesk.Api.Data;
using Helpdesk.Api.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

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

var app = builder.Build();

app.MapGet("/health", () => new { status = "ok" });
app.MapAuth();

app.Run();

public partial class Program;
