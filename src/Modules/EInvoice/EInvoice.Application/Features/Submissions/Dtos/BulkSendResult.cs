using EInvoice.Domain;
using EInvoice.Domain.Enums;

namespace EInvoice.Application.Features.Submissions.Dtos;

/// <summary>What became of one invoice of a bulk send.</summary>
/// <param name="Reason">Why it was not queued now; null when it was.</param>
public record BulkSendItem(Guid InvoiceId, bool Queued, SubmissionStatus? Status, string? Reason);

public record BulkSendResult(int Queued, int Skipped, IReadOnlyList<BulkSendItem> Items);
