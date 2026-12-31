using System.Data.Common;
using Approvals.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Approvals.Application.Abstractions;

public interface IApprovalsDbContext
{
    DbSet<ApprovalPolicy> ApprovalPolicies { get; }
    DbSet<ApprovalPolicyStep> ApprovalPolicySteps { get; }
    DbSet<ApprovalRequest> ApprovalRequests { get; }
    DbSet<ApprovalDecision> ApprovalDecisions { get; }
    DatabaseFacade Database { get; }
    DbTransaction? CurrentDbTransaction { get; }

    void AddOutboxEvent(object integrationEvent);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
