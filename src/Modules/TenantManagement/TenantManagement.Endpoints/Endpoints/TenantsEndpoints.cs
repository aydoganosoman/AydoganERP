using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TenantManagement.Application.Features.Tenants.Commands.ChangeTenantPlan;
using TenantManagement.Application.Features.Tenants.Commands.ChangeTenantUserLimit;
using TenantManagement.Application.Features.Tenants.Commands.CreateTenant;
using TenantManagement.Application.Features.Tenants.Commands.GrantTenantAdmin;
using TenantManagement.Application.Features.Tenants.Commands.ResetTenantFeatures;
using TenantManagement.Application.Features.Tenants.Commands.SetTenantActive;
using TenantManagement.Application.Features.Tenants.Commands.SetTenantFeature;
using TenantManagement.Application.Features.Tenants.Commands.UpdateTenantLicense;
using TenantManagement.Application.Features.Tenants.Commands.UpdateTenantProfile;
using TenantManagement.Application.Features.Tenants.Commands.UpdateTenantQuotas;
using TenantManagement.Application.Features.Tenants.Queries.GetTenant;
using TenantManagement.Application.Features.Tenants.Queries.GetTenantsSummary;
using TenantManagement.Application.Features.Tenants.Queries.ListTenants;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Endpoints.Endpoints;

public class TenantsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var tenants = app.MapGroup("/api/tenants")
            .RequireSuperAdmin()
            .WithTags("TenantManagement - Tenants");

        tenants.MapPost("/", async (CreateTenantCommand command, ISender sender, CancellationToken cancellationToken) =>
        {
            var created = await sender.Send(command with { Subdomain = command.Subdomain?.Trim().ToLowerInvariant() ?? "" },
                cancellationToken);

            return created is null
                ? Results.Conflict("Bu alt alan adı ya da özel alan adı zaten kullanılıyor.")
                : Results.Created($"/api/tenants/{created.TenantId}", new { Id = created.TenantId, created.Admin });
        });

        tenants.MapPost("/{id:guid}/admins", async (Guid id, GrantTenantAdminRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GrantTenantAdminCommand(id, request.Email), cancellationToken)));

        tenants.MapGet("/", async (
            string? search,
            bool? isActive,
            string? plan,
            string? licenseStatus,
            int? expiringWithinDays,
            bool? missingBillingInfo,
            string? sortBy,
            bool? sortDesc,
            int? page,
            int? pageSize,
            ISender sender,
            CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new ListTenantsQuery(
                search, isActive, plan, licenseStatus, expiringWithinDays, missingBillingInfo,
                sortBy, sortDesc ?? true, page ?? 1, pageSize ?? 20), cancellationToken)));

        tenants.MapGet("/summary", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetTenantsSummaryQuery(), cancellationToken)));

        tenants.MapGet("/plans", () => Results.Ok(TenantPlans.All));

        tenants.MapGet("/plans/catalog", () => Results.Ok(TenantPlans.Catalog));

        tenants.MapGet("/features/catalog", () => Results.Ok(FeatureCatalog.All));

        tenants.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetTenantQuery(id), cancellationToken)));

        tenants.MapPut("/{id:guid}", async (Guid id, UpdateTenantProfileRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new UpdateTenantProfileCommand(id, request.Name, request.CustomDomain), cancellationToken);
            return Results.NoContent();
        });

        tenants.MapPut("/{id:guid}/license", async (Guid id, UpdateTenantLicenseRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(new
            {
                EffectiveLicenseStatus = await sender.Send(new UpdateTenantLicenseCommand(
                    id, request.LicenseStatus, request.LicenseStartsAt, request.LicenseEndsAt, request.TrialEndsAt, request.GracePeriodDays),
                    cancellationToken)
            }));

        tenants.MapPost("/{id:guid}/suspend", async (Guid id, SuspendTenantRequest? request, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new SetTenantActiveCommand(id, IsActive: false, request?.Reason), cancellationToken);
            return Results.NoContent();
        });

        tenants.MapPost("/{id:guid}/reactivate", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new SetTenantActiveCommand(id, IsActive: true), cancellationToken);
            return Results.NoContent();
        });

        tenants.MapPut("/{id:guid}/plan", async (Guid id, ChangeTenantPlanRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(new { Plan = await sender.Send(new ChangeTenantPlanCommand(id, request.Plan), cancellationToken) }));

        tenants.MapPut("/{id:guid}/user-limit", async (Guid id, ChangeTenantUserLimitRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(new { UserLimit = await sender.Send(new ChangeTenantUserLimitCommand(id, request.Limit), cancellationToken) }));

        tenants.MapPut("/{id:guid}/quotas", async (Guid id, UpdateTenantQuotasRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new UpdateTenantQuotasCommand(
                id,
                request.UserLimitOverride,
                request.CompanyLimitOverride,
                request.StorageQuotaMbOverride,
                request.MonthlyEInvoiceLimitOverride), cancellationToken)));

        tenants.MapPut("/{id:guid}/features/{featureKey}", async (Guid id, string featureKey, SetTenantFeatureRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new SetTenantFeatureCommand(id, featureKey, request.IsEnabled), cancellationToken)));

        tenants.MapPost("/{id:guid}/features/reset", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new ResetTenantFeaturesCommand(id), cancellationToken);
            return Results.NoContent();
        });
    }
}

public record GrantTenantAdminRequest(string Email);
public record UpdateTenantProfileRequest(string Name, string? CustomDomain);
public record SuspendTenantRequest(string? Reason);
public record UpdateTenantLicenseRequest(
    LicenseStatus LicenseStatus,
    DateTime? LicenseStartsAt,
    DateTime? LicenseEndsAt,
    DateTime? TrialEndsAt,
    int GracePeriodDays);
public record ChangeTenantPlanRequest(string Plan);
public record ChangeTenantUserLimitRequest(int? Limit);
public record UpdateTenantQuotasRequest(
    int? UserLimitOverride,
    int? CompanyLimitOverride,
    int? StorageQuotaMbOverride,
    int? MonthlyEInvoiceLimitOverride);
public record SetTenantFeatureRequest(bool? IsEnabled);
