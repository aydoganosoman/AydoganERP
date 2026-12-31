using Approvals.Contracts.Enums;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Approvals.Domain.Entities;

public class ApprovalPolicy : ICompanyEntity
{
    public const int NameMaxLength = 150;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; private set; } = string.Empty;
    public ApprovalDocumentType DocumentType { get; private set; }
    public decimal? MinAmount { get; private set; }
    public decimal? MaxAmount { get; private set; }
    public string? Currency { get; private set; }
    public Guid? BranchId { get; private set; }
    public bool IsActive { get; private set; }
    public int Priority { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public List<ApprovalPolicyStep> Steps { get; private set; } = [];

    private ApprovalPolicy() { }

    public static ApprovalPolicy Create(
        Guid id,
        Guid tenantId,
        Guid companyId,
        string name,
        ApprovalDocumentType documentType,
        decimal? minAmount,
        decimal? maxAmount,
        string? currency,
        Guid? branchId,
        bool isActive,
        int priority,
        IEnumerable<ApprovalPolicyStepSpec> steps,
        DateTime nowUtc)
    {
        var policy = new ApprovalPolicy
        {
            Id = id == Guid.Empty ? Guid.NewGuid() : id,
            TenantId = tenantId,
            CompanyId = companyId,
            CreatedAtUtc = nowUtc
        };

        policy.ApplyMetadata(name, documentType, minAmount, maxAmount, currency, branchId, isActive, priority);
        policy.ReplaceSteps(steps);
        return policy;
    }

    public void Update(
        string name,
        ApprovalDocumentType documentType,
        decimal? minAmount,
        decimal? maxAmount,
        string? currency,
        Guid? branchId,
        bool isActive,
        int priority,
        IEnumerable<ApprovalPolicyStepSpec> steps,
        DateTime nowUtc)
    {
        ApplyMetadata(name, documentType, minAmount, maxAmount, currency, branchId, isActive, priority);
        ReplaceSteps(steps);
        UpdatedAtUtc = nowUtc;
    }

    public void ReplaceSteps(IEnumerable<ApprovalPolicyStepSpec> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        var list = steps.ToList();
        Guard.Against(list.Count == 0, "Onay politikasında en az bir adım tanımlanmalıdır.");

        Steps.Clear();
        for (var i = 0; i < list.Count; i++)
        {
            Steps.Add(ApprovalPolicyStep.Create(TenantId, CompanyId, Id, i + 1, list[i]));
        }
    }

    private void ApplyMetadata(
        string name,
        ApprovalDocumentType documentType,
        decimal? minAmount,
        decimal? maxAmount,
        string? currency,
        Guid? branchId,
        bool isActive,
        int priority)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        Guard.Against(string.IsNullOrWhiteSpace(trimmedName), "Onay politikası adı zorunludur.");
        Guard.Against(trimmedName.Length > NameMaxLength, $"Onay politikası adı en fazla {NameMaxLength} karakter olabilir.");
        Guard.Against(!Enum.IsDefined(documentType), "Geçersiz onay belge türü.");
        Guard.Against(minAmount.HasValue && minAmount.Value < 0, "Minimum tutar negatif olamaz.");
        Guard.Against(maxAmount.HasValue && maxAmount.Value < 0, "Maksimum tutar negatif olamaz.");
        Guard.Against(
            minAmount.HasValue && maxAmount.HasValue && minAmount.Value > maxAmount.Value,
            "Minimum tutar maksimum tutardan büyük olamaz.");

        Name = trimmedName;
        DocumentType = documentType;
        MinAmount = minAmount;
        MaxAmount = maxAmount;
        Currency = string.IsNullOrWhiteSpace(currency) ? null : CurrencyCodes.Normalize(currency);
        BranchId = branchId;
        IsActive = isActive;
        Priority = priority;
    }
}
