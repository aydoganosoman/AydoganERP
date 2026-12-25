using BuildingBlocks.Domain.Common;
using Finance.Domain.Entities;
using Finance.Domain.Events;
using Finance.Domain.ValueObjects;
using Finance.Domain.Enums;

namespace AydoganERP.Tests;

public class FinancialTransactionDomainTests
{
    [Fact]
    public void CollectionAndPayment_CreateTransactionsWithPosMetadataAndRaisePostedEvent()
    {
        var accountId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var money = MoneyAmount.Create(1500m, "TRY", 1m);
        var pos = new PosMetadata(AcquirerId: "000062", InstallmentCount: 3, ApprovalCode: "ab1234", ExternalReference: "RRN-99");

        var collection = FinancialTransaction.CreateCollection(
            accountId, customerId, DateTime.UtcNow, PaymentChannel.CreditCardPos, money, "THS-001", "POS tahsilatı", pos);

        Assert.Equal(FinancialTransactionType.Collection, collection.TransactionType);
        Assert.Equal(PaymentChannel.CreditCardPos, collection.PaymentChannel);
        Assert.Equal("000062", collection.AcquirerId);
        Assert.Equal(3, collection.InstallmentCount);
        Assert.Equal("AB1234", collection.ApprovalCode);
        Assert.Equal("RRN-99", collection.ExternalReference);
        Assert.Single(collection.DomainEvents);
        Assert.IsType<FinancialTransactionPosted>(collection.DomainEvents.First());

        var payment = FinancialTransaction.CreatePayment(
            accountId, customerId, DateTime.UtcNow, PaymentChannel.BankTransfer, money, "ODM-001", "Tedarikçi ödemesi");
        Assert.Equal(FinancialTransactionType.Payment, payment.TransactionType);
        Assert.IsType<FinancialTransactionPosted>(payment.DomainEvents.First());
    }

    [Fact]
    public void Transfer_SupportsCrossCurrency_AndRejectsInvalidCombinations()
    {
        var sourceId = Guid.NewGuid();
        var targetId = Guid.NewGuid();

        var eur = MoneyAmount.Create(100m, "EUR", 38m);
        var tryTarget = MoneyAmount.Create(3800m, "TRY", 1m);

        var fxTransfer = FinancialTransaction.CreateTransfer(sourceId, targetId, DateTime.UtcNow, eur, tryTarget, "VRM-01");
        Assert.Equal(FinancialTransactionType.Transfer, fxTransfer.TransactionType);
        Assert.Equal(100m, fxTransfer.Amount);
        Assert.Equal("EUR", fxTransfer.Currency);
        Assert.Equal(3800m, fxTransfer.CounterAmount);
        Assert.Equal("TRY", fxTransfer.CounterCurrency);

        Assert.Throws<DomainException>(() =>
            FinancialTransaction.CreateTransfer(sourceId, sourceId, DateTime.UtcNow, eur, eur));
        Assert.Throws<DomainException>(() =>
            FinancialTransaction.CreateTransfer(
                sourceId, targetId, DateTime.UtcNow,
                MoneyAmount.Create(100m, "TRY", 1m),
                MoneyAmount.Create(99m, "TRY", 1m)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(37)]
    public void InvalidPosInstallmentCount_IsRejected(int installments)
    {
        Assert.Throws<DomainException>(() => FinancialTransaction.CreateCollection(
            Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, PaymentChannel.CreditCardPos,
            MoneyAmount.Create(100m, "TRY", 1m), pos: new PosMetadata(InstallmentCount: installments)));
    }

    [Fact]
    public void Reversal_MarksOriginalReversed_RaisesEvent_AndRejectsDoubleOrNestedReversal()
    {
        var tx = FinancialTransaction.CreateIncomeExpense(
            isIncome: false, Guid.NewGuid(), DateTime.UtcNow, PaymentChannel.Cash,
            MoneyAmount.Create(250m, "TRY", 1m), "GDR-1", "Kırtasiye");

        var reversal = tx.CreateReversal(DateTime.UtcNow, "Yanlış tutar");

        Assert.True(tx.IsReversed);
        Assert.Equal(reversal.Id, tx.ReversalTransactionId);
        Assert.Equal(FinancialTransactionType.Reversal, reversal.TransactionType);
        Assert.Equal(tx.Id, reversal.ReversalOfTransactionId);
        Assert.Contains(tx.DomainEvents, e => e is FinancialTransactionReversed);

        Assert.Throws<DomainException>(() => tx.CreateReversal(DateTime.UtcNow));
        Assert.Throws<DomainException>(() => reversal.CreateReversal(DateTime.UtcNow));
    }

    [Fact]
    public void AccountMovement_ComputesSignedAmountAndOppositeDirection()
    {
        var money = MoneyAmount.Create(450m, "USD", 35m);
        var movIn = AccountMovement.Create(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, AccountMovementDirection.In, money, 1450m);
        var movOut = AccountMovement.Create(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, AccountMovement.Opposite(movIn.Direction), money, 1000m);

        Assert.Equal(450m, movIn.SignedAmount);
        Assert.Equal(-450m, movOut.SignedAmount);
        Assert.Equal(1000m, movOut.BalanceAfter);
    }
}
