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

/// <summary>Which electronic document an invoice is sent as. Incoming invoices may be paper.</summary>
public enum EDocumentType
{
    None = 0,       // Kağıt / elektronik değil
    EInvoice = 1,   // E-Fatura
    EArchive = 2    // E-Arşiv
}

/// <summary>The GİB profile (senaryo) of an e-document.</summary>
public enum InvoiceScenario
{
    Basic = 1,              // Temel Fatura
    Commercial = 2,         // Ticari Fatura
    PassengerAccompanied = 3, // Yolcu Beraber
    Export = 4,             // İhracat
    Public = 6,             // Kamu
    EArchive = 7            // E-Arşiv Fatura
}

/// <summary>The GİB invoice type (fatura tipi). Named Kind because InvoiceType already means direction.</summary>
public enum InvoiceKind
{
    Sale = 1,               // Satış
    Return = 2,             // İade
    Withholding = 3,        // Tevkifat
    Exception = 4,          // İstisna
    SpecialBase = 5,        // Özel Matrah
    ExportRegistered = 6    // İhraç Kayıtlı
}
