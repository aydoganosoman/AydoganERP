using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Invoices.Common;

/// <summary>The invoice list's filters; the list and its export take the same ones.</summary>
/// <param name="From">First invoice day, in Turkey's calendar.</param>
/// <param name="To">Last invoice day, included.</param>
/// <param name="Q">Part of the document number, the party's name or its tax number.</param>
/// <param name="TagIds">Invoices carrying any of these tags.</param>
public record InvoiceListFilter(
    InvoiceType? InvoiceType = null,
    DateOnly? From = null,
    DateOnly? To = null,
    string? Q = null,
    InvoiceStatus? Status = null,
    EDocumentFilter? EDocumentStatus = null,
    EDocumentType? DocumentType = null,
    InvoiceScenario? Scenario = null,
    InvoiceKind? Kind = null,
    string? Currency = null,
    decimal? MinTotal = null,
    decimal? MaxTotal = null,
    Guid? CategoryId = null,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? TagIds = null,
    bool? IsReturn = null,
    Guid? BranchId = null);
