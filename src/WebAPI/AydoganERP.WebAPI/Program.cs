using System.Text;
using AydoganERP.WebAPI.Middleware;
using AydoganERP.WebAPI.Services;
using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using CompanySettings.Application;
using CompanySettings.Contracts;
using CompanySettings.Infrastructure.Data;
using CompanySettings.Infrastructure.Services;
using Customers.Application.Abstractions;
using Customers.Application.Behaviours;
using Customers.Application.Commands;
using Customers.Infrastructure.Data;
using EInvoice.Application;
using EInvoice.Application.Submissions;
using EInvoice.Infrastructure;
using EInvoice.Infrastructure.Data;
using EInvoice.Integrators.Bien;
using EInvoice.Integrators.MySoft;
using Finance.Application.Abstractions;
using Finance.Contracts;
using Finance.Application.Invoices;
using Finance.Infrastructure.Data;
using Finance.Infrastructure.Services;
using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Application.Behaviours;
using Inventory.Application.Products;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Outbox;
using BuildingBlocks.Infrastructure.Services;
using Inventory.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Shared.Application.Abstractions;
using Shared.Application.Categories;
using Shared.Infrastructure.Data;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Companies;
using TenantManagement.Contracts;
using TenantManagement.Infrastructure.Data;
using TenantManagement.Infrastructure.Services;
using Identity.Application.Access;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Identity.Infrastructure.Data;
using Identity.Infrastructure.Services;
using SystemReference.Contracts;
using SystemReference.Infrastructure.Data;
using SystemReference.Infrastructure.Services;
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

// Application pipeline. Order matters: logging wraps validation, which runs before any transaction.
builder.Services.AddRequestPipeline(
    typeof(UnhandledExceptionBehaviour<,>),
    typeof(LoggingBehaviour<,>),
    typeof(ValidationBehaviour<,>),
    typeof(PerformanceBehaviour<,>),
    typeof(InventoryTransactionBehaviour<,>),
    typeof(CustomerTransactionBehaviour<,>),
    typeof(CompanySettingsTransactionBehaviour<,>),
    typeof(FinanceTransactionBehaviour<,>),
    typeof(SharedTransactionBehaviour<,>),
    typeof(EInvoiceTransactionBehaviour<,>));

builder.Services.AddRequestHandlers(typeof(CreateProductCommand).Assembly);
builder.Services.AddRequestHandlers(typeof(CreateCustomerCommand).Assembly);
builder.Services.AddRequestHandlers(typeof(CreateCompanyCommand).Assembly);
builder.Services.AddRequestHandlers(typeof(InviteUserCommand).Assembly);
builder.Services.AddRequestHandlers(typeof(CreateBankAccountCommand).Assembly);
builder.Services.AddRequestHandlers(typeof(CreateInvoiceCommand).Assembly);
builder.Services.AddRequestHandlers(typeof(CreateCategoryCommand).Assembly);
builder.Services.AddRequestHandlers(typeof(SendInvoiceCommand).Assembly);

// Users read the validation messages; FluentValidation ships Turkish ones.
FluentValidation.ValidatorOptions.Global.LanguageManager.Culture = new System.Globalization.CultureInfo("tr");
FluentValidation.ValidatorOptions.Global.DisplayNameResolver = AydoganERP.WebAPI.Validation.TurkishDisplayNames.Resolve;
builder.Services.AddValidatorsFromAssemblyContaining<CreateProductCommand>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateCustomerCommand>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateCompanyCommand>();
builder.Services.AddValidatorsFromAssemblyContaining<InviteUserCommand>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateBankAccountCommand>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateInvoiceCommand>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateCategoryCommand>();
builder.Services.AddValidatorsFromAssemblyContaining<SendInvoiceCommand>();

// Encrypts integrator credentials; a missing or malformed key stops startup below.
builder.Services.AddSingleton<ISecretProtector, AesGcmSecretProtector>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Register Carter services
builder.Services.AddCarter();

// Register MassTransit. Messages are durable in RabbitMQ, and publish confirms make the outbox
// mark a message as processed only after the broker has accepted it.
var rabbitMq = builder.Configuration.GetSection("RabbitMq");
string RequiredRabbitMqSetting(string key) => rabbitMq[key]
    ?? throw new InvalidOperationException($"RabbitMq:{key} is not configured.");

builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();
    x.AddConsumers(typeof(Identity.Infrastructure.Consumers.TenantCreatedConsumer).Assembly);

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(RequiredRabbitMqSetting("Host"), rabbitMq.GetValue<ushort>("Port", 5672), RequiredRabbitMqSetting("VirtualHost"), host =>
        {
            host.Username(RequiredRabbitMqSetting("Username"));
            host.Password(RequiredRabbitMqSetting("Password"));
        });

        cfg.UseMessageRetry(retry => retry.Interval(5, TimeSpan.FromSeconds(1)));
        cfg.ConfigureEndpoints(context);
    });
});

// Integration events leave through the outbox only, so they commit with the data that raised them.
builder.Services.AddScoped<ITenantProvisioningService, TenantProvisioningService>();
builder.Services.AddScoped<ITenantDirectory, TenantDirectory>();
builder.Services.AddScoped<IEInvoiceCredentialStore, EInvoiceCredentialStore>();
builder.Services.AddScoped<ITenantManagementDbContext>(provider => provider.GetRequiredService<MasterDbContext>());
builder.Services.AddHostedService<OutboxProcessor<MasterDbContext>>();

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

builder.Services.AddScoped<IIdentityDbContext>(provider => provider.GetRequiredService<IdentityDbContext>());
builder.Services.AddScoped<ITenantMemberDirectory, TenantMemberDirectory>();
builder.Services.AddScoped<ITenantAdminOnboarding, TenantAdminOnboarding>();
builder.Services.AddScoped<AccessGuard>();

// Register Inventory DbContext (with RLS)
builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("AppDb")));

builder.Services.AddScoped<IInventoryDbContext>(provider => provider.GetRequiredService<InventoryDbContext>());
builder.Services.AddScoped<Inventory.Contracts.IProductSalesTerms, Inventory.Infrastructure.Services.ProductSalesTerms>();

// Register Customers DbContext (with RLS)
builder.Services.AddDbContext<CustomerDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("AppDb"),
        npgsql => npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
builder.Services.AddScoped<ICustomerDbContext>(provider => provider.GetRequiredService<CustomerDbContext>());

// Register Company Settings DbContext (with RLS)
builder.Services.AddDbContext<CompanySettingsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("AppDb")));
builder.Services.AddScoped<ICompanySettingsDbContext>(provider => provider.GetRequiredService<CompanySettingsDbContext>());
builder.Services.AddScoped<IDocumentNumberAllocator, DocumentNumberAllocator>();

// Register SystemReference DbContext (no RLS)
builder.Services.AddDbContext<SystemReferenceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("AppDb")));
builder.Services.AddScoped<IPlaceDirectory, PlaceDirectory>();

// Register Finance DbContext (with RLS)
builder.Services.AddDbContext<FinanceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("AppDb")));
builder.Services.AddScoped<IFinanceDbContext>(provider => provider.GetRequiredService<FinanceDbContext>());
builder.Services.AddScoped<IInvoiceDocumentReader, InvoiceDocumentReader>();
builder.Services.AddScoped<IPurchaseInvoiceImporter, PurchaseInvoiceImporter>();
builder.Services.AddScoped<IDespatchDocumentReader, DespatchDocumentReader>();
builder.Services.AddScoped<IDocumentPartyDirectory, DocumentPartyDirectory>();
builder.Services.AddScoped<IFinanceDashboardReader, FinanceDashboardReader>();

// E-documents: the module, its background sender, and one registration per supported integrator.
builder.Services.AddEInvoiceModule(builder.Configuration);
builder.Services.AddMySoftIntegrator(builder.Configuration);
builder.Services.AddBienIntegrator(builder.Configuration);

// Register Shared DbContext (with RLS)
builder.Services.AddDbContext<SharedDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("AppDb")));
builder.Services.AddScoped<ISharedDbContext>(provider => provider.GetRequiredService<SharedDbContext>());
builder.Services.AddScoped<Shared.Contracts.IClassificationDirectory, Shared.Infrastructure.Services.ClassificationDirectory>();

// Configure JWT Authentication
var jwtSecret = builder.Configuration["Jwt:Secret"];
if (string.IsNullOrWhiteSpace(jwtSecret) || Encoding.UTF8.GetByteCount(jwtSecret) < 32)
{
    throw new InvalidOperationException("Jwt:Secret must be configured with at least 32 bytes.");
}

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

// Secure by default: every endpoint requires a token unless it explicitly allows anonymous access.
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// Fail at startup, not at the first save, when the encryption keys are wrong.
app.Services.GetRequiredService<ISecretProtector>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseExceptionHandler();

app.UseHttpsRedirection();

// Authentication middleware must execute BEFORE authorization and tenant resolution
app.UseAuthentication();
app.UseAuthorization();

// Tenant resolution middleware (seeds active tenant from the JWT claim)
app.UseMiddleware<TenantResolutionMiddleware>();

