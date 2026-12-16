using Helpdesk.Api.Auth;
using Helpdesk.Api.Data;
using Helpdesk.Api.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<HelpdeskDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

var app = builder.Build();

app.MapGet("/health", () => new { status = "ok" });
app.MapAuth();

app.Run();

public partial class Program;
