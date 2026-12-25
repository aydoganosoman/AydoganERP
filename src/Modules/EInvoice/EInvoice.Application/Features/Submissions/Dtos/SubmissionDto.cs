using EInvoice.Domain;
using EInvoice.Domain.Enums;

namespace EInvoice.Application.Features.Submissions.Dtos;

public record SubmissionDto(
    Guid Id,
    Guid InvoiceId,
    string DocumentNumber,
    Guid Ettn,
    string ProviderKey,
    SubmissionStatus Status,
    string? ProviderStatus,
    string? Detail,
    int SendAttempts,
    DateTime QueuedAt,
    DateTime? SentAt,
    DateTime? LastCheckedAt,
    DateTime? NextAttemptAt,
    bool CanRetry,
    bool CanCancel,
    int DocumentKind,
    string? ReceiverName = null,
    string? ReceiverTaxNumber = null)
{
    public static SubmissionDto From(EInvoiceSubmission s) =>
        new(s.Id, s.InvoiceId, s.DocumentNumber, s.Ettn, s.ProviderKey, s.Status, s.ProviderStatus, s.Detail,
            s.SendAttempts, s.QueuedAt, s.SentAt, s.LastCheckedAt, s.NextAttemptAt,
            s.Status == SubmissionStatus.Failed, s.CanCancel, s.DocumentKind);
}
