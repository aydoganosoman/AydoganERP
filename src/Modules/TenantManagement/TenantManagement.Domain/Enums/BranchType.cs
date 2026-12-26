namespace TenantManagement.Domain.Enums;

/// <summary>Şube veya işyeri türü.</summary>
public enum BranchType
{
    /// <summary>Genel merkez / ana işyeri.</summary>
    Headquarters = 0,

    /// <summary>Standart şube.</summary>
    Branch = 1,

    /// <summary>Perakende mağaza.</summary>
    Store = 2,

    /// <summary>Üretim tesisi / fabrika.</summary>
    Factory = 3,

    /// <summary>Ofis / temsilcilik.</summary>
    Office = 4,

    /// <summary>Bayi / acente.</summary>
    Dealer = 5
}
