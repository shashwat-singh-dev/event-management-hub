using System.Text;
using System.Text.Json.Serialization;
using EventManagement.Api.Middleware;
using EventManagement.Api.Services;
using EventManagement.Application.Auth;
using EventManagement.Application.Common;
using EventManagement.Infrastructure;
using EventManagement.Infrastructure.Identity;
using EventManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ---- Database + Identity (see EventManagement.Infrastructure/DependencyInjection.cs) ----
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
builder.Services.AddInfrastructure(connectionString);

// ---- JWT ----
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwt = jwtSection.Get<JwtSettings>() ?? new JwtSettings();
if (string.IsNullOrWhiteSpace(jwt.SecretKey) || jwt.SecretKey.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:SecretKey is missing or shorter than 32 characters. " +
        "Set it with 'dotnet user-secrets' locally, or an environment variable on Azure.");
}
builder.Services.Configure<JwtSettings>(jwtSection);
builder.Services.AddSingleton<ITokenService, JwtTokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // keep short claim names like "sub" and "role"
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "name",
            RoleClaimType = "role"
        };

        // A deactivated user must stop working immediately, not when their token expires.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var userId = context.Principal?.FindFirst("sub")?.Value;
                var userManager = context.HttpContext.RequestServices
                    .GetRequiredService<UserManager<ApplicationUser>>();

var user = userId is null ? null : await userManager.FindByIdAsync(userId);
if (user is null || !user.IsActive)
{
    context.Fail("The account is inactive or no longer exists.");
    return;
}

// A role change by an admin must take effect immediately, not when the token expires.
var currentRoles = await userManager.GetRolesAsync(user);
var tokenRoles = context.Principal!.FindAll("role").Select(c => c.Value);
if (!currentRoles.OrderBy(r => r).SequenceEqual(tokenRoles.OrderBy(r => r)))
    context.Fail("Your roles have changed. Please log in again.");
            }
        };
    });

builder.Services.AddAuthorization();

// ---- CORS (lets the React app call the API) ----
var allowedOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

// ---- MVC, errors, docs, health ----
builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

// Create roles, the admin account, categories and demo events (safe to run on every start).
var seedOptions = builder.Configuration.GetSection("Seed").Get<SeedOptions>() ?? new SeedOptions();
await DbSeeder.SeedAsync(app.Services, seedOptions);

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

// Serve the built React app (copied into wwwroot at publish time).
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

// Unknown /api/... URLs stay real 404s. Every other unknown URL (for example /events/5)
// gets the React app, so refreshing or sharing a deep link works.
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();
