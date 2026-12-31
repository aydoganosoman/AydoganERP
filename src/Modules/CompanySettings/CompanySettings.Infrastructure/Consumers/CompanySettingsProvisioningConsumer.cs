using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Inbox;
using CompanySettings.Domain.Entities;
using CompanySettings.Infrastructure.Data;
using CompanySettings.Infrastructure.Services;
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
                var existingVatCodes = await db.VatRates
                    .Select(v => v.Code)
                    .ToListAsync(ct);
                var existingVatSet = new HashSet<string>(existingVatCodes, StringComparer.OrdinalIgnoreCase);
                var hasDefault = await db.VatRates.AnyAsync(v => v.IsDefault, ct);
                foreach (var rate in CompanyVatRate.CreateDefaults())
                {
                    if (existingVatSet.Contains(rate.Code))
                    {
                        continue;
                    }

                    if (rate.IsDefault && hasDefault)
                    {
                        rate.UnsetDefault();
                    }

                    if (rate.IsDefault)
                    {
                        hasDefault = true;
                    }

                    db.VatRates.Add(rate);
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

                await ReportTemplateSeeder.SeedMissingAsync(db, DateTime.UtcNow, ct);
            },
            cancellationToken);
    }
}
