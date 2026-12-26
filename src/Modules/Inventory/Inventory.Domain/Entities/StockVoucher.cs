using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

public static class StockVoucherPrefixes
{
    public static string For(StockVoucherType type) => type switch
    {
        StockVoucherType.Receipt => "GMY",
        StockVoucherType.Issue => "CMY",
        StockVoucherType.Transfer => "TRF",
        StockVoucherType.Adjustment => "DUZ",
        StockVoucherType.Opening => "ACL",
        _ => "FIS"
    };
}

public sealed record StockVoucherLineData(
    Guid ProductId,
    decimal Quantity,
    string? UnitCode = null,
    decimal? UnitCost = null,
    string? Notes = null,
    Guid? LocationId = null,
    Guid? TargetLocationId = null,
    string? LotNumber = null,
    DateOnly? ExpiryDate = null,
    IReadOnlyList<string>? SerialNumbers = null);

/// <summary>A multi-line inventory voucher supporting receipts, issues, adjustments, openings, and 1-step or 2-step warehouse transfers.</summary>
public class StockVoucher : ICrossBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? TargetBranchId { get; set; }
    public string VoucherNumber { get; private set; } = null!;
    public StockVoucherType VoucherType { get; private set; }
    public StockVoucherStatus Status { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid? TargetWarehouseId { get; private set; }
    public bool AutoReceive { get; private set; } = true;
    public DateTime VoucherDate { get; private set; }
    public string? ReasonCode { get; private set; }
    public string? ReferenceDocument { get; private set; }
    public string? Notes { get; private set; }
    public DateTime? DispatchedAt { get; private set; }
    public DateTime? PostedAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public List<StockVoucherLine> Lines { get; private set; } = new();

    private StockVoucher() { }

    public static StockVoucher Create(
        Guid id,
        string voucherNumber,
        StockVoucherType voucherType,
        Guid warehouseId,
        Guid? targetWarehouseId,
        bool autoReceive,
        DateTime voucherDate,
        string? reasonCode = null,
        string? referenceDocument = null,
        string? notes = null)
    {
        Guard.Against(string.IsNullOrWhiteSpace(voucherNumber), "Fiş numarası boş olamaz.");
        Guard.Against(!Enum.IsDefined(voucherType), "Fiş türü geçersiz.");

        var now = DateTime.UtcNow;
        var voucher = new StockVoucher
        {
            Id = id,
            VoucherNumber = voucherNumber.Trim().ToUpperInvariant(),
            VoucherType = voucherType,
            Status = StockVoucherStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now
        };
        voucher.ApplyHeader(warehouseId, targetWarehouseId, autoReceive, voucherDate, reasonCode, referenceDocument, notes);
        return voucher;
    }

    public void UpdateHeader(
        Guid warehouseId,
        Guid? targetWarehouseId,
        bool autoReceive,
        DateTime voucherDate,
        string? reasonCode = null,
        string? referenceDocument = null,
        string? notes = null)
    {
        EnsureDraft();
        ApplyHeader(warehouseId, targetWarehouseId, autoReceive, voucherDate, reasonCode, referenceDocument, notes);
        UpdatedAt = DateTime.UtcNow;
    }

    public void ReplaceLines(IEnumerable<StockVoucherLineData> lines)
    {
        EnsureDraft();
        Lines.Clear();
        var list = lines.ToList();
        var duplicateProduct = list.GroupBy(l => l.ProductId).FirstOrDefault(g => g.Count() > 1)?.Key;
        Guard.Against(duplicateProduct.HasValue, "Aynı fişte aynı ürün birden fazla satırda yer alamaz.");

        for (var i = 0; i < list.Count; i++)
        {
            Lines.Add(new StockVoucherLine(Guid.NewGuid(), Id, i + 1, VoucherType, list[i]));
        }

        UpdatedAt = DateTime.UtcNow;
    }

    public void EnsureCanDelete() =>
        Guard.Against(Status != StockVoucherStatus.Draft, "Yalnızca taslak durumundaki stok fişleri silinebilir.");

    public void MarkDispatched(DateTime atUtc)
    {
        Guard.Against(Status != StockVoucherStatus.Draft, "Yalnızca taslak durumundaki transfer fişi sevk edilebilir.");
        Guard.Against(VoucherType != StockVoucherType.Transfer || AutoReceive,
            "Sevk işlemi yalnızca iki adımlı transfer fişlerinde kullanılabilir.");
        Guard.Against(Lines.Count == 0, "Fişte en az bir kalem bulunmalıdır.");

        Status = StockVoucherStatus.InTransit;
        DispatchedAt = ToUtc(atUtc);
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkPosted(DateTime atUtc)
    {
        if (VoucherType == StockVoucherType.Transfer && !AutoReceive)
        {
            Guard.Against(Status != StockVoucherStatus.InTransit,
                "İki adımlı transfer fişi önce sevk edilmeli, ardından teslim alınmalıdır.");
            foreach (var line in Lines)
            {
                line.MarkReceived(line.Quantity);
            }
        }
        else
        {
            Guard.Against(Status != StockVoucherStatus.Draft, "Yalnızca taslak durumundaki fiş onaylanabilir.");
            Guard.Against(Lines.Count == 0, "Fişte en az bir kalem bulunmalıdır.");
            if (VoucherType == StockVoucherType.Transfer)
            {
                foreach (var line in Lines)
                {
                    line.MarkReceived(line.Quantity);
                }
            }
        }

        Status = StockVoucherStatus.Posted;
        PostedAt = ToUtc(atUtc);
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkCancelled(DateTime atUtc, string? reason = null)
    {
        Guard.Against(Status == StockVoucherStatus.Cancelled, "Bu stok fişi zaten iptal edilmiş.");
        Status = StockVoucherStatus.Cancelled;
        CancelledAt = ToUtc(atUtc);
        CancellationReason = Clean(reason);
        UpdatedAt = DateTime.UtcNow;
    }

    private void ApplyHeader(
        Guid warehouseId,
        Guid? targetWarehouseId,
        bool autoReceive,
        DateTime voucherDate,
        string? reasonCode,
        string? referenceDocument,
        string? notes)
    {
        Guard.Against(warehouseId == Guid.Empty, "Depo seçimi zorunludur.");

        if (VoucherType == StockVoucherType.Transfer)
        {
            Guard.Against(!targetWarehouseId.HasValue || targetWarehouseId.Value == Guid.Empty,
                "Transfer fişinde hedef depo zorunludur.");
            var targetId = targetWarehouseId!.Value;
            Guard.Against(targetId == warehouseId,
                "Kaynak depo ve hedef depo aynı olamaz.");
            TargetWarehouseId = targetId;
            AutoReceive = autoReceive;
        }
        else
        {
            Guard.Against(targetWarehouseId.HasValue, "Hedef depo yalnızca transfer fişlerinde seçilebilir.");
            TargetWarehouseId = null;
            AutoReceive = true;
        }

        WarehouseId = warehouseId;
        VoucherDate = ToUtc(voucherDate);
        ReasonCode = Clean(reasonCode);
        ReferenceDocument = Clean(referenceDocument);
        Notes = Clean(notes);
    }

    private void EnsureDraft() =>
        Guard.Against(Status != StockVoucherStatus.Draft, "Yalnızca taslak durumundaki stok fişleri değiştirilebilir.");

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public class StockVoucherLine : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid StockVoucherId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid ProductId { get; private set; }
    public string? UnitCode { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal? ReceivedQuantity { get; private set; }
    public decimal? UnitCost { get; private set; }
    public string? Notes { get; private set; }
    public Guid? LocationId { get; private set; }
    public Guid? TargetLocationId { get; private set; }
    public string? LotNumber { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }
    public string SerialNumbersJson { get; private set; } = "[]";

    [NotMapped]
    public IReadOnlyList<string> SerialNumbers =>
        string.IsNullOrWhiteSpace(SerialNumbersJson)
            ? []
            : JsonSerializer.Deserialize<List<string>>(SerialNumbersJson) ?? [];

    private StockVoucherLine() { }

    internal StockVoucherLine(Guid id, Guid stockVoucherId, int lineNumber, StockVoucherType voucherType, StockVoucherLineData data)
    {
        Guard.Against(data.ProductId == Guid.Empty, "Ürün seçimi zorunludur.");
        if (voucherType == StockVoucherType.Adjustment)
        {
            Guard.Against(data.Quantity == 0, "Düzeltme miktarı sıfır olamaz.");
        }
        else
        {
            Guard.Against(data.Quantity <= 0, "Miktar pozitif olmalıdır.");
        }

        Guard.Against(data.UnitCost < 0, "Birim maliyet negatif olamaz.");

        var normalizedSerials = (data.SerialNumbers ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(SerialInventory.Normalize)
            .ToList();
        var duplicateSerial = normalizedSerials.GroupBy(s => s).FirstOrDefault(g => g.Count() > 1)?.Key;
        Guard.Against(duplicateSerial is not null, $"'{duplicateSerial}' seri numarası birden fazla kez girilmiş.");

        Id = id;
        StockVoucherId = stockVoucherId;
        LineNumber = lineNumber;
        ProductId = data.ProductId;
        UnitCode = string.IsNullOrWhiteSpace(data.UnitCode) ? null : data.UnitCode.Trim().ToUpperInvariant();
        Quantity = data.Quantity;
        UnitCost = data.UnitCost;
        Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();
        LocationId = data.LocationId;
        TargetLocationId = data.TargetLocationId;
        LotNumber = string.IsNullOrWhiteSpace(data.LotNumber) ? null : StockLot.NormalizeLotNumber(data.LotNumber);
        ExpiryDate = data.ExpiryDate;
        SerialNumbersJson = JsonSerializer.Serialize(normalizedSerials);
    }

    internal void MarkReceived(decimal receivedQuantity) => ReceivedQuantity = receivedQuantity;
}
