using System.Text.Json;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Inbox;
using Customers.Domain.Entities;
using Customers.Infrastructure.Data;
using Finance.Contracts.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Customers.Infrastructure.Consumers;

public sealed class CustomerBalanceSnapshotConsumer(
    CustomerDbContext db,
    ITenantContext tenant) : IConsumer<CustomerBalanceChangedIntegrationEvent>
{
    public Task Consume(ConsumeContext<CustomerBalanceChangedIntegrationEvent> context)
    {
        var msg = context.Message;
        tenant.SetTenant(msg.TenantId);
        tenant.SetCompany(msg.CompanyId);

        var json = JsonSerializer.Serialize(msg.CurrencyBalances);

        return db.TryExecuteInboxAsync(
            context.MessageId,
            nameof(CustomerBalanceSnapshotConsumer),
            async ct =>
            {
                var snapshot = await db.BalanceSnapshots
                    .FirstOrDefaultAsync(s => s.CustomerId == msg.CustomerId, ct);

                if (snapshot is null)
                {
                    db.BalanceSnapshots.Add(CustomerBalanceSnapshot.Create(
                        msg.CustomerId,
                        msg.DebitTotal,
                        msg.CreditTotal,
                        msg.Balance,
                        json,
                        msg.Version,
                        msg.UpdatedAtUtc));
                }
                else
                {
                    snapshot.Apply(
                        msg.DebitTotal,
                        msg.CreditTotal,
                        msg.Balance,
                        json,
                        msg.Version,
                        msg.UpdatedAtUtc);
                }
            },
            context.CancellationToken);
    }
}
