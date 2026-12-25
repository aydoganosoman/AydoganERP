using BuildingBlocks.Domain.Common;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using SystemReference.Domain.Entities;
using SystemReference.Infrastructure.Data.Seed;
using Finance.Domain.Enums;
using SystemReference.Domain.Enums;

namespace AydoganERP.Tests;

public class FinanceCoreDomainTests
{
    [Fact]
    public void MoneyAmount_NormalizesCurrencyRoundsAmountsAndComputesTryAmount()
    {
        var local = MoneyAmount.Create(125.456m, " try ", 1m);
        Assert.Equal("TRY", local.Currency);
        Assert.Equal(125.46m, local.Amount);
        Assert.Equal(1m, local.ExchangeRate);
        Assert.Equal(125.46m, local.TryAmount);

        var foreign = MoneyAmount.Create(100m, "usd", 35.1234567m);
        Assert.Equal("USD", foreign.Currency);
        Assert.Equal(35.123457m, foreign.ExchangeRate);
        Assert.Equal(3512.35m, foreign.TryAmount);
    }

    [Theory]
    [InlineData(0, "TRY", 1)]
    [InlineData(-5, "TRY", 1)]
    [InlineData(10, "TRY", 1.5)]
    [InlineData(10, "USD", 0)]
    [InlineData(10, "TR1", 1)]
    public void MoneyAmount_RejectsInvalidInputs(decimal amount, string currency, decimal rate)
    {
        Assert.Throws<DomainException>(() => MoneyAmount.Create(amount, currency, rate));
    }

    [Fact]
    public void FinancialAccount_CreatesValidatesPosFieldsAndAppliesBalanceDelta()
    {
        var settlementId = Guid.NewGuid();
        var account = FinancialAccount.Create(
            "Garanti POS 1",
            FinancialAccountType.Pos,
            "try",
            openingBalance: 1000.005m,
            code: " pos-01 ",
            bankCode: "0062",
            acquirerId: "000062",
            terminalSlotIndex: 1,
            settlementAccountId: settlementId,
            commissionRate: 1.895m,
            settlementDays: 1);

        Assert.Equal("TRY", account.Currency);
        Assert.Equal("POS-01", account.Code);
        Assert.Equal(1000.01m, account.OpeningBalance);
        Assert.Equal(1000.01m, account.CurrentBalance);
        Assert.Equal(1.90m, account.CommissionRate);
        Assert.Equal(settlementId, account.SettlementAccountId);

        account.ApplyBalanceDelta(250.50m);
        Assert.Equal(1250.51m, account.CurrentBalance);

        account.ApplyBalanceDelta(-50.51m);
        Assert.Equal(1200.00m, account.CurrentBalance);

        Assert.Throws<DomainException>(() =>
            account.Update("Garanti POS 1", settlementAccountId: account.Id));
        Assert.Throws<DomainException>(() =>
            account.Update("Garanti POS 1", commissionRate: 101m));
        Assert.Throws<DomainException>(() =>
            account.Update("Garanti POS 1", settlementDays: 400));
        Assert.Throws<DomainException>(() =>
            account.Update("Garanti POS 1", terminalSlotIndex: 0));
    }

    [Fact]
    public void CustomerLedgerAndBalance_HandleInvoiceDirectionsAndReversal()
    {
        var customerId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        Assert.Equal(LedgerDirection.Debit, CustomerLedgerEntry.DirectionForInvoice(InvoiceType.Outgoing));
        Assert.Equal(LedgerDirection.Credit, CustomerLedgerEntry.DirectionForInvoice(InvoiceType.Incoming));
        Assert.Equal(LedgerDirection.Credit, CustomerLedgerEntry.Opposite(LedgerDirection.Debit));

        var saleMoney = MoneyAmount.Create(1200m, "EUR", 38m);
        var saleEntry = CustomerLedgerEntry.Create(
            customerId, now, CustomerLedgerEntry.DirectionForInvoice(InvoiceType.Outgoing),
            saleMoney, LedgerSourceType.Invoice, Guid.NewGuid(), "FAT2026000001", "Satış");

        var balance = CustomerBalance.Create(customerId, "EUR", now);
        balance.Apply(saleEntry.Direction, saleEntry.Amount, now);
        Assert.Equal(1200m, balance.DebitTotal);
        Assert.Equal(0m, balance.CreditTotal);
        Assert.Equal(1200m, balance.Balance);

        // Cancellation appends opposite entry restoring balance to 0.
        var reversal = CustomerLedgerEntry.Create(
            customerId, now, CustomerLedgerEntry.Opposite(saleEntry.Direction),
            saleMoney, LedgerSourceType.InvoiceCancellation, saleEntry.SourceId, saleEntry.DocumentNumber, "İptal", saleEntry.Id);
        balance.Apply(reversal.Direction, reversal.Amount, now);
        Assert.Equal(1200m, balance.DebitTotal);
        Assert.Equal(1200m, balance.CreditTotal);
        Assert.Equal(0m, balance.Balance);
    }

    [Fact]
    public void BankSeed_ContainsUniqueTurkishBanksAndMealCards()
    {
        var banks = BankSeed.All().ToList();

        Assert.Equal(banks.Count, banks.Select(b => b.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(15, banks.Count(b => b.Kind == BankKind.Bank));
        Assert.Equal(5, banks.Count(b => b.Kind == BankKind.MealCard));
        Assert.Contains(banks, b => b.Code == "0062" && b.AcquirerId == "000062" && b.CardNetwork == "Bonus");
        Assert.Contains(banks, b => b.Code == "0064" && b.AcquirerId == "000064" && b.CardNetwork == "Maximum");
        Assert.Contains(banks, b => b.Code == "MULTINET" && b.Kind == BankKind.MealCard);
    }
}
