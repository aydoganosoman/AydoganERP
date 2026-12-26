using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Inbox;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts.Events;

namespace Inventory.Infrastructure.Consumers;

/// <summary>Maintains Inventory's eventual branch_snapshots read model from TenantManagement events.</summary>
public sealed class BranchSnapshotConsumer(ITenantContext tenant, InventoryDbContext db)
    : IConsumer<BranchCreatedIntegrationEvent>,
      IConsumer<BranchUpdatedIntegrationEvent>
{
    public Task Consume(ConsumeContext<BranchCreatedIntegrationEvent> context)
    {
        var m = context.Message;
        return UpsertAsync(context.MessageId, m.TenantId, m.CompanyId, m.BranchId, m.Code, m.Name, m.IsDefault, m.IsActive, m.Version, m.OccurredAtUtc, context.CancellationToken);
    }

    public Task Consume(ConsumeContext<BranchUpdatedIntegrationEvent> context)
    {
        var m = context.Message;
        return UpsertAsync(context.MessageId, m.TenantId, m.CompanyId, m.BranchId, m.Code, m.Name, m.IsDefault, m.IsActive, m.Version, m.OccurredAtUtc, context.CancellationToken);
    }

    private Task UpsertAsync(
        Guid? messageId,
        Guid tenantId,
        Guid companyId,
        Guid branchId,
        string code,
        string name,
        bool isDefault,
        bool isActive,
        long version,
        DateTime occurredAtUtc,
        CancellationToken ct)
    {
        tenant.SetTenant(tenantId);
        tenant.SetCompany(companyId);
        tenant.SetAllBranchesScope();

        return db.TryExecuteInboxAsync(
            messageId,
            nameof(BranchSnapshotConsumer),
            async innerCt =>
            {
                var existing = await db.BranchSnapshots.FirstOrDefaultAsync(b => b.Id == branchId, innerCt);
                if (existing is null)
                {
                    db.BranchSnapshots.Add(new BranchSnapshot(branchId, tenantId, companyId, code, name, isDefault, isActive, version, occurredAtUtc));
                }
                else
                {
                    existing.ApplyIfNewer(code, name, isDefault, isActive, version, occurredAtUtc);
                }

                await db.SaveChangesAsync(innerCt);
            },
            ct);
    }
}
