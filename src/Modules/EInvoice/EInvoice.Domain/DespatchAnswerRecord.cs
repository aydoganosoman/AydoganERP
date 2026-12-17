using BuildingBlocks.Domain.Interfaces;

namespace EInvoice.Domain;

/// <summary>One line of a receiver's answer: what it received of a despatch line, and what not.</summary>
public sealed record DespatchAnswerItem(
    string LineId,
    string ItemName,
    string UnitCode,
    decimal ReceivedQuantity,
    decimal RejectedQuantity,
    decimal ShortQuantity,
    decimal OversupplyQuantity,
    string? RejectReason
);

/// <summary>
/// A receipt advice (irsaliye yanıtı) the receiver of one of the company's despatches sent back, as read from the
/// integrator. Kept so it can be shown without asking the integrator again; refreshed when asked.
/// </summary>
public class DespatchAnswerRecord : ICompanyEntity
{
    private DespatchAnswerRecord() { }

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }

    /// <summary>The Finance despatch it answers.</summary>
    public Guid DespatchId { get; private set; }

    public string? Number { get; private set; }
    public Guid? Ettn { get; private set; }
    public DateTime IssuedAt { get; private set; }
    public DateTime? DeliveredAt { get; private set; }
    public string? Note { get; private set; }
    public DateTime FetchedAt { get; private set; }
    public List<DespatchAnswerItem> Lines { get; private set; } = new();

    public static DespatchAnswerRecord Record(
        Guid despatchId,
        string? number,
        Guid? ettn,
        DateTime issuedAt,
        DateTime? deliveredAt,
        string? note,
        IEnumerable<DespatchAnswerItem> lines,
        DateTime now
    ) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            DespatchId = despatchId,
            Number = Clip(number, 50),
            Ettn = ettn,
            IssuedAt = issuedAt,
            DeliveredAt = deliveredAt,
            Note = Clip(note, 2000),
            FetchedAt = now,
            Lines = lines.ToList()
        };

    private static string? Clip(string? value, int length)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length > length ? trimmed[..length] : trimmed;
    }
}
