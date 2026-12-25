using BuildingBlocks.Domain.Common;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Finance.Domain.Enums;

namespace AydoganERP.Tests;

public class CheckNoteDomainTests
{
    private static readonly DateTime IssueDate = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime DueDate = new(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc);
    private static readonly MoneyAmount Amount = MoneyAmount.Create(25000m, "TRY", 1m);

    [Fact]
    public void ReceivedCheck_DepositAndCollect_TransitionsCorrectly()
    {
        var customerId = Guid.NewGuid();
        var bankAccountId = Guid.NewGuid();
        var txId = Guid.NewGuid();

        var (note, createdHistory) = CheckNote.CreateReceived(
            CheckNoteKind.Check, "chk-1001", customerId, IssueDate, DueDate, Amount);

        Assert.Equal(CheckNoteStatus.InPortfolio, note.Status);
        Assert.Equal("CHK-1001", note.DocumentNumber);
        Assert.Null(createdHistory.FromStatus);
        Assert.Equal(CheckNoteStatus.InPortfolio, createdHistory.ToStatus);

        var depHistory = note.DepositToBank(bankAccountId, IssueDate.AddDays(5));
        Assert.Equal(CheckNoteStatus.DepositedToBank, note.Status);
        Assert.Equal(CheckNoteStatus.InPortfolio, depHistory.FromStatus);
        Assert.Equal(bankAccountId, note.BankAccountId);

        var colHistory = note.MarkCollected(bankAccountId, txId, DueDate);
        Assert.Equal(CheckNoteStatus.Collected, note.Status);
        Assert.Equal(CheckNoteStatus.DepositedToBank, colHistory.FromStatus);
        Assert.Equal(txId, note.SettlementTransactionId);

        Assert.Throws<DomainException>(() => note.MarkBounced(DueDate.AddDays(1)));
    }

    [Fact]
    public void ReceivedCheck_EndorseBounceReturnAndCancel_WorkAsExpected()
    {
        var customerA = Guid.NewGuid();
        var customerB = Guid.NewGuid();

        var (toEndorse, _) = CheckNote.CreateReceived(CheckNoteKind.Check, "CHK-2", customerA, IssueDate, DueDate, Amount);
        Assert.Throws<DomainException>(() => toEndorse.Endorse(customerA, IssueDate.AddDays(1)));
        toEndorse.Endorse(customerB, IssueDate.AddDays(2));
        Assert.Equal(CheckNoteStatus.Endorsed, toEndorse.Status);
        Assert.Equal(customerB, toEndorse.EndorsedToCustomerId);
        Assert.Throws<DomainException>(() => toEndorse.MarkCollected(Guid.NewGuid(), Guid.NewGuid(), DueDate));

        var (toBounce, _) = CheckNote.CreateReceived(CheckNoteKind.PromissoryNote, "SNT-1", customerA, IssueDate, DueDate, Amount);
        toBounce.DepositToBank(Guid.NewGuid(), IssueDate.AddDays(3));
        toBounce.MarkBounced(DueDate);
        Assert.Equal(CheckNoteStatus.Bounced, toBounce.Status);
        toBounce.MarkReturned(DueDate.AddDays(2));
        Assert.Equal(CheckNoteStatus.Returned, toBounce.Status);

        var (toCancel, _) = CheckNote.CreateReceived(CheckNoteKind.Check, "CHK-3", customerA, IssueDate, DueDate, Amount);
        toCancel.Cancel(IssueDate.AddDays(1));
        Assert.Equal(CheckNoteStatus.Cancelled, toCancel.Status);
        Assert.Throws<DomainException>(() => toCancel.MarkCollected(Guid.NewGuid(), Guid.NewGuid(), DueDate));
    }

    [Fact]
    public void IssuedCheck_PayAndCancel_RejectsReceivedOnlyTransitions()
    {
        var supplierId = Guid.NewGuid();
        var bankAccountId = Guid.NewGuid();
        var txId = Guid.NewGuid();

        var (issued, _) = CheckNote.CreateIssued(CheckNoteKind.Check, "VR-01", supplierId, IssueDate, DueDate, Amount);
        Assert.Equal(CheckNoteDirection.Issued, issued.Direction);
        Assert.Throws<DomainException>(() => issued.DepositToBank(bankAccountId, IssueDate.AddDays(1)));
        Assert.Throws<DomainException>(() => issued.Endorse(Guid.NewGuid(), IssueDate.AddDays(1)));
        Assert.Throws<DomainException>(() => issued.MarkCollected(bankAccountId, txId, DueDate));

        issued.MarkPaid(bankAccountId, txId, DueDate);
        Assert.Equal(CheckNoteStatus.Paid, issued.Status);
        Assert.Equal(txId, issued.SettlementTransactionId);

        var (toCancel, _) = CheckNote.CreateIssued(CheckNoteKind.PromissoryNote, "VS-01", supplierId, IssueDate, DueDate, Amount);
        toCancel.Cancel(IssueDate.AddDays(1));
        Assert.Equal(CheckNoteStatus.Cancelled, toCancel.Status);
    }

    [Fact]
    public void Create_RejectsDueDateBeforeIssueDate()
    {
        Assert.Throws<DomainException>(() => CheckNote.CreateReceived(
            CheckNoteKind.Check, "CHK-BAD", Guid.NewGuid(), DueDate, IssueDate, Amount));
    }
}
