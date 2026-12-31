namespace CompanySettings.Domain.Enums;

/// <summary>Supported document and label types for report and print templates.</summary>
public enum ReportDocumentType
{
    SalesInvoice = 0,
    PurchaseInvoice = 1,
    Despatch = 2,
    CollectionReceipt = 3,
    PaymentReceipt = 4,
    CustomerStatement = 5,
    ProductBarcodeLabel = 6,
    ShelfLabel = 7,
    StockVoucher = 8,
    StockCount = 9,
    CustomReport = 10,
    SalesQuote = 11,
    PurchaseQuote = 12,
    SalesOrder = 13,
    PurchaseOrder = 14
}
