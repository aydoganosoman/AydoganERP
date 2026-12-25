using System.Xml.Linq;
using EInvoice.Abstractions;
using EInvoice.Abstractions.Enums;
using EInvoice.Integrators.Bien;
using Microsoft.Extensions.Options;
using TenantManagement.Contracts;

namespace AydoganERP.Tests.EInvoice.Bien;

public class BienInboxTests
{
    private static readonly XNamespace Tns = "http://tempuri.org/";

    private readonly FakeBienServer _server = new();
    private readonly BienIntegrator _integrator;

    public BienInboxTests()
    {
        var options = Options.Create(new BienOptions { ProductionUrl = "https://prod.bien.test/Integration", TestUrl = "https://test.bien.test/Integration" });
        _integrator = new BienIntegrator(new FakeHttpClientFactory(_server), options, TimeProvider.System);
    }

    private static EInvoiceCredentials Account(string password = FakeBienServer.Password) =>
        new("bien", FakeBienServer.Username, password, null, true);

    /// <summary>An item as Bien's test service listed it in December 2026.</summary>
    private const string RealItem = """
        <Items xmlns="http://tempuri.org/">
          <InvoiceId>TSS2026000000156</InvoiceId>
          <DocumentId>12efc9a1-a75e-4112-bc6f-4fd471510d13</DocumentId>
          <Type>ComercialInvoice</Type><TypeCode>1</TypeCode>
          <TargetTcknVkn>1700318993</TargetTcknVkn><TargetTitle>BİEN TEKNOLOJİ ANONİM ŞİRKETİ</TargetTitle>
          <EnvelopeIdentifier>e04fa55e-07e4-4998-becc-63ba52928e38</EnvelopeIdentifier>
          <Status>Approved</Status><StatusCode>1000</StatusCode>
          <EnvelopeStatus>CompletedSuccessfully</EnvelopeStatus><EnvelopeStatusCode>1300</EnvelopeStatusCode>
          <CreateDateUtc>2026-04-27T15:36:38.27</CreateDateUtc><ExecutionDate>2026-04-27T16:34:00</ExecutionDate>
          <PayableAmount>60.00</PayableAmount><TaxTotal>10.00</TaxTotal><TaxExclusiveAmount>50.00</TaxExclusiveAmount>
          <DocumentCurrencyCode>TRY</DocumentCurrencyCode><ExchangeRate>0.0000</ExchangeRate>
          <Vat1>0.00</Vat1><Vat8>0.00</Vat8><Vat10>0.00</Vat10><Vat18>0.00</Vat18><Vat20>10.00</Vat20>
          <IsArchived>true</IsArchived><InvoiceTipType>Sales</InvoiceTipType><InvoiceTipTypeCode>0</InvoiceTipTypeCode>
          <IsNew>false</IsNew><IsSeen>true</IsSeen>
        </Items>
        """;

    [Fact]
    public void RealListing_ReadsTheNumberAndEttnFromTheRightFields()
    {
        var item = BienIntegrator.ToInboxItem(XElement.Parse(RealItem));

        Assert.Equal(Guid.Parse("12efc9a1-a75e-4112-bc6f-4fd471510d13"), item.Ettn);
        Assert.Equal("TSS2026000000156", item.DocumentNumber);
        Assert.Equal("TICARIFATURA", item.Profile);
        Assert.Equal("SATIS", item.InvoiceTypeCode);
        Assert.Equal(new DateOnly(2026, 4, 27), item.IssueDate);
        Assert.Equal(new DateTime(2026, 4, 27, 15, 36, 38, 270, DateTimeKind.Utc), item.ReceivedAt);
        Assert.Equal(DateTimeKind.Utc, item.ReceivedAt.Kind);
        Assert.Equal("BİEN TEKNOLOJİ ANONİM ŞİRKETİ", item.SenderName);
        Assert.Null(item.ExchangeRate);
        Assert.Equal((50m, 10m, 60m), (item.TaxExclusiveAmount, item.TaxTotal, item.PayableAmount));
        Assert.Equal(InboxState.Accepted, item.Status.State);
        Assert.Equal("Approved (1000)", item.Status.ProviderStatus);
    }

