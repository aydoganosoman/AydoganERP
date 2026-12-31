using System.Text;
using Approvals.Application;
using Approvals.Application.Behaviours;
using Approvals.Infrastructure;
using Orders.Application;
using Orders.Application.Behaviours;
using Orders.Infrastructure;
using AydoganERP.WebAPI.Extensions;
using AydoganERP.WebAPI.Middleware;
using AydoganERP.WebAPI.Observability;
using AydoganERP.WebAPI.Services;
using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Email;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Outbox;
using BuildingBlocks.Infrastructure.Security;
using BuildingBlocks.Infrastructure.Services;
using BuildingBlocks.Infrastructure.Storage;
using Carter;
using CompanySettings.Application;
using CompanySettings.Application.Behaviours;
using CompanySettings.Infrastructure;
using Customers.Application;
using Customers.Application.Behaviours;
using Customers.Infrastructure;
using EInvoice.Application;
using EInvoice.Application.Behaviours;
using EInvoice.Infrastructure;
using EInvoice.Integrators.AydoganGateway;
using EInvoice.Integrators.Bien;
using EInvoice.Integrators.MySoft;
using Finance.Application;
using Finance.Application.Behaviours;
using Finance.Infrastructure;
using Identity.Application;
using Identity.Infrastructure;
using Inventory.Application;
using Inventory.Application.Behaviours;
using Inventory.Infrastructure;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Shared.Application;
using Shared.Application.Behaviours;
using Shared.Infrastructure;
using SystemReference.Application;
using SystemReference.Infrastructure;
using TenantManagement.Application;
using TenantManagement.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddAydoganOpenApi();
builder.Services.AddAydoganCors(builder.Configuration);
builder.Services.AddAydoganCompression();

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
    typeof(ApprovalsTransactionBehaviour<,>),
    typeof(OrdersTransactionBehaviour<,>),
    typeof(EInvoiceTransactionBehaviour<,>));

// Users read the validation messages; FluentValidation ships Turkish ones.
FluentValidation.ValidatorOptions.Global.LanguageManager.Culture = new System.Globalization.CultureInfo("tr");
FluentValidation.ValidatorOptions.Global.DisplayNameResolver = AydoganERP.WebAPI.Validation.TurkishDisplayNames.Resolve;

// Cross-cutting infrastructure
builder.Services.AddSingleton<ISecretProtector, AesGcmSecretProtector>();
builder.Services.AddMinioStorage(builder.Configuration);
builder.Services.AddEmailServices(builder.Configuration);
builder.Services.AddMessagingRetention(builder.Configuration);
builder.Services.AddIdempotency(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddAydoganObservability(builder.Configuration);
builder.Services.AddCarter();

// Modules (Application + Infrastructure)
builder.Services
    .AddTenantManagementApplication().AddTenantManagementInfrastructure(builder.Configuration)
    .AddIdentityApplication().AddIdentityInfrastructure(builder.Configuration)
    .AddInventoryApplication().AddInventoryInfrastructure(builder.Configuration)
    .AddCustomersApplication().AddCustomersInfrastructure(builder.Configuration)
    .AddCompanySettingsApplication().AddCompanySettingsInfrastructure(builder.Configuration)
    .AddSystemReferenceApplication().AddSystemReferenceInfrastructure(builder.Configuration)
    .AddFinanceApplication().AddFinanceInfrastructure(builder.Configuration)
    .AddSharedApplication().AddSharedInfrastructure(builder.Configuration)
    .AddApprovalsApplication().AddApprovalsInfrastructure(builder.Configuration)
    .AddOrdersApplication().AddOrdersInfrastructure(builder.Configuration)
    .AddEInvoiceApplication().AddEInvoiceInfrastructure(builder.Configuration)
    .AddMySoftIntegrator(builder.Configuration)
    .AddBienIntegrator(builder.Configuration)
    .AddAydoganGatewayIntegrator(builder.Configuration);

// MassTransit + RabbitMQ. Publish confirms ensure the outbox marks a message processed only after broker acceptance.
var rabbitMq = builder.Configuration.GetSection("RabbitMq");
string RequiredRabbitMqSetting(string key) => rabbitMq[key]
    ?? throw new InvalidOperationException($"RabbitMq:{key} is not configured.");

builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();
    x.AddConsumers(typeof(Identity.Infrastructure.Consumers.TenantCreatedConsumer).Assembly);
    x.AddConsumers(typeof(Customers.Infrastructure.Consumers.CustomerBalanceSnapshotConsumer).Assembly);
    x.AddConsumers(typeof(CompanySettings.Infrastructure.Consumers.CompanySettingsProvisioningConsumer).Assembly);
    x.AddConsumers(typeof(Inventory.Infrastructure.Consumers.StockDocumentConsumer).Assembly);
    x.AddConsumers(typeof(Finance.Infrastructure.Consumers.BranchSnapshotConsumer).Assembly);
    x.AddConsumers(typeof(TenantManagement.Infrastructure.Consumers.TenantStorageProvisioningConsumer).Assembly);
    x.AddConsumers(typeof(Orders.Infrastructure.Consumers.ApprovalCompletedConsumer).Assembly);
    x.AddConsumers(typeof(BuildingBlocks.Infrastructure.Storage.FileDeletionConsumer).Assembly);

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

// JWT Authentication & default-deny Authorization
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

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// Fail at startup, not at the first save, when the encryption keys are wrong.
app.Services.GetRequiredService<ISecretProtector>();

app.MapAydoganOpenApi();

app.UseHttpsRedirection();
app.UseCors(CorsAndCompressionExtensions.PolicyName);
app.UseResponseCompression();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseMiddleware<IdempotencyMiddleware>();

app.MapAydoganHealthEndpoints();
app.MapCarter();

await app.InitializeInfrastructureAsync();

app.Run();

// Exposes the entry point to integration tests.
public partial class Program;
