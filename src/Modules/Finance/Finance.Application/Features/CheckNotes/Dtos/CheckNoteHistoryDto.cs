using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CheckNotes.Dtos;

public sealed record CheckNoteHistoryDto(
    Guid Id,
    CheckNoteStatus? FromStatus,
    CheckNoteStatus ToStatus,
    DateTime EventDate,
    Guid? AccountId,
    Guid? CounterpartyCustomerId,
    Guid? TransactionId,
    string? Notes,
    DateTime CreatedAtUtc)
{
    public static CheckNoteHistoryDto From(CheckNoteHistory history) =>
        new(
            history.Id,
            history.FromStatus,
            history.ToStatus,
            history.EventDate,
            history.AccountId,
            history.CounterpartyCustomerId,
            history.TransactionId,
            history.Notes,
            history.CreatedAtUtc);
}
