namespace Shared.Domain.Enums;

/// <summary>
/// Where a group's categories, or a tag group's tags, are offered. None means everywhere, as before the field existed.
/// </summary>
[Flags]
public enum UsageArea
{
    None = 0,

    /// <summary>Cari kartlar.</summary>
    Customer = 1,

    /// <summary>Stok kartları.</summary>
    Stock = 2,

    /// <summary>Faturalar ve irsaliyeler.</summary>
    Document = 4,
}
