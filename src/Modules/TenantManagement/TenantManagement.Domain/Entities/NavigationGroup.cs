namespace TenantManagement.Domain.Entities;

/// <summary>A top-level ERP side-menu group in the global navigation catalog (e.g. Finans, Satış &amp; Belgeler).</summary>
public class NavigationGroup
{
    public string Key { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Icon { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsVisible { get; private set; } = true;
    public DateTime UpdatedAt { get; private set; }
    public string? UpdatedBy { get; private set; }

    private NavigationGroup() { }

    public static NavigationGroup Create(string key, string name, string? icon, int displayOrder, bool isVisible, string? updatedBy = null)
    {
        var group = new NavigationGroup { Key = NavigationKeys.Normalize(key, "Modül grubu") };
        group.Update(name, icon, displayOrder, isVisible, updatedBy);
        return group;
    }

    public void Update(string name, string? icon, int displayOrder, bool isVisible, string? updatedBy)
    {
        Name = NavigationKeys.RequireName(name, "Modül grubu");
        Icon = NavigationKeys.Clean(icon, NavigationKeys.MaxIconLength, "İkon");
        DisplayOrder = displayOrder;
        IsVisible = isVisible;
        UpdatedAt = DateTime.UtcNow;
        UpdatedBy = updatedBy;
    }
}
