using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TenantManagement.Application.Features.TenantBilling.Commands.CopyBillingFromCompany;
using TenantManagement.Application.Features.TenantBilling.Commands.CreateTenantBillingRecord;
using TenantManagement.Application.Features.TenantBilling.Commands.DeleteTenantBillingRecord;
using TenantManagement.Application.Features.TenantBilling.Commands.UpdateTenantBillingRecord;
using TenantManagement.Application.Features.TenantBilling.Commands.UpsertTenantBillingProfile;
using TenantManagement.Application.Features.TenantBilling.Queries.ListTenantBillingRecords;
using TenantManagement.Application.Features.TenantBilling.Queries.ListTenantLicenseEvents;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Endpoints.Endpoints;

public class TenantBillingEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var tenants = app.MapGroup("/api/tenants")
            .RequireSuperAdmin()
            .WithTags("TenantManagement - Tenant Billing");

        tenants.MapPut("/{id:guid}/billing", async (Guid id, UpsertTenantBillingProfileRequest request, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new UpsertTenantBillingProfileCommand(
                id, request.CustomerType, request.LegalTitle, request.TaxNumber, request.TaxOffice, request.MersisNo,
                request.TradeRegisterNo, request.IsEInvoiceTaxpayer, request.EInvoiceAlias, request.Country,
                request.CityId, request.DistrictId, request.PostalCode, request.AddressLine, request.ContactName,
                request.BillingEmail, request.Phone, request.BillingCurrency, request.BillingCycle,
                request.ContractNo, request.AdminNotes), cancellationToken)));

        tenants.MapPost("/{id:guid}/billing/copy-from-company/{companyId:guid}", async (Guid id, Guid companyId, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new CopyBillingFromCompanyCommand(id, companyId), cancellationToken)));

        tenants.MapGet("/{id:guid}/license-events", async (Guid id, int? take, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new ListTenantLicenseEventsQuery(id, take ?? 50), cancellationToken)));

        tenants.MapGet("/{id:guid}/billing-records", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new ListTenantBillingRecordsQuery(id), cancellationToken)));

        tenants.MapPost("/{id:guid}/billing-records", async (Guid id, CreateTenantBillingRecordRequest request, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new CreateTenantBillingRecordCommand(
                id, request.PeriodStart, request.PeriodEnd, request.Amount, request.VatRate, request.Currency,
                request.PaymentStatus, request.PaymentMethod, request.PaidAt, request.InvoiceNumber, request.Ettn,
                request.Notes, request.ExtendLicenseToPeriodEnd), cancellationToken)));

        tenants.MapPatch("/{id:guid}/billing-records/{recordId:guid}", async (Guid id, Guid recordId, UpdateTenantBillingRecordRequest request, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new UpdateTenantBillingRecordCommand(
                id, recordId, request.PaymentStatus, request.PaidAt, request.InvoiceNumber, request.Ettn, request.Notes), cancellationToken)));

        tenants.MapDelete("/{id:guid}/billing-records/{recordId:guid}", async (Guid id, Guid recordId, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new DeleteTenantBillingRecordCommand(id, recordId), cancellationToken);
            return TypedResults.NoContent();
        });
    }
}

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
    string BillingCurrency,
    BillingCycle BillingCycle,
    string? ContractNo,
    string? AdminNotes);

public record CreateTenantBillingRecordRequest(
    DateTime PeriodStart,
    DateTime PeriodEnd,
    decimal Amount,
    decimal VatRate,
    string Currency,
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
