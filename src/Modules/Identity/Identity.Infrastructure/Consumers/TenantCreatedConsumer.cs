using System.Linq;
using System.Threading.Tasks;
using Identity.Domain.Entities;
using Identity.Infrastructure.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Identity.Infrastructure.Services;
using TenantManagement.Contracts.Events;

namespace Identity.Infrastructure.Consumers;

/// <summary>
/// Provisions the Identity side of a new tenant. Events can be delivered more than once,
/// so every step checks whether it already happened.
/// </summary>
public class TenantCreatedConsumer : IConsumer<TenantCreatedIntegrationEvent>
{
    private readonly IdentityDbContext _db;

    public TenantCreatedConsumer(IdentityDbContext db)
    {
        _db = db;
    }

    public async Task Consume(ConsumeContext<TenantCreatedIntegrationEvent> context)
    {
        var message = context.Message;
        var cancellationToken = context.CancellationToken;

        var adminRole = await TenantAdminRole.EnsureAsync(_db, message.TenantId, cancellationToken);

        if (message.OwnerUserId is { } ownerId)
        {
            if (!await _db.TenantUsers.AnyAsync(tu => tu.TenantId == message.TenantId && tu.UserId == ownerId, cancellationToken))
            {
                _db.TenantUsers.Add(new TenantUser(message.TenantId, ownerId, "Active"));
            }

            if (!await _db.UserRoles.AnyAsync(ur => ur.TenantId == message.TenantId && ur.UserId == ownerId && ur.RoleId == adminRole.Id && ur.CompanyId == null, cancellationToken))
            {
                _db.UserRoles.Add(new UserRole(ownerId, adminRole.Id, message.TenantId));
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
