namespace Customers.Domain.Entities;

public enum CustomerType
{
    Customer = 0,
    Supplier = 1,
    Both = 2
}

public enum PartyType
{
    Individual = 1,
    Entity = 2
}

public enum CustomerStatus
{
    Active = 0,
    Passive = 1,
    Blocked = 2
}

public enum CustomerNumberType
{
    Tapdk = 1,
    Mersis = 2,
    Epdk = 3,
    CustomerNo = 4
}

/// <summary>The GİB document a mailbox alias (posta kutusu etiketi) receives.</summary>
public enum EInvoiceDocumentKind
{
    EInvoice = 1,
    EDespatch = 2
}
