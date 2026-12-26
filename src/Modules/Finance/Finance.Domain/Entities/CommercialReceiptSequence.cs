using BuildingBlocks.Domain.Interfaces;

namespace Finance.Domain.Entities;

/// <summary>Atomic per-company yearly counter for commercial and retail receipt numbers (e.g. PSF-2026-000001).</summary>
public class CommercialReceiptSequence : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Prefix { get; private set; } = null!;
    public int Year { get; private set; }
    public long LastValue { get; private set; }

    private CommercialReceiptSequence() { }

    public CommercialReceiptSequence(Guid id, string prefix, int year, long lastValue = 0)
    {
        Id = id;
        Prefix = prefix;
        Year = year;
        LastValue = lastValue;
    }
}
