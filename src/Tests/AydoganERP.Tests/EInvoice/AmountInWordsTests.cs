using EInvoice.Ubl;

namespace AydoganERP.Tests.EInvoice;

public class AmountInWordsTests
{
    [Theory]
    [InlineData(0, "Sıfır Türk Lirası")]
    [InlineData(1, "Bir Türk Lirası")]
    [InlineData(10.5, "On Türk Lirası Elli Kuruş")]
    [InlineData(107.99, "Yüz Yedi Türk Lirası Doksan Dokuz Kuruş")]
    [InlineData(1000, "Bin Türk Lirası")]
    [InlineData(1100, "Bin Yüz Türk Lirası")]
    [InlineData(2001, "İki Bin Bir Türk Lirası")]
    [InlineData(11000, "On Bir Bin Türk Lirası")]
    [InlineData(101000, "Yüz Bir Bin Türk Lirası")]
    [InlineData(1000000, "Bir Milyon Türk Lirası")]
    [InlineData(1001001.01, "Bir Milyon Bin Bir Türk Lirası Bir Kuruş")]
    [InlineData(987654321.12, "Dokuz Yüz Seksen Yedi Milyon Altı Yüz Elli Dört Bin Üç Yüz Yirmi Bir Türk Lirası On İki Kuruş")]
    public void TurkishLira_IsWrittenAsOnInvoices(double amount, string expected) =>
        Assert.Equal(expected, AmountInWords.Words((decimal)amount, "TRY"));

    [Fact]
    public void ForeignCurrency_IsNamed_AndAnUnknownOneByItsCode()
    {
        Assert.Equal("Yüz ABD Doları Beş Sent", AmountInWords.Words(100.05m, "USD"));
        Assert.Equal("Elli Avro", AmountInWords.Words(50m, "eur"));
        Assert.Equal("On Bir JPY", AmountInWords.Words(11m, "JPY"));
    }

    [Fact]
    public void Fractions_AreRoundedToCents()
    {
        Assert.Equal("Bir Türk Lirası", AmountInWords.Words(0.999m, "TRY"));
        Assert.Equal("Eksi Beş Türk Lirası", AmountInWords.Words(-5m, "TRY"));
    }

    [Fact]
    public void Note_IsFramedAsGibPrintsIt() =>
        Assert.Equal("YALNIZ #Yüz Yirmi Türk Lirası#", AmountInWords.Note(120m, "TRY"));
}
