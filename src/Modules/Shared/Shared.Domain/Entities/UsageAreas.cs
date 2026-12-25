using Shared.Domain.Enums;

namespace Shared.Domain.Entities;

public static class UsageAreas
{
    public const UsageArea All = UsageArea.Customer | UsageArea.Stock | UsageArea.Document;

    public static bool IsValid(UsageArea value) => (value & ~All) == 0;

    /// <summary>Whether something marked <paramref name="marked"/> is offered in <paramref name="usage"/>.</summary>
    public static bool Covers(UsageArea marked, UsageArea usage) => marked == UsageArea.None || (marked & usage) != 0;
}
