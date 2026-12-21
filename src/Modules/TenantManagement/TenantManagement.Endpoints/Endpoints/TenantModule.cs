using System;
using System.Threading;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TenantManagement.Application.Companies;
using TenantManagement.Application.Tenants;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Endpoints.Endpoints;

public class TenantModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var tenants = app.MapGroup("/api/tenants").RequireSuperAdmin();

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

        tenants.MapPut("/{id:guid}/billing", async (Guid id, UpsertTenantBillingProfileRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new UpsertTenantBillingProfileCommand(
                id, request.CustomerType, request.LegalTitle, request.TaxNumber, request.TaxOffice, request.MersisNo,
                request.TradeRegisterNo, request.IsEInvoiceTaxpayer, request.EInvoiceAlias, request.Country,
                request.CityId, request.DistrictId, request.PostalCode, request.AddressLine, request.ContactName,
                request.BillingEmail, request.Phone, request.BillingCurrency, request.BillingCycle,
                request.ContractNo, request.AdminNotes), cancellationToken)));

        tenants.MapPost("/{id:guid}/billing/copy-from-company/{companyId:guid}", async (Guid id, Guid companyId, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new CopyBillingFromCompanyCommand(id, companyId), cancellationToken)));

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

        tenants.MapGet("/{id:guid}/license-events", async (Guid id, int? take, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new ListTenantLicenseEventsQuery(id, take ?? 50), cancellationToken)));

        tenants.MapGet("/{id:guid}/billing-records", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new ListTenantBillingRecordsQuery(id), cancellationToken)));

        tenants.MapPost("/{id:guid}/billing-records", async (Guid id, CreateTenantBillingRecordRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new CreateTenantBillingRecordCommand(
                id, request.PeriodStart, request.PeriodEnd, request.Amount, request.VatRate, request.Currency,
                request.PaymentStatus, request.PaymentMethod, request.PaidAt, request.InvoiceNumber, request.Ettn,
                request.Notes, request.ExtendLicenseToPeriodEnd), cancellationToken)));

        tenants.MapPatch("/{id:guid}/billing-records/{recordId:guid}", async (Guid id, Guid recordId, UpdateTenantBillingRecordRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new UpdateTenantBillingRecordCommand(
                id, recordId, request.PaymentStatus, request.PaidAt, request.InvoiceNumber, request.Ettn, request.Notes), cancellationToken)));

        tenants.MapDelete("/{id:guid}/billing-records/{recordId:guid}", async (Guid id, Guid recordId, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new DeleteTenantBillingRecordCommand(id, recordId), cancellationToken);
            return Results.NoContent();
        });

        var companies = app.MapGroup("/api/companies");

        companies.MapGet("/", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new ListCompaniesQuery(), cancellationToken)))
            .RequirePermission("company.read");

        companies.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetCompanyByIdQuery(id), cancellationToken)))
            .RequirePermission("company.read");

        companies.MapPost("/", async (CreateCompanyCommand command, ISender sender, CancellationToken cancellationToken) =>
        {
            var company = await sender.Send(command, cancellationToken);
            return Results.Created($"/api/companies/{company.Id}", company);
        }).RequirePermission("company.create");

        companies.MapPut("/{id:guid}", async (Guid id, UpdateCompanyCommand command, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(command with { Id = id }, cancellationToken)))
            .RequirePermission("company.update");

        var einvoice = app.MapGroup("/api/company-settings/einvoice");

        einvoice.MapGet("/", async (ISender sender, CancellationToken cancellationToken) =>
            await sender.Send(new GetEInvoiceSettingsQuery(), cancellationToken) is { } settings ? Results.Ok(settings) : Results.NoContent())
            .RequirePermission("einvoice.settings.manage");

        einvoice.MapPut("/", async (SaveEInvoiceSettingsCommand command, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(command, cancellationToken)))
            .RequirePermission("einvoice.settings.manage");

        einvoice.MapDelete("/", async (ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new DeleteEInvoiceSettingsCommand(), cancellationToken);
            return Results.NoContent();
        }).RequirePermission("einvoice.settings.manage");

        companies.MapPatch("/{id:guid}/status", async (Guid id, ChangeCompanyStatusRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new ChangeCompanyStatusCommand(id, request.Status), cancellationToken);
            return Results.NoContent();
        }).RequirePermission("company.update");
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
public record UpsertTenantBillingProfileRequest(
    CompanyType CustomerType,
    string LegalTitle,
    string? TaxNumber,
    string? TaxOffice,
    string? MersisNo,
    string? TradeRegisterNo,
    bool IsEInvoiceTaxpayer,
    string? EInvoiceAlias,
    string? Country,
    Guid? CityId,
    Guid? DistrictId,
    string? PostalCode,
    string? AddressLine,
    string? ContactName,
    string? BillingEmail,
    string? Phone,
    BuildingBlocks.Domain.Common.CurrencyCode BillingCurrency,
    BillingCycle BillingCycle,
    string? ContractNo,
    string? AdminNotes);

public record ChangeTenantPlanRequest(string Plan);
public record ChangeTenantUserLimitRequest(int? Limit);
public record UpdateTenantQuotasRequest(
    int? UserLimitOverride,
    int? CompanyLimitOverride,
    int? StorageQuotaMbOverride,
    int? MonthlyEInvoiceLimitOverride);
public record SetTenantFeatureRequest(bool? IsEnabled);
public record CreateTenantBillingRecordRequest(
    DateTime PeriodStart,
    DateTime PeriodEnd,
    decimal Amount,
    decimal VatRate,
    BuildingBlocks.Domain.Common.CurrencyCode Currency,
    BillingPaymentStatus PaymentStatus,
    BillingPaymentMethod PaymentMethod,
    DateTime? PaidAt,
    string? InvoiceNumber,
    string? Ettn,
    string? Notes,
    bool ExtendLicenseToPeriodEnd = false);
public record UpdateTenantBillingRecordRequest(
    BillingPaymentStatus PaymentStatus,
    DateTime? PaidAt,
    string? InvoiceNumber,
    string? Ettn,
    string? Notes);

public record ChangeCompanyStatusRequest(CompanyStatus Status);
