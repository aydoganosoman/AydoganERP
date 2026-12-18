namespace Shared.Domain.Entities;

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

public static class UsageAreas
{
    public const UsageArea All = UsageArea.Customer | UsageArea.Stock | UsageArea.Document;

    public static bool IsValid(UsageArea value) => (value & ~All) == 0;

    /// <summary>Whether something marked <paramref name="marked"/> is offered in <paramref name="usage"/>.</summary>
    public static bool Covers(UsageArea marked, UsageArea usage) => marked == UsageArea.None || (marked & usage) != 0;
}
