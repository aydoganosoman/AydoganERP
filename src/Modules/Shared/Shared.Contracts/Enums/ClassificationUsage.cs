namespace Shared.Contracts.Enums;

/// <summary>Where a category or tag is used; a group or tag group marked for none of these is offered everywhere.</summary>
public enum ClassificationUsage
{
    /// <summary>Cari kartlar.</summary>
    Customer = 1,

    /// <summary>Stok kartları.</summary>
    Stock = 2,

    /// <summary>Faturalar ve irsaliyeler.</summary>
    Document = 4,
}
