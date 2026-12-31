using Approvals.Domain.Enums;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Approvals.Domain.Entities;

public class ApprovalDecision : IBranchEntity
{
    public const int CommentMaxLength = 500;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid RequestId { get; private set; }
    public int StepOrder { get; private set; }
    public ApprovalActionType Action { get; private set; }
    public Guid ActorUserId { get; private set; }
    public string? Comment { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private ApprovalDecision() { }

    internal static ApprovalDecision Create(
        Guid tenantId,
        Guid companyId,
        Guid branchId,
        Guid requestId,
        int stepOrder,
        ApprovalActionType action,
        Guid actorUserId,
        string? comment,
        DateTime createdAtUtc)
    {
        var trimmedComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        Guard.Against(
            trimmedComment is not null && trimmedComment.Length > CommentMaxLength,
            $"Karar açıklaması en fazla {CommentMaxLength} karakter olabilir.");

        return new ApprovalDecision
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = branchId,
            RequestId = requestId,
            StepOrder = stepOrder,
            Action = action,
            ActorUserId = actorUserId,
            Comment = trimmedComment,
            CreatedAtUtc = createdAtUtc
        };
    }
}
