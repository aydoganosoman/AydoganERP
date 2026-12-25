using EInvoice.Abstractions;
using Finance.Contracts;
using Finance.Contracts.Enums;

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

    /// <summary>A receiver's UBL-TR ReceiptAdvice: of 2 pieces, 1 received and 1 rejected; 5 kg short by 1.</summary>
    public static byte[] ReceiptAdviceUbl(Guid despatchEttn, string despatchNumber) => System.Text.Encoding.UTF8.GetBytes($"""
        <?xml version="1.0" encoding="UTF-8"?>
        <ReceiptAdvice xmlns="urn:oasis:names:specification:ubl:schema:xsd:ReceiptAdvice-2"
            xmlns:cac="urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2"
            xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2">
          <cbc:UBLVersionID>2.1</cbc:UBLVersionID>
          <cbc:CustomizationID>TR1.2.1</cbc:CustomizationID>
          <cbc:ProfileID>TEMELIRSALIYE</cbc:ProfileID>
          <cbc:ID>ALC2026000000007</cbc:ID>
          <cbc:UUID>6f1f3c52-3f0a-4f2e-9d55-0c4f1d3a8b21</cbc:UUID>
          <cbc:IssueDate>2026-12-18</cbc:IssueDate>
          <cbc:IssueTime>10:15:00</cbc:IssueTime>
          <cbc:ReceiptAdviceTypeCode>SEVK</cbc:ReceiptAdviceTypeCode>
          <cbc:Note>Bir koli hasarlı geldi.</cbc:Note>
          <cac:DespatchDocumentReference>
            <cbc:ID>{despatchNumber}</cbc:ID>
            <cbc:IssueDate>2026-12-17</cbc:IssueDate>
          </cac:DespatchDocumentReference>
          <cac:Shipment>
            <cbc:ID>1</cbc:ID>
            <cac:Delivery>
              <cbc:ActualDeliveryDate>2026-12-18</cbc:ActualDeliveryDate>
              <cbc:ActualDeliveryTime>09:30:00</cbc:ActualDeliveryTime>
            </cac:Delivery>
          </cac:Shipment>
          <cac:ReceiptLine>
            <cbc:ID>1</cbc:ID>
            <cbc:ReceivedQuantity unitCode="C62">1</cbc:ReceivedQuantity>
            <cbc:RejectedQuantity unitCode="C62">1</cbc:RejectedQuantity>
            <cbc:RejectReason>Hasarlı</cbc:RejectReason>
            <cac:DespatchLineReference>
              <cbc:LineID>1</cbc:LineID>
              <cac:DocumentReference><cbc:ID>{despatchEttn}</cbc:ID><cbc:IssueDate>2026-12-17</cbc:IssueDate></cac:DocumentReference>
            </cac:DespatchLineReference>
            <cac:Item><cbc:Name>Ürün</cbc:Name></cac:Item>
          </cac:ReceiptLine>
          <cac:ReceiptLine>
            <cbc:ID>2</cbc:ID>
            <cbc:ReceivedQuantity unitCode="KGM">4</cbc:ReceivedQuantity>
            <cbc:ShortQuantity unitCode="KGM">1</cbc:ShortQuantity>
            <cac:DespatchLineReference><cbc:LineID>2</cbc:LineID></cac:DespatchLineReference>
            <cac:Item><cbc:Name>Toz</cbc:Name></cac:Item>
          </cac:ReceiptLine>
        </ReceiptAdvice>
        """.Trim());
}
