namespace Finance.Domain.Entities;

public enum InvoiceType
{
    Outgoing = 0,   // Satış Faturası
    Incoming = 1    // Alış Faturası
}

public enum InvoiceStatus
{
    Draft = 0,
    Issued = 1,
    Cancelled = 2
}
