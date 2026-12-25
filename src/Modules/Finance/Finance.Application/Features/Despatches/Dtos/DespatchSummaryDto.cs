using Finance.Application.Features.Classification.Dtos;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Despatches.Dtos;

public record DespatchSummaryDto(
    Guid Id,
    string? DocumentNumber,
    DespatchStatus Status,
    Guid? Ettn,
    DateTime DespatchDate,
    DateTime ShipmentDate,
    Guid? CustomerId,
    string? CustomerName,
    string? TaxNumber,
    int LineCount,
    Guid? InvoiceId,
    string? InvoiceNumber,
    InvoiceEDocumentDto? EDocument,
    Guid? CategoryId,
    Guid? FolderId,
    IReadOnlyList<Guid> TagIds,
    ClassificationLabelsDto? Classification);
