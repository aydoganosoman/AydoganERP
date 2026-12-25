using BuildingBlocks.Domain.Common;
using EInvoice.Domain;
using EInvoice.Domain.Enums;

namespace AydoganERP.Tests.EInvoice;

public class InboxDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc);

    private static IncomingInvoice Received(string profile = "TICARIFATURA",
        IncomingInvoiceStatus status = IncomingInvoiceStatus.AwaitingAnswer, DateTime? receivedAt = null) =>
        IncomingInvoice.Receive("bien", Guid.NewGuid(), "SAT2026000000001", profile, "satis", new DateOnly(2026, 12, 17),
            receivedAt ?? Now.AddHours(-1), "1700318993", " Satıcı A.Ş. ", "try", 0m, 50m, 10m, 60m, status, "WaitingForAprovement",
            null, Now);

    [Fact]
    public void Receive_TidiesTheListing()
    {
        var invoice = Received();

        Assert.Equal("SATIS", invoice.InvoiceTypeCode);
        Assert.Equal("Satıcı A.Ş.", invoice.SenderName);
        Assert.Equal("TRY", invoice.Currency);
        Assert.Null(invoice.ExchangeRate);
        Assert.True(invoice.IsCommercial);
        Assert.Equal(invoice.ReceivedAt + IncomingInvoice.AnswerPeriod, invoice.AnswerDeadline);
    }

    [Fact]
    public void BasicInvoice_IsOnlyReceived_AndCannotBeAnswered()
    {
        var invoice = Received("TEMELFATURA", IncomingInvoiceStatus.Accepted);

        Assert.Equal(IncomingInvoiceStatus.Received, invoice.Status);
        Assert.Null(invoice.AnswerDeadline);
        Assert.False(invoice.CanAnswer(Now));
        Assert.Throws<DomainException>(() => invoice.RecordAnswer(true, null, Now));
    }

    [Fact]
    public void CommercialInvoice_IsAnsweredOnce_WithinItsPeriod()
    {
        var invoice = Received();

        Assert.Throws<DomainException>(() => invoice.RecordAnswer(false, " ", Now));
        invoice.RecordAnswer(false, " Fiyat hatalı ", Now);

        Assert.Equal(IncomingInvoiceStatus.Rejected, invoice.Status);
        Assert.Equal("Fiyat hatalı", invoice.AnswerReason);
        Assert.Equal(Now, invoice.AnsweredAt);
        Assert.Throws<DomainException>(() => invoice.RecordAnswer(true, null, Now));

        var late = Received(receivedAt: Now - IncomingInvoice.AnswerPeriod - TimeSpan.FromMinutes(1));
        var error = Assert.Throws<DomainException>(() => late.RecordAnswer(true, null, Now));
        Assert.Contains("süresi", error.Message);
    }

    [Fact]
    public void SyncStatus_DoesNotUndoAnAnswer_ButACancellationWins()
    {
        var invoice = Received();
        invoice.RecordAnswer(true, null, Now);

        // The integrator has not caught up with the answer yet.
        invoice.ApplyStatus(IncomingInvoiceStatus.AwaitingAnswer, "WaitingForAprovement", null, Now);
        Assert.Equal(IncomingInvoiceStatus.Accepted, invoice.Status);

        invoice.ApplyStatus(IncomingInvoiceStatus.Cancelled, "Canceled", "Satıcı iptal etti", Now);
        Assert.Equal(IncomingInvoiceStatus.Cancelled, invoice.Status);
        Assert.Equal("Satıcı iptal etti", invoice.Detail);
    }

    [Fact]
    public void AnswerGivenAtTheIntegrator_IsTakenFromTheSync()
    {
        var invoice = Received();

        invoice.ApplyStatus(IncomingInvoiceStatus.Accepted, "Approved", null, Now);

        Assert.Equal(IncomingInvoiceStatus.Accepted, invoice.Status);
        Assert.False(invoice.CanAnswer(Now));
        Assert.Null(invoice.AnsweredAt);
    }

    [Fact]
    public void SyncWindow_StartsAMonthBack_ThenOverlapsTheLastRead()
    {
        var sync = InboxSync.Create(Now);

        Assert.Equal((Now - InboxSync.InitialLookback, Now), sync.Window("bien", Now));

        var until = Now.AddHours(-1);
        sync.Succeeded("bien", until, Now, TimeSpan.FromMinutes(15));
        Assert.Equal((until - InboxSync.Overlap, Now), sync.Window("bien", Now));
        Assert.Equal(Now.AddMinutes(15), sync.NextSyncAt);

        // Another integrator has its own inbox: start over.
        Assert.Equal(Now - InboxSync.InitialLookback, sync.Window("mysoft", Now).From);
    }

    [Fact]
    public void SyncFailures_BackOff_NeverSoonerThanTheInterval_NorLaterThanTwoHours()
    {
        var sync = InboxSync.Create(Now);
        var interval = TimeSpan.FromMinutes(15);

        sync.Failed("timeout", Now, interval);
        Assert.Equal(Now + interval, sync.NextSyncAt);
        Assert.Equal(1, sync.Failures);

        for (var i = 0; i < 10; i++)
        {
            sync.Failed("timeout", Now, interval);
        }

        Assert.Equal(Now.AddHours(2), sync.NextSyncAt);
        Assert.Equal("timeout", sync.LastError);

        sync.Succeeded("bien", Now, Now, interval);
        Assert.Equal(0, sync.Failures);
        Assert.Null(sync.LastError);
    }
}
