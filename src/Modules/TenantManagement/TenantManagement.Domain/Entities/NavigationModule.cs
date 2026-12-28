namespace TenantManagement.Domain.Entities;

/// <summary>
/// A sub-module (menu item) in the global navigation catalog. Its parent group, order and visibility are managed by the
/// global SuperAdmin and apply live to every tenant, filtered by the tenant's licensed features.
/// </summary>
public class NavigationModule
{
    public string Key { get; private set; } = null!;
    public string GroupKey { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Route { get; private set; }
    public string? Icon { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsVisible { get; private set; } = true;
    /// <summary>Licensed feature (FeatureKeys) the tenant must have enabled to see this item; null means always licensed.</summary>
    public string? RequiredFeatureKey { get; private set; }
    /// <summary>Permission the user needs to see this item; null means every tenant user.</summary>
    public string? RequiredPermission { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public string? UpdatedBy { get; private set; }

    private NavigationModule() { }

    public static NavigationModule Create(
        string key,
        string groupKey,
        string name,
        string? route,
        string? icon,
        int displayOrder,
        bool isVisible,
        string? requiredFeatureKey,
        string? requiredPermission,
        string? updatedBy = null)
    {
        var module = new NavigationModule { Key = NavigationKeys.Normalize(key, "Alt modül") };
        module.Update(groupKey, name, route, icon, displayOrder, isVisible, requiredFeatureKey, requiredPermission, updatedBy);
        return module;
    }

    public void Update(
        string groupKey,
        string name,
        string? route,
        string? icon,
        int displayOrder,
        bool isVisible,
        string? requiredFeatureKey,
        string? requiredPermission,
        string? updatedBy)
    {
        GroupKey = NavigationKeys.Normalize(groupKey, "Modül grubu");
        Name = NavigationKeys.RequireName(name, "Alt modül");
        Route = NavigationKeys.Clean(route, NavigationKeys.MaxRouteLength, "Rota");
        Icon = NavigationKeys.Clean(icon, NavigationKeys.MaxIconLength, "İkon");
        DisplayOrder = displayOrder;
        IsVisible = isVisible;
        RequiredFeatureKey = NavigationKeys.Clean(requiredFeatureKey, NavigationKeys.MaxFeatureKeyLength, "Özellik anahtarı")?.ToLowerInvariant();
        RequiredPermission = NavigationKeys.Clean(requiredPermission, NavigationKeys.MaxPermissionLength, "Yetki kodu");
        UpdatedAt = DateTime.UtcNow;
        UpdatedBy = updatedBy;
    }
}
