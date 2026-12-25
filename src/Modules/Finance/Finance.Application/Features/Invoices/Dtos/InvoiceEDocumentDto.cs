using Finance.Contracts;
using Finance.Contracts.Enums;

namespace Finance.Application.Features.Invoices.Dtos;

/// <summary>An invoice's e-document journey as the list shows it; null when it was never sent.</summary>
public record InvoiceEDocumentDto(
    EDocumentSubmissionStatus Status,
    string? ProviderStatus,
    string? Detail,
    DateTime QueuedAt,
    DateTime? SentAt);
