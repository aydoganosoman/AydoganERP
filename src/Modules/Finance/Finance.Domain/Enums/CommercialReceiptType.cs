namespace Finance.Domain.Enums;

/// <summary>Direction and return flag of a non-official commercial or retail receipt.</summary>
public enum CommercialReceiptType : short
{
    Sales = 1,          // Satış Fişi / Perakende Satış Fişi
    Purchase = 2,       // Alış Fişi
    SalesReturn = 3,    // Satıştan İade Fişi / Perakende İade Fişi
    PurchaseReturn = 4  // Alıştan İade Fişi
}
