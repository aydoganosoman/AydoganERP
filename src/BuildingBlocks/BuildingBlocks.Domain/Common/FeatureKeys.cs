namespace BuildingBlocks.Domain.Common;

/// <summary>Canonical feature/module keys used for plan defaults, per-tenant overrides, and endpoint enforcement.</summary>
public static class FeatureKeys
{
    public const string Inventory = "module.inventory";
    public const string InventorySerialTracking = "module.inventory.serial_tracking";
    public const string Finance = "module.finance";
    public const string EInvoice = "module.einvoice";
    public const string MultiCompany = "module.multi_company";
    public const string MultiBranch = "module.multi_branch";
}
