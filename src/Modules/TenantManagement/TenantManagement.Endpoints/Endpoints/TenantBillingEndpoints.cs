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
                request.ContractNo, request.AdminNotes), cancellationToken)))
            .WithSummary("Kiracı faturalama profilini kaydet")
            .WithDescription("Kiracının yasal unvan, vergi/mersis, iletişim, adres ve faturalama döngüsü bilgilerini oluşturur veya günceller. Yalnızca SuperAdmin erişebilir.");

        tenants.MapPost("/{id:guid}/billing/copy-from-company/{companyId:guid}", async (Guid id, Guid companyId, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new CopyBillingFromCompanyCommand(id, companyId), cancellationToken)))
            .WithSummary("Faturalama bilgilerini şirketten kopyala")
            .WithDescription("Kiracıya bağlı belirtilen şirketin (`companyId`) unvan, vergi ve adres bilgilerini kiracı faturalama profiline aktarır. Yalnızca SuperAdmin erişebilir.");

        tenants.MapGet("/{id:guid}/license-events", async (Guid id, int? take, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new ListTenantLicenseEventsQuery(id, take ?? 50), cancellationToken)))
            .WithSummary("Kiracı lisans olaylarını listele")
            .WithDescription("Kiracının lisans, plan ve askıya alma geçmişi olaylarını en yeniden eskiye doğru döndürür (`take`, varsayılan: 50). Yalnızca SuperAdmin erişebilir.");

        tenants.MapGet("/{id:guid}/billing-records", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new ListTenantBillingRecordsQuery(id), cancellationToken)))
            .WithSummary("Kiracı ödeme ve fatura kayıtlarını listele")
            .WithDescription("Belirtilen kiracıya ait tüm abonelik dönem faturalarını ve ödeme kayıtlarını listeler. Yalnızca SuperAdmin erişebilir.");

        tenants.MapPost("/{id:guid}/billing-records", async (Guid id, CreateTenantBillingRecordRequest request, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new CreateTenantBillingRecordCommand(
                id, request.PeriodStart, request.PeriodEnd, request.Amount, request.VatRate, request.Currency,
                request.PaymentStatus, request.PaymentMethod, request.PaidAt, request.InvoiceNumber, request.Ettn,
                request.Notes, request.ExtendLicenseToPeriodEnd), cancellationToken)))
            .WithSummary("Kiracı ödeme/fatura kaydı oluştur")
            .WithDescription("Kiracı için yeni bir abonelik fatura veya ödeme kaydı ekler. `extendLicenseToPeriodEnd` true verilirse lisans bitiş tarihi dönem sonuna uzatılır; yalnızca SuperAdmin erişebilir.");

        tenants.MapPatch("/{id:guid}/billing-records/{recordId:guid}", async (Guid id, Guid recordId, UpdateTenantBillingRecordRequest request, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new UpdateTenantBillingRecordCommand(
                id, recordId, request.PaymentStatus, request.PaidAt, request.InvoiceNumber, request.Ettn, request.Notes), cancellationToken)))
            .WithSummary("Kiracı ödeme/fatura kaydını güncelle")
            .WithDescription("Belirtilen abonelik fatura/ödeme kaydının ödeme durumunu, tarihini, fatura numarasını, ETTN bilgisini ve notlarını günceller. Yalnızca SuperAdmin erişebilir.");;

        tenants.MapDelete("/{id:guid}/billing-records/{recordId:guid}", async (Guid id, Guid recordId, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new DeleteTenantBillingRecordCommand(id, recordId), cancellationToken);
            return TypedResults.NoContent();
        })
            .WithSummary("Kiracı ödeme/fatura kaydını sil")
            .WithDescription("Belirtilen abonelik fatura veya ödeme kaydını kaldırır. Yalnızca SuperAdmin erişebilir.");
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