// Basic health check
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy" })).AllowAnonymous();

// Map Carter Routes automatically (scans all referenced assembly modules implementing ICarterModule)
app.MapCarter();

// Apply Migrations and Seed Default Data on Startup. Any failure must stop the host.
// Schema changes and seeds use the privileged connections; requests use the restricted app role.
var masterMigrationsConnection = builder.Configuration.GetConnectionString("MasterDbMigrations")
    ?? throw new InvalidOperationException("ConnectionStrings:MasterDbMigrations is not configured.");
var appMigrationsConnection = builder.Configuration.GetConnectionString("AppDbMigrations")
    ?? throw new InvalidOperationException("ConnectionStrings:AppDbMigrations is not configured.");

using (var scope = app.Services.CreateScope())
{
    // 1. Master DB (Tenants)
    var masterDb = scope.ServiceProvider.GetRequiredService<MasterDbContext>();
    masterDb.Database.SetConnectionString(masterMigrationsConnection);
    masterDb.Database.Migrate();

    // 2. Identity DB (Users/Roles)
    var identityDb = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    identityDb.Database.SetConnectionString(masterMigrationsConnection);
    identityDb.Database.Migrate();

    PermissionSeeder.Seed(identityDb);

    // Seed the SuperAdmin only when credentials are supplied through configuration.
    var superAdminEmail = builder.Configuration["Seed:SuperAdminEmail"];
    var superAdminPassword = builder.Configuration["Seed:SuperAdminPassword"];
    if (string.IsNullOrWhiteSpace(superAdminEmail) || string.IsNullOrWhiteSpace(superAdminPassword))
    {
        Console.WriteLine("[Seed] SuperAdmin skipped: Seed:SuperAdminEmail/Seed:SuperAdminPassword are not configured.");
    }
    else if (!identityDb.Users.Any(u => u.Email == superAdminEmail))
    {
        var superAdminUser = new User(Guid.NewGuid(), superAdminEmail, passwordHasher.HashPassword(superAdminPassword), isGlobalSuperAdmin: true);
        identityDb.Users.Add(superAdminUser);
        identityDb.SaveChanges();
        Console.WriteLine($"[Seed] Seeded SuperAdmin user: {superAdminEmail}");
    }

    // 3. SystemReference DB (Cities/Districts lookups in App DB)
    var referenceDb = scope.ServiceProvider.GetRequiredService<SystemReferenceDbContext>();
    referenceDb.Database.SetConnectionString(appMigrationsConnection);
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

    // 4. App DB (Customers)
    var customerDb = scope.ServiceProvider.GetRequiredService<CustomerDbContext>();
    customerDb.Database.SetConnectionString(appMigrationsConnection);
    customerDb.Database.Migrate();

    // 5. App DB (Company Settings)
    var companySettingsDb = scope.ServiceProvider.GetRequiredService<CompanySettingsDbContext>();
    companySettingsDb.Database.SetConnectionString(appMigrationsConnection);
    companySettingsDb.Database.Migrate();

    // 6. App DB (Inventory)
    var inventoryDb = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    inventoryDb.Database.SetConnectionString(appMigrationsConnection);
    inventoryDb.Database.Migrate();

    // 7. App DB (Finance)
    var financeDb = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();
    financeDb.Database.SetConnectionString(appMigrationsConnection);
    financeDb.Database.Migrate();

    // 8. App DB (Shared)
    var sharedDb = scope.ServiceProvider.GetRequiredService<SharedDbContext>();
    sharedDb.Database.SetConnectionString(appMigrationsConnection);
    sharedDb.Database.Migrate();

    // 9. App DB (E-documents)
    var einvoiceDb = scope.ServiceProvider.GetRequiredService<EInvoiceDbContext>();
    einvoiceDb.Database.SetConnectionString(appMigrationsConnection);
    einvoiceDb.Database.Migrate();
}

// RLS does not apply to superusers or BYPASSRLS roles, so refuse to serve requests with one.
using (var scope = app.Services.CreateScope())
{
    var runtimeDb = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    var bypassesRls = runtimeDb.Database
        .SqlQueryRaw<bool>("SELECT (rolsuper OR rolbypassrls) AS \"Value\" FROM pg_roles WHERE rolname = current_user")
        .AsEnumerable()
        .Single();

    if (bypassesRls)
    {
        throw new InvalidOperationException("ConnectionStrings:AppDb must use a role that cannot bypass row-level security.");
    }
}

app.Run();

// Exposes the entry point to integration tests.
public partial class Program;
