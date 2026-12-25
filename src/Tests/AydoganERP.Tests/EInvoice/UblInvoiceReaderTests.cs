using System.Text;
using System.Xml.Linq;
using EInvoice.Abstractions;
using EInvoice.Ubl;
using Finance.Contracts;
using Finance.Contracts.Enums;

namespace AydoganERP.Tests.EInvoice;

public class UblInvoiceReaderTests
{
    /// <summary>The UBL a seller would send: the sample written by our own writer, the seller being its supplier.</summary>
    public static byte[] Xml(InvoiceDocument document, SellerParty? seller = null)
    {
        using var buffer = new MemoryStream();
        new XDocument(new XDeclaration("1.0", "UTF-8", null), UblInvoiceWriter.Write(document, seller ?? EDocumentSamples.Seller))
            .Save(buffer);
        return buffer.ToArray();
    }

    [Fact]
    public void ReadsTheSellerLinesAndTotals_OfAWrittenInvoice()
    {
        var document = EDocumentSamples.Document();

        var draft = UblInvoiceReader.Read(Xml(document));

        Assert.Equal(document.Ettn, draft.Ettn);
        Assert.Equal("ABC2026000000001", draft.DocumentNumber);
        Assert.Equal(EDocumentKind.EInvoice, draft.DocumentKind);
        Assert.Equal(DocumentScenario.Basic, draft.Scenario);
        Assert.Equal(DocumentInvoiceKind.Sale, draft.Kind);
        Assert.Equal(document.IssueDateUtc, draft.IssueDateUtc);
        Assert.Equal("TRY", draft.CurrencyCode);
        Assert.Equal("9876543210", draft.Seller.TaxNumber);
        Assert.Equal("Aydoğan Yazılım A.Ş.", draft.Seller.Name);
        Assert.Equal("Beşiktaş", draft.Seller.TaxOffice);
        Assert.Equal("İstanbul", draft.Seller.City);
        Assert.Equal("Teşekkürler", draft.Notes); // the YALNIZ note is left out
        Assert.Equal(18m, draft.VatTotal);
        Assert.Equal(107.99m, draft.PayableTotal);

        var line = Assert.Single(draft.Lines);
        Assert.Equal(("Ürün", "P-1", "C62"), (line.Description, line.ProductCode, line.UnitCode));
        Assert.Equal((3m, 33.33m, 10m, 20m), (line.Quantity, line.UnitPrice, line.DiscountRate, line.VatRate));
    }

    [Fact]
    public void ReadsAnEArchiveReturnInvoice()
    {
        var document = EDocumentSamples.Document(kind: EDocumentKind.EArchive, scenario: DocumentScenario.EArchive) with
        {
            Kind = DocumentInvoiceKind.Return,
            ReturnInvoiceNumber = "XYZ2026000000009",
            ReturnInvoiceDate = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc)
        };

        var draft = UblInvoiceReader.Read(Xml(document));

        Assert.Equal(EDocumentKind.EArchive, draft.DocumentKind);
        Assert.Equal(DocumentScenario.EArchive, draft.Scenario);
        Assert.Equal(DocumentInvoiceKind.Return, draft.Kind);
        Assert.Equal("XYZ2026000000009", draft.ReturnInvoiceNumber);
        Assert.Equal(new DateOnly(2026, 12, 1), DateOnly.FromDateTime(draft.ReturnInvoiceDate!.Value.AddHours(3)));
    }

    [Fact]
    public void ADiscountGivenOnlyAsAnAmount_BecomesItsRate()
    {
        var xml = XDocument.Load(new MemoryStream(Xml(EDocumentSamples.Document())));
        var cbc = UblInvoiceWriter.Cbc;
        foreach (var factor in xml.Descendants(cbc + "MultiplierFactorNumeric").ToList())
        {
            factor.Remove();
        }

        var line = Assert.Single(UblInvoiceReader.Read(Encoding.UTF8.GetBytes(xml.ToString())).Lines);

        Assert.Equal(10m, line.DiscountRate); // 10.00 of 99.99, to Finance's two decimals
    }

    [Fact]
    public void ADocumentWithADtd_IsRefused()
    {
        const string xml = """
            <?xml version="1.0"?>
            <!DOCTYPE Invoice [<!ENTITY x SYSTEM "file:///etc/passwd">]>
            <Invoice xmlns="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2">&x;</Invoice>
            """;

        Assert.Throws<IntegratorRejectedException>(() => UblInvoiceReader.Read(Encoding.UTF8.GetBytes(xml)));
    }

    [Theory]
    [InlineData("<DespatchAdvice xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:DespatchAdvice-2\"/>")]
    [InlineData("not xml")]
    public void SomethingElse_IsRefused(string xml)
    {
        Assert.Throws<IntegratorRejectedException>(() => UblInvoiceReader.Read(Encoding.UTF8.GetBytes(xml)));
    }
}
