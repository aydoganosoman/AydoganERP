using EInvoice.Abstractions;
using Finance.Contracts;

namespace AydoganERP.Tests.EInvoice;

/// <summary>Documents as Finance hands them to the integrators: one discounted line, 20% VAT.</summary>
internal static class EDocumentSamples
{
    public static readonly SellerParty Seller = new("Aydoğan Yazılım A.Ş.", "9876543210", "Beşiktaş", "İstanbul", "Beşiktaş",
        "Barbaros Blv. 10", "info@aydogan.test", "02120000000", "https://aydogan.test", "0123456789000015", "123456");

    public static InvoiceDocument Document(string buyerName = "Alıcı A.Ş.", string taxNumber = "1234567890",
        EDocumentKind kind = EDocumentKind.EInvoice, DocumentScenario scenario = DocumentScenario.Basic) =>
        new(Guid.NewGuid(), "ABC2026000000001", Guid.NewGuid(), kind, scenario, DocumentInvoiceKind.Sale,
            new DateTime(2026, 12, 31, 22, 30, 0, DateTimeKind.Utc), "TRY", 1,
            new InvoiceDocumentParty(taxNumber, buyerName, "Kadıköy", "Türkiye", "İstanbul", "Kadıköy", "Moda Cd. 1",
                "alici@test.local", null, "urn:mail:defaultpk@alici.com"),
            "Teşekkürler", null, null, 99.99m, 10m, 18m, 0m, 107.99m, 107.99m,
            [new InvoiceDocumentLine(1, "P-1", "Ürün", "C62", 3, 33.33m, 10, 99.99m, 10m, 89.99m, 20, 18m, null, null, null, null, 0, 107.99m)]);
}
