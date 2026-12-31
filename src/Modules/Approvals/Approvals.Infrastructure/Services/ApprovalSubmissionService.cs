using Approvals.Contracts;
using Approvals.Contracts.Enums;
using Approvals.Domain.Entities;
using Approvals.Domain.Enums;
using Approvals.Infrastructure.Data;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Approvals.Infrastructure.Services;

public sealed class ApprovalSubmissionService : IApprovalSubmissionService
{
    private readonly ApprovalsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public ApprovalSubmissionService(ApprovalsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<ApprovalSubmissionResult> SubmitAsync(SubmitApprovalInput input, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId ?? throw new ForbiddenAccessException();
        var companyId = _tenantContext.CompanyId ?? throw new ForbiddenAccessException();
        var branchId = input.BranchId ?? _tenantContext.BranchId;
        Guard.Against(!branchId.HasValue || branchId.Value == Guid.Empty, "Onay talebi için şube bilgisi zorunludur.");

        var normalizedCurrency = CurrencyCodes.Normalize(input.Currency);

        var ownTransaction = _db.Database.IsRelational() && _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(ct)
            : null;
        try
        {
            var hasPending = await _db.ApprovalRequests
                .AsNoTracking()
                .AnyAsync(
                    r => r.CompanyId == companyId
                        && r.DocumentType == input.DocumentType
                        && r.DocumentId == input.DocumentId
                        && r.Status == ApprovalRequestStatus.Pending,
                    ct);
            Guard.Against(hasPending, "Bu belge için zaten bekleyen bir onay talebi var.");

            var candidatePolicies = await _db.ApprovalPolicies
                .AsNoTracking()
                .Include(p => p.Steps)
                .Where(p => p.CompanyId == companyId && p.IsActive && p.DocumentType == input.DocumentType)
                .ToListAsync(ct);

            var matchingPolicy = candidatePolicies
                .Where(p => !p.MinAmount.HasValue || input.Amount >= p.MinAmount.Value)
                .Where(p => !p.MaxAmount.HasValue || input.Amount <= p.MaxAmount.Value)
                .Where(p => p.Currency is null || string.Equals(p.Currency, normalizedCurrency, StringComparison.OrdinalIgnoreCase))
                .Where(p => !p.BranchId.HasValue || p.BranchId.Value == branchId!.Value)
                .OrderByDescending(p => p.Priority)
                .ThenByDescending(p => p.BranchId.HasValue)
                .ThenByDescending(p => p.Currency is not null)
                .ThenByDescending(p => p.CreatedAtUtc)
                .FirstOrDefault();

            var totalSteps = matchingPolicy is { Steps.Count: > 0 } ? matchingPolicy.Steps.Count : 1;
            var request = ApprovalRequest.Create(
                Guid.NewGuid(),
                tenantId,
                companyId,
                branchId!.Value,
                matchingPolicy?.Id,
                input.DocumentType,
                input.DocumentId,
                input.DocumentNumber,
                input.DocumentSummary,
                input.Amount,
                normalizedCurrency,
                input.RequestedByUserId,
                totalSteps,
                DateTime.UtcNow);

            _db.ApprovalRequests.Add(request);
            await _db.SaveChangesAsync(ct);

            if (ownTransaction is not null)
            {
                await ownTransaction.CommitAsync(ct);
            }

            return new ApprovalSubmissionResult(request.Id, matchingPolicy?.Id, totalSteps);
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }

    public async Task CancelPendingAsync(
        ApprovalDocumentType documentType,
        Guid documentId,
        Guid actorUserId,
        string? reason = null,
        CancellationToken ct = default)
    {
        var companyId = _tenantContext.CompanyId ?? throw new ForbiddenAccessException();

        var ownTransaction = _db.Database.IsRelational() && _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(ct)
            : null;
        try
        {
            var pending = await _db.ApprovalRequests
                .Include(r => r.Decisions)
                .FirstOrDefaultAsync(
                    r => r.CompanyId == companyId
                        && r.DocumentType == documentType
                        && r.DocumentId == documentId
                        && r.Status == ApprovalRequestStatus.Pending,
                    ct);

            if (pending is not null)
            {
                pending.Cancel(actorUserId, reason, DateTime.UtcNow);
                await _db.SaveChangesAsync(ct);
            }

            if (ownTransaction is not null)
            {
                await ownTransaction.CommitAsync(ct);
            }
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }
}
