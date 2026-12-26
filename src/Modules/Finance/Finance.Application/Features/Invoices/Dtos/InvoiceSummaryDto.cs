using BuildingBlocks.Application.Enums;
using BuildingBlocks.Application.OpenApi;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Classification.Dtos;
using Finance.Contracts;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Invoices.Dtos;

public record InvoiceSummaryDto(
    Guid Id,
    string? DocumentNumber,
    InvoiceType InvoiceType,
    InvoiceStatus Status,
    EDocumentType DocumentType,
    InvoiceScenario? Scenario,
    InvoiceKind Kind,
    Guid? Ettn,
    Guid? CustomerId,
    string? CustomerName,
    string? TaxNumber,
    DateTime InvoiceDate,
    DateTime? DueDate,
    string Currency,
    decimal Total,
    decimal PayableTotal,
    InvoiceEDocumentDto? EDocument,
    Guid? CategoryId,
    Guid? FolderId,
    IReadOnlyList<Guid> TagIds,
    ClassificationLabelsDto? Classification,
    decimal PaidAmount = 0m,
    decimal RemainingAmount = 0m,
    InvoicePaymentStatus PaymentStatus = InvoicePaymentStatus.Unpaid,
    [property: ApiField(Filterable = true)] Guid? BranchId = null,
    [property: ApiField(SourceModule = "TenantManagement", Freshness = DataFreshness.Eventual, Sortable = true, Filterable = true)] string? BranchCode = null,
    [property: ApiField(SourceModule = "TenantManagement", Freshness = DataFreshness.Eventual, Sortable = true, Filterable = true)] string? BranchName = null)
{
    public static InvoiceSummaryDto From(Invoice invoice, EDocumentState? eDocument = null,
        ClassificationLabeler? labeler = null, string? branchCode = null, string? branchName = null) =>
        new(invoice.Id, invoice.DocumentNumber, invoice.InvoiceType, invoice.Status, invoice.DocumentType,
            invoice.Scenario, invoice.Kind, invoice.Ettn, invoice.CustomerId, invoice.CustomerName ?? invoice.Party.Name,
            invoice.Party.TaxNumber, invoice.InvoiceDate, invoice.DueDate, invoice.Currency, invoice.Total,
            invoice.PayableTotal,
            eDocument is null
                ? null
                : new InvoiceEDocumentDto(eDocument.Status, eDocument.ProviderStatus, eDocument.Detail, eDocument.QueuedAt,
                    eDocument.SentAt),
            invoice.CategoryId, invoice.FolderId, invoice.TagIds,
            labeler?.Label(invoice.CategoryId, invoice.FolderId, invoice.TagIds),
            invoice.PaidAmount, invoice.RemainingAmount, invoice.PaymentStatus,
            invoice.BranchId, branchCode, branchName);
}
