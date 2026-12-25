namespace Inventory.Domain.Enums;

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
