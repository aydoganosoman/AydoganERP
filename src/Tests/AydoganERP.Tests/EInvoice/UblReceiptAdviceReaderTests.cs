using EInvoice.Abstractions;
using EInvoice.Ubl;

namespace AydoganERP.Tests.EInvoice;

public class UblReceiptAdviceReaderTests
{
    [Fact]
    public void ReadsTheAnswer_LineByLine_InUtc()
    {
        var answer = UblReceiptAdviceReader.Read(EDocumentSamples.ReceiptAdviceUbl(Guid.NewGuid(), "IRS2026000000001"));

        Assert.Equal("ALC2026000000007", answer.Number);
        Assert.Equal(Guid.Parse("6f1f3c52-3f0a-4f2e-9d55-0c4f1d3a8b21"), answer.Ettn);
        Assert.Equal(new DateTime(2026, 12, 18, 7, 15, 0, DateTimeKind.Utc), answer.IssuedAt);
        Assert.Equal(new DateTime(2026, 12, 18, 6, 30, 0, DateTimeKind.Utc), answer.DeliveredAt);
        Assert.Equal("Bir koli hasarlı geldi.", answer.Note);

        Assert.Equal(2, answer.Lines.Count);
        Assert.Equal(new DespatchAnswerLine("1", "Ürün", "C62", 1, 1, 0, 0, "Hasarlı"), answer.Lines[0]);
        Assert.Equal(new DespatchAnswerLine("2", "Toz", "KGM", 4, 0, 1, 0, null), answer.Lines[1]);
    }

    [Fact]
    public void RefusesXmlWithoutAnAnswer() =>
        Assert.Throws<IntegratorRejectedException>(() => UblReceiptAdviceReader.Read("<Invoice/>"u8.ToArray()));
}
