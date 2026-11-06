using System.Text;
using AydoganERP.WebAPI.Middleware;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Services;
using BuildingBlocks.Application.Interfaces;
using Inventory.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TenantManagement.Domain.Entities;
using TenantManagement.Infrastructure.Data;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Identity.Infrastructure.Data;
using Identity.Infrastructure.Services;
using SystemReference.Infrastructure.Data;
using Serilog;
using Carter;
using MassTransit;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container.
builder.Services.AddOpenApi();

// Register Carter services
builder.Services.AddCarter();

// Register MassTransit (In-Memory provider for modular monolith)
builder.Services.AddMassTransit(x =>
{
    // Register consumer for TenantCreated event from Identity.Infrastructure
    x.AddConsumers(typeof(Identity.Infrastructure.Consumers.TenantCreatedConsumer).Assembly);

    x.UsingInMemory((context, cfg) =>
    {
        cfg.ConfigureEndpoints(context);
    });
});

// Register EventBus implementation
builder.Services.AddScoped<IEventBus, EventBus>();

// Register Scoped TenantContext
builder.Services.AddScoped<ITenantContext, TenantContext>();

// Register Identity Password Hasher & JWT Token Service
builder.Services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

// Register TenantManagement Master DbContext (no RLS)
builder.Services.AddDbContext<MasterDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("MasterDb")));

// Register Identity DbContext (no RLS)
builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("MasterDb")));

// Register Inventory DbContext (with RLS)
builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("AppDb")));

// Register SystemReference DbContext (no RLS)
builder.Services.AddDbContext<SystemReferenceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("AppDb")));

// Configure JWT Authentication
var jwtSecret = builder.Configuration["Jwt:Secret"] ?? "a_very_long_and_extremely_secure_secret_key_1234567890!";
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "AydoganERP",
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "AydoganERP.Client",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
    };
});

builder.Services.AddAuthorization();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Authentication middleware must execute BEFORE authorization and tenant resolution
app.UseAuthentication();
app.UseAuthorization();

// Tenant resolution middleware (seeds active tenant from custom header or JWT claims)
app.UseMiddleware<TenantResolutionMiddleware>();

// Basic health check
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy" }));

// Map Carter Routes automatically (scans all referenced assembly modules implementing ICarterModule)
app.MapCarter();

// Apply Migrations and Seed Default Data on Startup
using (var scope = app.Services.CreateScope())
{
    // 1. Master DB (Tenants)
    var masterDb = scope.ServiceProvider.GetRequiredService<MasterDbContext>();
    try
    {
        masterDb.Database.Migrate();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Migration Error] Master DB: {ex.Message}");
    }

    // 2. Identity DB (Users/Roles)
    var identityDb = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    try
    {
        identityDb.Database.Migrate();

        // Seed default system permissions
        var defaultPermissions = new List<Identity.Domain.Entities.Permission>
        {
            new("product.create", "Allows creating inventory products"),
            new("product.read", "Allows reading inventory products"),
            new("product.update", "Allows modifying inventory products"),
            new("product.delete", "Allows deleting inventory products"),
            new("user.invite", "Allows inviting new users to the tenant"),
            new("tenant.edit", "Allows modifying tenant details")
        };

        foreach (var perm in defaultPermissions)
        {
            if (!identityDb.Permissions.Any(p => p.Code == perm.Code))
            {
                identityDb.Permissions.Add(perm);
            }
        }
        identityDb.SaveChanges();

        // Seed default SuperAdmin user
        var superAdminEmail = "superadmin@aydoganerp.com";
        if (!identityDb.Users.Any(u => u.Email == superAdminEmail))
        {
            var defaultPasswordHash = passwordHasher.HashPassword("SuperAdminPassword123!");
            var superAdminUser = new User(Guid.NewGuid(), superAdminEmail, defaultPasswordHash, isGlobalSuperAdmin: true);
            identityDb.Users.Add(superAdminUser);
            identityDb.SaveChanges();
            Console.WriteLine($"[Seed] Seeded default SuperAdmin user: {superAdminEmail}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Migration/Seed Error] Identity DB: {ex.Message}");
    }

    // 3. SystemReference DB (Cities/Districts lookups in App DB)
    var referenceDb = scope.ServiceProvider.GetRequiredService<SystemReferenceDbContext>();
    try
    {
        referenceDb.Database.Migrate();

        if (!referenceDb.Cities.Any())
        {
            var istanbul = new SystemReference.Domain.Entities.City(Guid.NewGuid(), "İstanbul", "34");
            var ankara = new SystemReference.Domain.Entities.City(Guid.NewGuid(), "Ankara", "06");
            var izmir = new SystemReference.Domain.Entities.City(Guid.NewGuid(), "İzmir", "35");

            referenceDb.Cities.AddRange(istanbul, ankara, izmir);
            referenceDb.SaveChanges();

            var districts = new List<SystemReference.Domain.Entities.District>
            {
                new(Guid.NewGuid(), istanbul.Id, "Kadıköy"),
                new(Guid.NewGuid(), istanbul.Id, "Beşiktaş"),
                new(Guid.NewGuid(), ankara.Id, "Çankaya"),
                new(Guid.NewGuid(), ankara.Id, "Kızılay"),
                new(Guid.NewGuid(), izmir.Id, "Konak"),
                new(Guid.NewGuid(), izmir.Id, "Karşıyaka")
            };
            referenceDb.Districts.AddRange(districts);
            referenceDb.SaveChanges();
            Console.WriteLine("[Seed] Seeded lookup data (Cities & Districts)");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Migration Error] Reference DB: {ex.Message}");
    }

    // 4. App DB (Inventory)
    var appDb = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    try
    {
        appDb.Database.Migrate();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Migration Error] App DB: {ex.Message}");
    }
}

app.Run();
