namespace TenantManagement.Domain.Entities;

/// <summary>
/// Optional per-tenant deviation from the global navigation catalog. Null fields inherit the global value, so catalog
/// changes keep flowing to the tenant for everything it has not explicitly overridden.
/// </summary>
public class TenantNavigationOverride
{
    public Guid TenantId { get; private set; }
    public string ModuleKey { get; private set; } = null!;
    public bool? IsVisible { get; private set; }
    public int? DisplayOrder { get; private set; }
    public string? GroupKey { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public string? UpdatedBy { get; private set; }

    private TenantNavigationOverride() { }

    public static TenantNavigationOverride Create(
        Guid tenantId,
        string moduleKey,
        bool? isVisible,
        int? displayOrder,
        string? groupKey,
        string? updatedBy)
    {
        var item = new TenantNavigationOverride
        {
            TenantId = tenantId,
            ModuleKey = NavigationKeys.Normalize(moduleKey, "Alt modül")
        };
        item.Update(isVisible, displayOrder, groupKey, updatedBy);
        return item;
    }

    public void Update(bool? isVisible, int? displayOrder, string? groupKey, string? updatedBy)
    {
        IsVisible = isVisible;
        DisplayOrder = displayOrder;
        GroupKey = string.IsNullOrWhiteSpace(groupKey) ? null : NavigationKeys.Normalize(groupKey, "Modül grubu");
        UpdatedAt = DateTime.UtcNow;
        UpdatedBy = updatedBy;
    }

    public bool IsEmpty => IsVisible is null && DisplayOrder is null && GroupKey is null;
}
