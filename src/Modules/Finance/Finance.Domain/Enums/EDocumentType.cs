namespace Finance.Domain.Enums;

/// <summary>Which electronic document an invoice is sent as. Incoming invoices may be paper.</summary>
public enum EDocumentType
{
    None = 0,       // Kağıt / elektronik değil
    EInvoice = 1,   // E-Fatura
    EArchive = 2    // E-Arşiv
}
