using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CommercialReceipts.Dtos;

public sealed record CommercialReceiptPaymentDto(
    Guid Id,
    Guid TransactionId,
    Guid AccountId,
    PaymentChannel PaymentChannel,
    decimal Amount,
    decimal? TenderedAmount,
    decimal ChangeAmount,
    string Currency,
    decimal ExchangeRate,
    DateTime PaidAtUtc,
    string? AcquirerId,
    int? InstallmentCount,
    string? ApprovalCode,
    string? ExternalReference)
{
    public static CommercialReceiptPaymentDto From(CommercialReceiptPayment p) => new(
        p.Id,
        p.TransactionId,
        p.AccountId,
        p.PaymentChannel,
        p.Amount,
        p.TenderedAmount,
        p.ChangeAmount,
        p.Currency,
        p.ExchangeRate,
        p.PaidAtUtc,
        p.AcquirerId,
        p.InstallmentCount,
        p.ApprovalCode,
        p.ExternalReference);
}
