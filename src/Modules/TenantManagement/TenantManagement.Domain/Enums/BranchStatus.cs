namespace TenantManagement.Domain.Enums;

/// <summary>Şube veya işyerinin operasyonel durumu.</summary>
public enum BranchStatus
{
    /// <summary>Aktif ve işlem yapılabilir durumda.</summary>
    Active = 0,

    /// <summary>Pasif; yeni işlem ve token bağlamı seçiminde kullanılamaz.</summary>
    Passive = 1
}