    [Theory]
    [InlineData("WaitingForAprovement", InboxState.AwaitingAnswer)]
    [InlineData("Declined", InboxState.Rejected)]
    [InlineData("Return", InboxState.Rejected)]
    [InlineData("Canceled", InboxState.Cancelled)]
    [InlineData("SentToGib", InboxState.Received)]
    public void Statuses_AreReadForTheReceiver(string status, InboxState expected) =>
        Assert.Equal(expected, BienIntegrator.ToInboxStatus(status, "1000", null).State);

    [Fact]
    public async Task List_AsksForTheReceiptPeriodInTurkishTime_AndPages()
    {
        var from = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        for (var i = 0; i < BienIntegrator.InboxPageSize + 5; i++)
        {
            _server.Inbox.Add(FakeBienServer.Username, new FakeInboxInvoice { Status = "SentToGib", ReceivedAt = from.AddMinutes(i + 1) });
        }

        // Received after the period: not listed.
        _server.Inbox.Add(FakeBienServer.Username, new FakeInboxInvoice { Status = "SentToGib", ReceivedAt = from.AddDays(3) });

        var query = new InboxQuery(from, from.AddDays(2), null);
        var first = await _integrator.ListInboxAsync(Account(), query, CancellationToken.None);
        var second = await _integrator.ListInboxAsync(Account(), query with { Cursor = first.NextCursor }, CancellationToken.None);

        Assert.Empty(_server.SchemaErrors);
        Assert.Equal(BienIntegrator.InboxPageSize, first.Items.Count);
        Assert.Equal("1", first.NextCursor);
        Assert.Equal(5, second.Items.Count);
        Assert.Null(second.NextCursor);

        var sent = _server.Envelopes.Last().Descendants(Tns + "query").Single();
        Assert.Equal("2026-12-01T03:00:00", sent.Element(Tns + "CreateStartDate")!.Value);
        Assert.Equal("2026-12-03T03:00:00", sent.Element(Tns + "CreateEndDate")!.Value);
        Assert.Equal("1", sent.Attribute("PageIndex")!.Value);
    }

    [Fact]
    public async Task Answer_SendsTheResponse_AndARefusalSaysWhy()
    {
        var waiting = _server.Inbox.Add(FakeBienServer.Username, new FakeInboxInvoice { Status = "WaitingForAprovement" });

        await _integrator.AnswerInboxAsync(Account(), waiting.Ettn, InboxAnswer.Reject, " Fiyat hatalı ", CancellationToken.None);

        Assert.Empty(_server.SchemaErrors);
        Assert.Equal("Declined", waiting.Answer);
        Assert.Equal("Fiyat hatalı", waiting.Reason);

        var error = await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.AnswerInboxAsync(Account(), waiting.Ettn, InboxAnswer.Accept, null, CancellationToken.None));
        Assert.Equal("Fatura yanıt verilebilir durumda değil.", error.Message);
    }

    [Fact]
    public async Task StatusPdfAndTaken_UseTheEttn()
    {
        var invoice = _server.Inbox.Add(FakeBienServer.Username, new FakeInboxInvoice { Status = "WaitingForAprovement" });

        var status = await _integrator.GetInboxStatusAsync(Account(), invoice.Ettn, CancellationToken.None);
        var pdf = await _integrator.GetInboxPdfAsync(Account(), invoice.Ettn, CancellationToken.None);
        await _integrator.MarkInboxTakenAsync(Account(), [invoice.Ettn], CancellationToken.None);

        Assert.Empty(_server.SchemaErrors);
        Assert.Equal(InboxState.AwaitingAnswer, status!.State);
        Assert.Equal(FakeBienServer.Pdf(invoice.Ettn), pdf.Content);
        Assert.True(invoice.Taken);
        Assert.Null(await _integrator.GetInboxStatusAsync(Account(), Guid.NewGuid(), CancellationToken.None));
        await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.GetInboxPdfAsync(Account(), Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task WrongPassword_IsARefusal()
    {
        await Assert.ThrowsAsync<IntegratorRejectedException>(() => _integrator.ListInboxAsync(Account("Yanlis-Sifre-9"),
            new InboxQuery(DateTime.UtcNow.AddDays(-1), DateTime.UtcNow, null), CancellationToken.None));
    }
}
