using System.Threading.Tasks;
using BuildingBlocks.Infrastructure.Inbox;
using Identity.Domain.Entities;
using Identity.Infrastructure.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Identity.Infrastructure.Services;
using TenantManagement.Contracts.Events;

namespace Identity.Infrastructure.Consumers;

/// <summary>
/// Provisions the Identity side of a new tenant. Events can be delivered more than once,
/// so both the inbox and the state checks guard against duplicate execution.
/// </summary>
public class TenantCreatedConsumer : IConsumer<TenantCreatedIntegrationEvent>
{
    private readonly IdentityDbContext _db;

    public TenantCreatedConsumer(IdentityDbContext db)
    {
        _db = db;
    }

    public Task Consume(ConsumeContext<TenantCreatedIntegrationEvent> context)
    {
        var message = context.Message;

        return _db.TryExecuteInboxAsync(
            context.MessageId,
            nameof(TenantCreatedConsumer),
            async ct =>
            {
                var adminRole = await TenantAdminRole.EnsureAsync(_db, message.TenantId, ct);

                if (message.OwnerUserId is { } ownerId)
                {
                    if (!await _db.TenantUsers.AnyAsync(tu => tu.TenantId == message.TenantId && tu.UserId == ownerId, ct))
                    {
                        _db.TenantUsers.Add(new TenantUser(message.TenantId, ownerId, "Active"));
                    }

                    if (!await _db.UserRoles.AnyAsync(ur => ur.TenantId == message.TenantId && ur.UserId == ownerId && ur.RoleId == adminRole.Id && ur.CompanyId == null, ct))
                    {
                        _db.UserRoles.Add(new UserRole(ownerId, adminRole.Id, message.TenantId));
                    }
                }
            },
            context.CancellationToken);
    }
}
