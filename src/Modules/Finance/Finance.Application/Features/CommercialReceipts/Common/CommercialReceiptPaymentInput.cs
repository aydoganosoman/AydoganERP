using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CommercialReceipts.Common;

public sealed record CommercialReceiptPaymentInput(
    Guid AccountId,
    PaymentChannel PaymentChannel,
    decimal Amount,
    decimal? TenderedAmount = null,
    string? AcquirerId = null,
    int? InstallmentCount = null,
    string? ApprovalCode = null,
    string? ExternalReference = null)
{
    public PosMetadata? ToPosMetadata() =>
        string.IsNullOrWhiteSpace(AcquirerId)
        && InstallmentCount is null
        && string.IsNullOrWhiteSpace(ApprovalCode)
        && string.IsNullOrWhiteSpace(ExternalReference)
            ? null
            : new PosMetadata(AcquirerId, InstallmentCount, ApprovalCode, ExternalReference);
}
