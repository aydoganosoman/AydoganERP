using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Application.Features.Transactions.Common;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.CommercialReceipts.Common;

/// <summary>
/// Shared helper that posts a draft commercial/retail receipt and settles any split payments (cash/POS/meal card)
/// inside the caller's DB transaction.
/// </summary>
public static class CommercialReceiptPoster
{
    public static async Task PostAsync(
        IFinanceDbContext db,
        CommercialReceipt receipt,
        IReadOnlyList<CommercialReceiptPaymentInput>? payments,
        DateTime postedAtUtc,
        CancellationToken cancellationToken,
        string? overrideReceiptNumber = null)
    {
        var paymentList = payments ?? [];
        var paymentTotal = MoneyAmount.Round2(paymentList.Sum(p => p.Amount));

        Guard.Against(
            receipt.CustomerId is null && paymentTotal != receipt.PayableTotal,
            $"Carisiz (perakende) fişte toplam ödeme tutarı ({paymentTotal}) fiş toplamına ({receipt.PayableTotal}) eşit olmalıdır.");

        Guard.Against(
            paymentTotal > receipt.PayableTotal,
            $"Toplam ödeme tutarı ({paymentTotal}) fiş toplamını ({receipt.PayableTotal}) aşamaz.");

        var manualNumber = !string.IsNullOrWhiteSpace(overrideReceiptNumber)
            ? overrideReceiptNumber.Trim().ToUpperInvariant()
            : (!string.IsNullOrWhiteSpace(receipt.ReceiptNumber) ? receipt.ReceiptNumber.Trim().ToUpperInvariant() : null);

        string receiptNumber;
        if (manualNumber is not null)
        {
            var duplicate = await db.CommercialReceipts.AsNoTracking()
                .AnyAsync(r => r.Id != receipt.Id && r.ReceiptNumber == manualNumber, cancellationToken);
            Guard.Against(duplicate, $"'{manualNumber}' numaralı fiş zaten mevcut.");
            receiptNumber = manualNumber;
        }
        else
        {
            var year = TurkeyTime.FromUtc(receipt.ReceiptDate).Year;
            var prefix = CommercialReceiptPrefixes.For(receipt.ReceiptType, receipt.Channel);
            receiptNumber = await db.NextReceiptNumberAsync(prefix, year, cancellationToken);
        }

        receipt.Post(receiptNumber, postedAtUtc);
        await CustomerLedgerPoster.PostCommercialReceiptPostedAsync(db, receipt, cancellationToken);

        if (paymentList.Count > 0)
        {
            await ApplyPaymentsAsync(db, receipt, paymentList, postedAtUtc, cancellationToken);
        }
    }

    public static async Task ApplyPaymentsAsync(
        IFinanceDbContext db,
        CommercialReceipt receipt,
        IReadOnlyList<CommercialReceiptPaymentInput> payments,
        DateTime paidAtUtc,
        CancellationToken cancellationToken)
    {
        Guard.Against(receipt.Status != CommercialReceiptStatus.Posted, "Yalnızca onaylanmış fişe ödeme eklenebilir.");
        Guard.Against(payments.Count == 0, "En az bir ödeme satırı girilmelidir.");

        var requestedTotal = MoneyAmount.Round2(payments.Sum(p => p.Amount));
        Guard.Against(
            requestedTotal > receipt.RemainingAmount,
            $"Toplam ödeme tutarı ({requestedTotal}) fişin kalan tutarını ({receipt.RemainingAmount}) aşamaz.");

        var description = $"{receipt.ReceiptNumber} fiş ödemesi";
        var isMoneyIn = receipt.IsMoneyIn;

        foreach (var input in payments)
        {
            var money = MoneyAmount.Create(input.Amount, receipt.Currency, receipt.ExchangeRate);
            var pos = input.ToPosMetadata();

            FinancialTransaction tx;
            if (receipt.CustomerId is { } customerId)
            {
                if (isMoneyIn)
                {
                    tx = FinancialTransaction.CreateCollection(
                        input.AccountId,
                        customerId,
                        paidAtUtc,
                        input.PaymentChannel,
                        money,
                        receipt.ReceiptNumber,
                        description,
                        pos);
                    tx.BranchId = receipt.BranchId;
                    await TransactionPostingService.PostCollectionAsync(db, tx, money, cancellationToken, isOfficial: false);
                }
                else
                {
                    tx = FinancialTransaction.CreatePayment(
                        input.AccountId,
                        customerId,
                        paidAtUtc,
                        input.PaymentChannel,
                        money,
                        receipt.ReceiptNumber,
                        description,
                        pos);
                    tx.BranchId = receipt.BranchId;
                    await TransactionPostingService.PostPaymentAsync(db, tx, money, cancellationToken, isOfficial: false);
                }
            }
            else
            {
                tx = FinancialTransaction.CreateIncomeExpense(
                    isIncome: isMoneyIn,
                    input.AccountId,
                    paidAtUtc,
                    input.PaymentChannel,
                    money,
                    receipt.ReceiptNumber,
                    description,
                    pos);
                tx.BranchId = receipt.BranchId;
                await TransactionPostingService.PostIncomeExpenseAsync(db, tx, isMoneyIn, money, cancellationToken);
            }

            var payment = CommercialReceiptPayment.Create(
                receipt.Id,
                tx.Id,
                input.AccountId,
                input.PaymentChannel,
                money,
                paidAtUtc,
                input.TenderedAmount,
                pos);
            receipt.RecordPayment(payment);
        }
    }
}
