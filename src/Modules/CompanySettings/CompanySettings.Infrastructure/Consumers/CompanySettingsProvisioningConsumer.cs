using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Inbox;
using CompanySettings.Domain.Entities;
using CompanySettings.Infrastructure.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts.Events;

namespace CompanySettings.Infrastructure.Consumers;

public sealed class CompanySettingsProvisioningConsumer(
    CompanySettingsDbContext db,
    ITenantContext tenant)
    : IConsumer<TenantCreatedIntegrationEvent>,
      IConsumer<CompanyCreatedIntegrationEvent>
{
    public Task Consume(ConsumeContext<TenantCreatedIntegrationEvent> context)
    {
        var msg = context.Message;
        if (msg.DefaultCompanyId is not { } companyId)
        {
            return Task.CompletedTask;
        }

        return SeedDefaultsAsync(context.MessageId, msg.TenantId, companyId, context.CancellationToken);
    }

    public Task Consume(ConsumeContext<CompanyCreatedIntegrationEvent> context)
    {
        var msg = context.Message;
        return SeedDefaultsAsync(context.MessageId, msg.TenantId, msg.CompanyId, context.CancellationToken);
    }

    private async Task SeedDefaultsAsync(
        Guid? messageId,
        Guid tenantId,
        Guid companyId,
        CancellationToken cancellationToken)
    {
        tenant.SetTenant(tenantId);
        tenant.SetCompany(companyId);

        await db.TryExecuteInboxAsync(
            messageId,
            nameof(CompanySettingsProvisioningConsumer),
            async ct =>
            {
                if (!await db.VatRates.AnyAsync(ct))
                {
                    foreach (var rate in CompanyVatRate.CreateDefaults())
                    {
                        db.VatRates.Add(rate);
                    }
                }

                var existingCounters = await db.CodeCounters
                    .Select(c => c.CounterType)
                    .ToListAsync(ct);
                var existingSet = existingCounters.ToHashSet();
                foreach (var counter in CodeCounter.CreateDefaults())
                {
                    if (!existingSet.Contains(counter.CounterType))
                    {
                        db.CodeCounters.Add(counter);
                    }
                }
            },
            cancellationToken);
    }
}
