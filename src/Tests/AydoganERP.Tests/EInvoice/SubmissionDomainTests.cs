using BuildingBlocks.Domain.Common;
using EInvoice.Domain;
using EInvoice.Domain.Enums;

namespace AydoganERP.Tests.EInvoice;

public class SubmissionDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc);

    private static EInvoiceSubmission Queued(bool awaitsAnswer = false) =>
        EInvoiceSubmission.Create(Guid.NewGuid(), "mysoft", Guid.NewGuid(), "ABC2026000000001", 1, awaitsAnswer, Now);

    [Fact]
    public void TemporaryFailures_BackOff_ThenGiveUp()
    {
        var submission = Queued();

        submission.MarkSendFailed("timeout", Now);
        Assert.Equal(Now.AddMinutes(1), submission.NextAttemptAt);
        submission.MarkSendFailed("timeout", Now);
        Assert.Equal(Now.AddMinutes(2), submission.NextAttemptAt);

        for (var i = 2; i < EInvoiceSubmission.MaxSendAttempts; i++)
        {
            submission.MarkSendFailed("timeout", Now);
        }

        Assert.Equal(SubmissionStatus.Failed, submission.Status);
        Assert.Null(submission.NextAttemptAt);
        Assert.Equal("timeout", submission.Detail);
    }

    [Fact]
    public void FailedDocument_CanBeRetried_WhetherOrNotItReachedTheIntegrator()
    {
        var refused = Queued();
        refused.MarkRejectedOnSend("bad address");
        refused.Retry(Now);
        Assert.Equal(SubmissionStatus.Queued, refused.Status);
        Assert.Equal(0, refused.SendAttempts);

        var sent = Queued();
        sent.MarkSent("ref", Now);
        sent.ApplyStatus(SubmissionStatus.Failed, "HATA", "schema", Now);
        Assert.Throws<DomainException>(() => sent.AssignProvider("bien"));

        sent.Retry(Now);
        Assert.Equal(SubmissionStatus.Queued, sent.Status);
        Assert.False(sent.IsSent);
        Assert.Null(sent.ProviderStatus);
        Assert.Equal(Now, sent.NextAttemptAt);

        var rejected = Queued();
        rejected.MarkSent("ref", Now);
        rejected.ApplyStatus(SubmissionStatus.Rejected, "RED", null, Now);
        Assert.Throws<DomainException>(() => rejected.Retry(Now));
    }

    [Fact]
    public void DeliveredBasicInvoice_IsSettled_ButACommercialOneWaitsForTheBuyer()
    {
        var basic = Queued();
        basic.MarkSent(null, Now);
        basic.ApplyStatus(SubmissionStatus.Delivered, "ALICIYA_ULASTI", null, Now);
        Assert.True(basic.IsSettled());
        Assert.Null(basic.NextAttemptAt);

        var commercial = Queued(awaitsAnswer: true);
        commercial.MarkSent(null, Now);
        commercial.ApplyStatus(SubmissionStatus.Delivered, "ALICIYA_ULASTI", null, Now);
        Assert.False(commercial.IsSettled());
        Assert.NotNull(commercial.NextAttemptAt);

        commercial.ApplyStatus(SubmissionStatus.Accepted, "KABUL", null, Now);
        Assert.Null(commercial.NextAttemptAt);
    }

    [Fact]
    public void Polling_StopsAfterTheFollowUpPeriod()
    {
        var submission = Queued(awaitsAnswer: true);
        submission.MarkSent(null, Now);

        submission.MarkStatusCheckFailed("timeout", Now + EInvoiceSubmission.StatusFollowUp + TimeSpan.FromMinutes(1));

        Assert.Null(submission.NextAttemptAt);
    }

    [Fact]
    public void PollDelay_GrowsAndIsCapped()
    {
        var submission = Queued();
        submission.MarkSent(null, Now);
        Assert.Equal(Now.AddMinutes(1), submission.NextAttemptAt);

        for (var i = 0; i < 12; i++)
        {
            submission.ApplyStatus(SubmissionStatus.Processing, "GIBE_GONDERILDI", null, Now);
        }

        Assert.Equal(Now.AddHours(6), submission.NextAttemptAt);
    }
}
