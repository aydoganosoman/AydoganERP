using System.ComponentModel.DataAnnotations.Schema;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

/// <summary>Physical inventory count session for a single warehouse with snapshot balances and variance posting.</summary>
public class StockCount : IBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public string CountNumber { get; private set; } = null!;
    public Guid WarehouseId { get; private set; }
    public StockCountStatus Status { get; private set; }
    public DateTime CountDate { get; private set; }
    public string? Notes { get; private set; }
    public Guid? AdjustmentVoucherId { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? PostedAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public List<StockCountLine> Lines { get; private set; } = new();

    private StockCount() { }

    public static StockCount Create(Guid id, string countNumber, Guid warehouseId, DateTime countDate, string? notes = null)
    {
        Guard.Against(string.IsNullOrWhiteSpace(countNumber), "Sayım numarası boş olamaz.");
        Guard.Against(warehouseId == Guid.Empty, "Depo seçimi zorunludur.");

        var now = DateTime.UtcNow;
        return new StockCount
        {
            Id = id,
            CountNumber = countNumber.Trim().ToUpperInvariant(),
            WarehouseId = warehouseId,
            Status = StockCountStatus.Draft,
            CountDate = ToUtc(countDate),
            Notes = Clean(notes),
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void AddSnapshotLine(Guid productId, decimal systemQuantity, decimal unitCost)
    {
        Guard.Against(Status != StockCountStatus.Draft, "Snapshot satırı yalnızca taslak sayıma eklenebilir.");
        Guard.Against(productId == Guid.Empty, "Ürün seçimi zorunludur.");
        Guard.Against(Lines.Any(l => l.ProductId == productId), "Aynı ürün sayım listesinde birden fazla kez yer alamaz.");

        Lines.Add(new StockCountLine(Guid.NewGuid(), Id, Lines.Count + 1, productId, systemQuantity, unitCost));
        UpdatedAt = DateTime.UtcNow;
    }

    public void RecordLineCount(
        Guid productId,
        decimal countedQuantity,
        decimal fallbackSystemQuantity,
        decimal fallbackUnitCost,
        string? notes,
        DateTime atUtc)
    {
        Guard.Against(Status is not (StockCountStatus.Draft or StockCountStatus.Counting),
            "Sayım miktarı yalnızca taslak veya devam eden sayımda girilebilir.");
        Guard.Against(productId == Guid.Empty, "Ürün seçimi zorunludur.");
        Guard.Against(countedQuantity < 0, "Sayılan miktar negatif olamaz.");

        var utc = ToUtc(atUtc);
        if (Status == StockCountStatus.Draft)
        {
            Status = StockCountStatus.Counting;
            StartedAt = utc;
        }

        var line = Lines.FirstOrDefault(l => l.ProductId == productId);
        if (line is null)
        {
            line = new StockCountLine(Guid.NewGuid(), Id, Lines.Count + 1, productId, fallbackSystemQuantity, fallbackUnitCost);
            Lines.Add(line);
        }

        line.SetCounted(countedQuantity, notes);
        UpdatedAt = utc;
    }

    public void EnsureReadyToPost()
    {
        Guard.Against(Status is not (StockCountStatus.Draft or StockCountStatus.Counting),
            "Yalnızca taslak veya devam eden sayım onaylanabilir.");
        Guard.Against(Lines.Count == 0, "Sayım onaylamak için en az bir satır gereklidir.");
        Guard.Against(Lines.Any(l => !l.CountedQuantity.HasValue),
            "Sayım onaylanmadan önce tüm satırların sayılan miktarı girilmelidir.");
    }

    public void MarkPosted(DateTime atUtc, Guid? adjustmentVoucherId)
    {
        EnsureReadyToPost();
        var utc = ToUtc(atUtc);
        Status = StockCountStatus.Posted;
        AdjustmentVoucherId = adjustmentVoucherId;
        PostedAt = utc;
        UpdatedAt = utc;
    }

    public void MarkCancelled(DateTime atUtc, string? reason = null)
    {
        Guard.Against(Status is not (StockCountStatus.Draft or StockCountStatus.Counting),
            "Yalnızca taslak veya devam eden sayımlar iptal edilebilir.");
        var utc = ToUtc(atUtc);
        Status = StockCountStatus.Cancelled;
        CancelledAt = utc;
        CancellationReason = Clean(reason);
        UpdatedAt = utc;
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public class StockCountLine : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid StockCountId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal SystemQuantity { get; private set; }
    public decimal? CountedQuantity { get; private set; }
    public decimal UnitCost { get; private set; }
    public string? Notes { get; private set; }

    [NotMapped]
    public decimal? VarianceQuantity => CountedQuantity.HasValue ? CountedQuantity.Value - SystemQuantity : null;

    private StockCountLine() { }

    internal StockCountLine(Guid id, Guid stockCountId, int lineNumber, Guid productId, decimal systemQuantity, decimal unitCost)
    {
        Id = id;
        StockCountId = stockCountId;
        LineNumber = lineNumber;
        ProductId = productId;
        SystemQuantity = systemQuantity;
        UnitCost = Math.Max(0m, unitCost);
    }

    internal void SetCounted(decimal countedQuantity, string? notes)
    {
        CountedQuantity = countedQuantity;
        if (notes is not null)
        {
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        }
    }
}
