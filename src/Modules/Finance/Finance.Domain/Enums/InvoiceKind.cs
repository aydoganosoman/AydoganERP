namespace Finance.Domain.Enums;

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
