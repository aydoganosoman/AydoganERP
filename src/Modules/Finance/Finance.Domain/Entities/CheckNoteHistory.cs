using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

public class CheckNoteHistory : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid CheckNoteId { get; private set; }
    public CheckNoteStatus? FromStatus { get; private set; }
    public CheckNoteStatus ToStatus { get; private set; }
    public DateTime EventDate { get; private set; }
    public Guid? AccountId { get; private set; }
    public Guid? CounterpartyCustomerId { get; private set; }
    public Guid? TransactionId { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private CheckNoteHistory() { }

    public static CheckNoteHistory Create(
        Guid checkNoteId,
        CheckNoteStatus? fromStatus,
        CheckNoteStatus toStatus,
        DateTime eventDate,
        Guid? accountId = null,
        Guid? counterpartyCustomerId = null,
        Guid? transactionId = null,
        string? notes = null)
    {
        Guard.Against(checkNoteId == Guid.Empty, "Çek/senet kimliği boş olamaz.");

        return new CheckNoteHistory
        {
            Id = Guid.NewGuid(),
            CheckNoteId = checkNoteId,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            EventDate = DateTime.SpecifyKind(eventDate, DateTimeKind.Utc),
            AccountId = accountId,
            CounterpartyCustomerId = counterpartyCustomerId,
            TransactionId = transactionId,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}
