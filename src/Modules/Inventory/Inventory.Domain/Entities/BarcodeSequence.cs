using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

/// <summary>
/// The last number a company's barcode counter gave out for a kind and prefix. It only goes up, so a barcode that was deleted
/// (and may already be printed on a label) is never generated again.
/// </summary>
public class BarcodeSequence : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public BarcodeSymbology Symbology { get; private set; }
    public string Prefix { get; private set; } = "";
    public long LastValue { get; private set; }

    private BarcodeSequence() { }
}
