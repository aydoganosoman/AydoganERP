using EInvoice.Domain;

namespace EInvoice.Application.Features.InvoiceInbox.Dtos;

/// <summary>Where the company's inbox sync stands; all null before its first run.</summary>
/// <param name="DespatchError">Why the despatch inbox could not be read last time; invoices are read regardless.</param>
public record InboxSyncDto(DateTime? LastSyncedAt, DateTime? NextSyncAt, DateTime? SyncedUntil, int Failures, string? LastError,
    string? DespatchError = null)
{
    public static InboxSyncDto From(InboxSync? s) =>
        s is null
            ? new InboxSyncDto(null, null, null, 0, null)
            : new InboxSyncDto(s.LastSyncedAt, s.NextSyncAt, s.SyncedUntil, s.Failures, s.LastError, s.DespatchError);
}
