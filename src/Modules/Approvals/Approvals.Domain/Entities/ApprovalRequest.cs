using Approvals.Contracts.Enums;
using Approvals.Domain.Enums;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Approvals.Domain.Entities;

public class ApprovalRequest : IBranchEntity
{
    public const int DocumentNumberMaxLength = 64;
    public const int DocumentSummaryMaxLength = 300;
    public const int RejectionReasonMaxLength = 500;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? PolicyId { get; private set; }
    public ApprovalDocumentType DocumentType { get; private set; }
    public Guid DocumentId { get; private set; }
    public string DocumentNumber { get; private set; } = string.Empty;
    public string DocumentSummary { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public Guid RequestedByUserId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public ApprovalRequestStatus Status { get; private set; }
    public int CurrentStepOrder { get; private set; }
    public int TotalSteps { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public Guid? CompletedByUserId { get; private set; }
    public string? RejectionReason { get; private set; }
    public List<ApprovalDecision> Decisions { get; private set; } = [];

    private ApprovalRequest() { }

    public static ApprovalRequest Create(
        Guid id,
        Guid tenantId,
        Guid companyId,
        Guid branchId,
        Guid? policyId,
        ApprovalDocumentType documentType,
        Guid documentId,
        string documentNumber,
        string documentSummary,
        decimal amount,
        string currency,
        Guid requestedByUserId,
        int totalSteps,
        DateTime nowUtc)
    {
        Guard.Against(!Enum.IsDefined(documentType), "Geçersiz onay belge türü.");
        Guard.Against(documentId == Guid.Empty, "Belge kimliği zorunludur.");
        Guard.Against(requestedByUserId == Guid.Empty, "Talebi oluşturan kullanıcı kimliği zorunludur.");
        Guard.Against(totalSteps < 1, "Toplam onay adımı sayısı en az 1 olmalıdır.");
        Guard.Against(amount < 0, "Belge tutarı negatif olamaz.");

        var number = documentNumber?.Trim() ?? string.Empty;
        Guard.Against(string.IsNullOrWhiteSpace(number), "Belge numarası zorunludur.");
        Guard.Against(number.Length > DocumentNumberMaxLength, $"Belge numarası en fazla {DocumentNumberMaxLength} karakter olabilir.");

        var summary = documentSummary?.Trim() ?? string.Empty;
        Guard.Against(summary.Length > DocumentSummaryMaxLength, $"Belge özeti en fazla {DocumentSummaryMaxLength} karakter olabilir.");

        var normalizedCurrency = CurrencyCodes.Normalize(currency);

        var request = new ApprovalRequest
        {
            Id = id == Guid.Empty ? Guid.NewGuid() : id,
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = branchId,
            PolicyId = policyId,
            DocumentType = documentType,
            DocumentId = documentId,
            DocumentNumber = number,
            DocumentSummary = summary,
            Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            Currency = normalizedCurrency,
            RequestedByUserId = requestedByUserId,
            RequestedAtUtc = nowUtc,
            Status = ApprovalRequestStatus.Pending,
            CurrentStepOrder = 1,
            TotalSteps = totalSteps
        };

        request.Decisions.Add(
            ApprovalDecision.Create(
                tenantId,
                companyId,
                branchId,
                request.Id,
                stepOrder: 1,
                ApprovalActionType.Submitted,
                requestedByUserId,
                comment: null,
                createdAtUtc: nowUtc));

        return request;
    }

    /// <summary>
    /// Records approval for the current step. Returns <c>true</c> when the final step is approved and the request is completed.
    /// </summary>
    public bool ApproveStep(Guid actorUserId, string? comment, DateTime nowUtc)
    {
        Guard.Against(Status != ApprovalRequestStatus.Pending, "Yalnızca bekleyen onay talepleri onaylanabilir.");
        Guard.Against(actorUserId == Guid.Empty, "Onaylayan kullanıcı kimliği zorunludur.");

        Decisions.Add(
            ApprovalDecision.Create(
                TenantId,
                CompanyId,
                BranchId,
                Id,
                CurrentStepOrder,
                ApprovalActionType.Approved,
                actorUserId,
                comment,
                nowUtc));

        if (CurrentStepOrder < TotalSteps)
        {
            CurrentStepOrder++;
            return false;
        }

        Status = ApprovalRequestStatus.Approved;
        CompletedAtUtc = nowUtc;
        CompletedByUserId = actorUserId;
        return true;
    }

    public void Reject(Guid actorUserId, string reason, DateTime nowUtc)
    {
        Guard.Against(Status != ApprovalRequestStatus.Pending, "Yalnızca bekleyen onay talepleri reddedilebilir.");
        Guard.Against(actorUserId == Guid.Empty, "Reddeden kullanıcı kimliği zorunludur.");
        var trimmedReason = reason?.Trim() ?? string.Empty;
        Guard.Against(string.IsNullOrWhiteSpace(trimmedReason), "Red gerekçesi zorunludur.");
        Guard.Against(trimmedReason.Length > RejectionReasonMaxLength, $"Red gerekçesi en fazla {RejectionReasonMaxLength} karakter olabilir.");

        Decisions.Add(
            ApprovalDecision.Create(
                TenantId,
                CompanyId,
                BranchId,
                Id,
                CurrentStepOrder,
                ApprovalActionType.Rejected,
                actorUserId,
                trimmedReason,
                nowUtc));

        Status = ApprovalRequestStatus.Rejected;
        RejectionReason = trimmedReason;
        CompletedAtUtc = nowUtc;
        CompletedByUserId = actorUserId;
    }

    public void Cancel(Guid actorUserId, string? reason, DateTime nowUtc)
    {
        Guard.Against(Status != ApprovalRequestStatus.Pending, "Yalnızca bekleyen onay talepleri iptal edilebilir.");
        Guard.Against(actorUserId == Guid.Empty, "İptal eden kullanıcı kimliği zorunludur.");
        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        Guard.Against(
            trimmedReason is not null && trimmedReason.Length > RejectionReasonMaxLength,
            $"İptal gerekçesi en fazla {RejectionReasonMaxLength} karakter olabilir.");

        Decisions.Add(
            ApprovalDecision.Create(
                TenantId,
                CompanyId,
                BranchId,
                Id,
                CurrentStepOrder,
                ApprovalActionType.Cancelled,
                actorUserId,
                trimmedReason,
                nowUtc));

        Status = ApprovalRequestStatus.Cancelled;
        RejectionReason = trimmedReason;
        CompletedAtUtc = nowUtc;
        CompletedByUserId = actorUserId;
    }
}
