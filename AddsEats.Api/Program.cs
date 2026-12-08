using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using AddsEats.Api.Common;
using AddsEats.Api.Authorization;
using AddsEats.Api.Configurarions;
using AddsEats.Api.Data;
using AddsEats.Api.Filters;
using AddsEats.Api.Middleware;
using AddsEats.Api.Models;
using AddsEats.Api.Services;
using AddsEats.Api.Services.Diagnostics;
using AddsEats.Api.Services.FileServices;
using AddsEats.Api.Services.MenuItemServices;
using AddsEats.Api.Services.NotificationServices;
using AddsEats.Api.Services.OrderServices;
using AddsEats.Api.Services.RestaurantServices;
using AddsEats.Api.Services.UserServices;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
{
    // Exercise 7: Global audit filter logging action name and bound arguments
    options.Filters.Add<AuditActionFilter>();
})
.AddJsonOptions(options =>
{
    // Order status and future enums are returned as readable strings.
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Data Source=addseats.db";

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

// Keep automatic model-validation failures on the same Error contract as the rest of the API.
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var messages = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .SelectMany(entry => entry.Value!.Errors.Select(error =>
                string.IsNullOrWhiteSpace(error.ErrorMessage)
                    ? $"{entry.Key}: invalid value"
                    : $"{entry.Key}: {error.ErrorMessage}"))
            .ToList();

        var error = new Error(
            "ValidationFailed",
            messages.Count > 0 ? string.Join(" | ", messages) : "The request is invalid.",
            StatusCodes.Status400BadRequest);

        return new BadRequestObjectResult(error);
    };
});

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddScoped<IScopedStateService, ScopedStateService>();
builder.Services.AddScoped<IMenuItemServices, MenuItemServices>();
builder.Services.AddScoped<IRestaurantServices, RestaurantServices>();
builder.Services.AddScoped<IOrderServices, OrderServices>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<FileAssetService>();
builder.Services.AddSingleton<IAuthorizationHandler, OrderOwnerHandler>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IFileStorage, FileStorage>();
builder.Services.AddSingleton<EmailTemplateRenderer>();
builder.Services.AddSingleton<IEmailSender, EmailSender>();
builder.Services.AddScoped<OrderConfirmationEmailService>();

var jwtSigningKey = builder.Configuration["Jwt:SigningKey"];
var generatedJwtSigningKey = false;

if (string.IsNullOrWhiteSpace(jwtSigningKey))
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Jwt:SigningKey must be configured outside Development (user-secrets or environment variables).");
    }

    // Ephemeral development-only key. Tokens become invalid when the process restarts.
    jwtSigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    generatedJwtSigningKey = true;
}

if (Encoding.UTF8.GetByteCount(jwtSigningKey) < 32)
{
    throw new InvalidOperationException("Jwt:SigningKey must be at least 32 bytes long.");
}

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection("Jwt"))
    .PostConfigure(options => options.SigningKey = jwtSigningKey)
    .Validate(options => !string.IsNullOrWhiteSpace(options.SigningKey), "Jwt:SigningKey is required.")
    .ValidateOnStart();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "addiseats-api",
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "addiseats-client",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSigningKey))
    };
});

builder.Services.AddAuthorization(options =>
{
    // options.AddPolicy("Customer", policy => policy.RequireRole("Customer"));
    // options.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
    options.AddPolicy("VerifiedCustomer",policy=>{
        policy.RequireRole("Customer");
        policy.RequireClaim("IsVerified","true");
    });

    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var adminApiKey = builder.Configuration["Admin:ApiKey"];
var generatedAdminApiKey = false;

if (string.IsNullOrWhiteSpace(adminApiKey))
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Admin:ApiKey must be configured outside Development (user-secrets or environment variables).");
    }

    adminApiKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
    builder.Configuration["Admin:ApiKey"] = adminApiKey;
    generatedAdminApiKey = true;
}

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "AddsEats API",
        Version = "v1",
        Description = "REST API for discovering Ethiopian restaurants, browsing menus (with VAT), placing orders, and authenticating demo users.",
        Contact = new OpenApiContact
        {
            Name = "AddsEats Team"
        },
        License = new OpenApiLicense
        {
            Name = "MIT"
        }
    });

    // XML comments from controllers and DTOs are rendered as summaries in Swagger UI.
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT access token from POST /api/auth/login. Enter only the token, without the 'Bearer ' prefix."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecuritySchemeReference("Bearer", document),
            new List<string>()
        }
    });
});

var app = builder.Build();

if (generatedJwtSigningKey)
{
    app.Logger.LogWarning(
        "Jwt:SigningKey is not configured. Using an ephemeral development key; tokens will be invalid after a restart.");
}

if (generatedAdminApiKey)
{
    app.Logger.LogWarning(
        "Admin:ApiKey is not configured. Generated development admin key: {AdminApiKey}",
        adminApiKey);
}

// Apply migrations and seed the demo data before accepting requests.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
    await DbSeeder.SeedAsync(db, hasher);
}

// Middleware pipeline (Exercise 1, 2, 3)
app.UseCorrelationId();
app.UseRequestTiming();
app.UseExceptionHandling();
app.UseScopedServiceExperiment();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "AddsEats API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

// Exercise 4: ApiKeyMiddleware applied strictly to the /admin branch via app.Map
app.Map("/admin", adminApp =>
{
    adminApp.UseMiddleware<ApiKeyMiddleware>();

    adminApp.Run(async context =>
    {
        // The API key proves the caller is a trusted integration; the JWT proves
        // which user is acting. Both are required for the admin branch.
        if (context.User.Identity?.IsAuthenticated != true)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new Error(
                "Unauthorized",
                "A valid bearer token is required for the admin area.",
                StatusCodes.Status401Unauthorized));
            return;
        }

        if (!context.User.IsInRole("Admin"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new Error(
                "Forbidden",
                "Only users in the Admin role may access the admin area.",
                StatusCodes.Status403Forbidden));
            return;
        }

        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            status = "Success",
            message = "Welcome to the secure AddsEats Admin area.",
            serverTimeUtc = DateTime.UtcNow
        });
    });
});

app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.MapGet("/api/diagnostics/slow", async () =>
    {
        await Task.Delay(1050);
        return Results.Ok(new { message = "Simulated slow response" });
    });
}

app.Run();

/// <summary>
/// Entry-point marker used by integration tests (WebApplicationFactory).
/// </summary>
public partial class Program;

