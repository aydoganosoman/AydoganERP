using System.Collections.Concurrent;

namespace AydoganERP.Tests.EInvoice;

/// <summary>An invoice waiting in a fake integrator's inbox. Status is the integrator's own word for it.</summary>
public sealed class FakeInboxInvoice
{
    public Guid Ettn { get; init; } = Guid.NewGuid();
    public string Number { get; init; } = "SAT2026000000001";
    public string Profile { get; init; } = "TICARIFATURA";
    public string SenderTaxNumber { get; init; } = "1700318993";
    public string SenderName { get; init; } = "Satıcı A.Ş.";
    public DateTime ReceivedAt { get; init; } = DateTime.UtcNow.AddHours(-1);
    public DateOnly IssueDate { get; init; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public decimal TaxExclusiveAmount { get; init; } = 50m;
    public decimal TaxTotal { get; init; } = 10m;
    public decimal PayableAmount { get; init; } = 60m;
    public string Currency { get; init; } = "TRY";
    public required string Status { get; set; }

    /// <summary>MySoft's numeric id, which its paging runs on.</summary>
    public long Id { get; set; }

    /// <summary>The invoice's UBL as the integrator gives it; none means the integrator has no XML for it.</summary>
    public byte[]? Xml { get; set; }

    public string? Answer { get; set; }
    public string? Reason { get; set; }
    public bool Taken { get; set; }
}

/// <summary>Inboxes by integrator username, so tests sharing one fake server each read their own.</summary>
public sealed class FakeInbox
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, FakeInboxInvoice>> _inboxes = new();
    private long _lastId;

    public FakeInboxInvoice Add(string username, FakeInboxInvoice invoice)
    {
        invoice.Id = Interlocked.Increment(ref _lastId);
        _inboxes.GetOrAdd(username, _ => new())[invoice.Ettn] = invoice;
        return invoice;
    }

    public IReadOnlyList<FakeInboxInvoice> Of(string username) =>
        _inboxes.TryGetValue(username, out var inbox) ? inbox.Values.OrderBy(i => i.Id).ToList() : [];

    public FakeInboxInvoice? Find(string username, Guid ettn) =>
        _inboxes.TryGetValue(username, out var inbox) ? inbox.GetValueOrDefault(ettn) : null;
}
