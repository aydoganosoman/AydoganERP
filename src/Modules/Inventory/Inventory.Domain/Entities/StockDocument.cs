using System.Text.Json;
using BuildingBlocks.Domain.Interfaces;

namespace Inventory.Domain.Entities;

public enum StockDocumentStatus
{
    /// <summary>The document's goods have moved, as far as its lines allowed.</summary>
    Posted = 0,
    /// <summary>The company's setting was off when the document arrived; completing posts it.</summary>
    SettingOff = 1,
    /// <summary>The document was cancelled; it moves nothing from now on.</summary>
    Cancelled = 2,
    /// <summary>An invoice that bills despatches: its goods left on those.</summary>
    CoveredByDespatches = 3
}

public record StockDocumentLine(Guid ProductId, string? UnitCode, decimal Quantity);

/// <summary>
/// What the inventory module knows of another module's document. It is written when the document's event arrives, so a
/// redelivered event does nothing, a cancellation that overtakes the issue is not forgotten, and the lines are at hand to
/// post what was missed.
/// </summary>
public class StockDocument : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string SourceType { get; private set; } = "";
    public Guid SourceId { get; private set; }
    public string? Reference { get; private set; }
    public StockDocumentStatus Status { get; private set; }
    public StockMovementType MovementType { get; private set; }
    public DateTime MovedAt { get; private set; }
    public string LinesJson { get; private set; } = "[]";
    public string WarningsJson { get; private set; } = "[]";

    public IReadOnlyList<StockDocumentLine> Lines => JsonSerializer.Deserialize<List<StockDocumentLine>>(LinesJson)!;
    public IReadOnlyList<string> Warnings => JsonSerializer.Deserialize<List<string>>(WarningsJson)!;

    private StockDocument() { }

    public StockDocument(string sourceType, Guid sourceId, string? reference, StockDocumentStatus status,
        StockMovementType movementType, DateTime movedAt, IEnumerable<StockDocumentLine> lines)
    {
        Id = Guid.NewGuid();
        SourceType = sourceType;
        SourceId = sourceId;
        Reference = reference;
        Status = status;
        MovementType = movementType;
        MovedAt = DateTime.SpecifyKind(movedAt, DateTimeKind.Utc);
        LinesJson = JsonSerializer.Serialize(lines.ToList());
    }

    public void Posted(IReadOnlyList<string> warnings)
    {
        Status = StockDocumentStatus.Posted;
        WarningsJson = JsonSerializer.Serialize(warnings);
    }

    public void Cancel()
    {
        Status = StockDocumentStatus.Cancelled;
        WarningsJson = "[]";
    }
}
