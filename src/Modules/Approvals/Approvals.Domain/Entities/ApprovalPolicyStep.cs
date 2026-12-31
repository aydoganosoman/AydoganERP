using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Approvals.Domain.Entities;

public class ApprovalPolicyStep : ICompanyEntity
{
    public const int NameMaxLength = 100;
    public const int ApproverRoleNameMaxLength = 100;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid PolicyId { get; private set; }
    public int StepOrder { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? ApproverRoleName { get; private set; }
    public Guid? ApproverUserId { get; private set; }
    public bool RequireAll { get; private set; }

    private ApprovalPolicyStep() { }

    internal static ApprovalPolicyStep Create(
        Guid tenantId,
        Guid companyId,
        Guid policyId,
        int stepOrder,
        ApprovalPolicyStepSpec spec)
    {
        Guard.Against(stepOrder < 1, "Onay adımı sırası en az 1 olmalıdır.");
        var name = spec.Name?.Trim() ?? string.Empty;
        Guard.Against(string.IsNullOrWhiteSpace(name), "Onay adımı adı zorunludur.");
        Guard.Against(name.Length > NameMaxLength, $"Onay adımı adı en fazla {NameMaxLength} karakter olabilir.");

        var roleName = string.IsNullOrWhiteSpace(spec.ApproverRoleName) ? null : spec.ApproverRoleName.Trim();
        Guard.Against(
            roleName is not null && roleName.Length > ApproverRoleNameMaxLength,
            $"Onaylayıcı rol adı en fazla {ApproverRoleNameMaxLength} karakter olabilir.");

        return new ApprovalPolicyStep
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CompanyId = companyId,
            PolicyId = policyId,
            StepOrder = stepOrder,
            Name = name,
            ApproverRoleName = roleName,
            ApproverUserId = spec.ApproverUserId,
            RequireAll = spec.RequireAll
        };
    }
}
