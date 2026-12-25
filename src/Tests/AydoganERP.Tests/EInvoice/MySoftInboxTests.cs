using EInvoice.Abstractions;
using EInvoice.Abstractions.Enums;
using EInvoice.Integrators.MySoft;
using Microsoft.Extensions.Options;
using TenantManagement.Contracts;

namespace AydoganERP.Tests.EInvoice;

public class MySoftInboxTests
{
    private const string Username = "entegrator";

    private readonly FakeMySoftServer _server = new();
    private readonly MySoftIntegrator _integrator;

    public MySoftInboxTests()
    {
        var options = Options.Create(new MySoftOptions { ProductionUrl = "https://prod.mysoft.test/", TestUrl = "https://test.mysoft.test/" });
        _integrator = new MySoftIntegrator(new FakeHttpClientFactory(_server), options, TimeProvider.System);
    }

    private static EInvoiceCredentials Account() => new("mysoft", Username, FakeMySoftServer.Password, "connector-1", true);

    [Fact]
    public async Task List_PagesByTheLastId_InTurkishDays()
    {
        // 23:30 UTC on 30 November is already 1 December in Turkey.
        var first = new DateTime(2026, 11, 30, 23, 30, 0, DateTimeKind.Utc);
        for (var i = 0; i < MySoftIntegrator.InboxPageSize + 3; i++)
        {
            _server.Inbox.Add(Username, new FakeInboxInvoice { Status = "ALICIYA_ULASTI", ReceivedAt = first.AddMinutes(i) });
        }

        var query = new InboxQuery(first, new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc), null);
        var page1 = await _integrator.ListInboxAsync(Account(), query, CancellationToken.None);
        var page2 = await _integrator.ListInboxAsync(Account(), query with { Cursor = page1.NextCursor }, CancellationToken.None);

        var sent = _server.InboxQueries.First();
        Assert.Equal("2026-12-01", sent["StartDate"]!.GetValue<string>());
        Assert.Equal("2026-12-02", sent["EndDate"]!.GetValue<string>());
        Assert.False(sent["IsUseDocDate"]!.GetValue<bool>());
        Assert.Equal(0, sent["AfterValue"]!.GetValue<long>());

        Assert.Equal(MySoftIntegrator.InboxPageSize, page1.Items.Count);
        Assert.NotNull(page1.NextCursor);
        Assert.Equal(3, page2.Items.Count);
        Assert.Null(page2.NextCursor);
        Assert.Equal(MySoftIntegrator.InboxPageSize + 3, page1.Items.Concat(page2.Items).Select(i => i.Ettn).Distinct().Count());

        // MySoft gives Turkish time without a zone.
        Assert.Equal(first, page1.Items[0].ReceivedAt);
        Assert.Equal(DateTimeKind.Utc, page1.Items[0].ReceivedAt.Kind);
        Assert.Equal(InboxState.Received, page1.Items[0].Status.State);
        Assert.Equal("TICARIFATURA", page1.Items[0].Profile);
        Assert.Equal("SATIS", page1.Items[0].InvoiceTypeCode);
    }

    [Theory]
    [InlineData("YANIT_BEKLENIYOR", InboxState.AwaitingAnswer)]
    [InlineData("KABUL_KUYRUGUNDA", InboxState.Accepted)]
    [InlineData("KABUL", InboxState.Accepted)]
    [InlineData("RED", InboxState.Rejected)]
    [InlineData("IPTAL_EDILDI", InboxState.Cancelled)]
    [InlineData("ALICIYA_ULASTI", InboxState.Received)]
    public void Statuses_AreReadForTheReceiver(string text, InboxState expected) =>
        Assert.Equal(expected, MySoftMapper.ToInboxStatus(text, null).State);

    [Fact]
    public async Task Answer_AcceptsOrRejectsWithTheReason()
    {
        var accepted = _server.Inbox.Add(Username, new FakeInboxInvoice { Status = "YANIT_BEKLENIYOR" });
        var rejected = _server.Inbox.Add(Username, new FakeInboxInvoice { Status = "YANIT_BEKLENIYOR" });

        await _integrator.AnswerInboxAsync(Account(), accepted.Ettn, InboxAnswer.Accept, null, CancellationToken.None);
        await _integrator.AnswerInboxAsync(Account(), rejected.Ettn, InboxAnswer.Reject, "Fiyat & miktar hatalı", CancellationToken.None);

        Assert.Equal("KABUL", accepted.Answer);
        Assert.Equal(("RED", "Fiyat & miktar hatalı"), (rejected.Answer, rejected.Reason));

        var error = await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.AnswerInboxAsync(Account(), accepted.Ettn, InboxAnswer.Accept, null, CancellationToken.None));
        Assert.Equal("Fatura yanıt beklemiyor. (E409)", error.Message);
    }

    [Fact]
    public async Task StatusPdfAndTaken_UseTheEttn()
    {
        var invoice = _server.Inbox.Add(Username, new FakeInboxInvoice { Status = "YANIT_BEKLENIYOR" });

        var status = await _integrator.GetInboxStatusAsync(Account(), invoice.Ettn, CancellationToken.None);
        var pdf = await _integrator.GetInboxPdfAsync(Account(), invoice.Ettn, CancellationToken.None);
        await _integrator.MarkInboxTakenAsync(Account(), [invoice.Ettn], CancellationToken.None);

        Assert.Equal(InboxState.AwaitingAnswer, status!.State);
        Assert.Equal("Başarıyla tamamlandı", status.Detail);
        Assert.Equal(FakeMySoftServer.Pdf(invoice.Ettn.ToString()), pdf.Content);
        Assert.True(invoice.Taken);
        Assert.Null(await _integrator.GetInboxStatusAsync(Account(), Guid.NewGuid(), CancellationToken.None));
    }
}
