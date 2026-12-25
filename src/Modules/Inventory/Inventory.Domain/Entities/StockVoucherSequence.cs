using BuildingBlocks.Domain.Interfaces;

namespace Inventory.Domain.Entities;

/// <summary>Atomic per-company yearly counter for stock voucher numbers (e.g. TRF-2026-000001).</summary>
public class StockVoucherSequence : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Prefix { get; private set; } = null!;
    public int Year { get; private set; }
    public long LastValue { get; private set; }

    private StockVoucherSequence() { }

    public StockVoucherSequence(Guid id, string prefix, int year, long lastValue = 0)
    {
        Id = id;
        Prefix = prefix;
        Year = year;
        LastValue = lastValue;
    }
}
