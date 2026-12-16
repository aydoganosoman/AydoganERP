using System.Linq;
using System.Threading.Tasks;
using Identity.Domain.Entities;
using Identity.Infrastructure.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts.Events;

namespace Identity.Infrastructure.Consumers;

/// <summary>
/// Provisions the Identity side of a new tenant. Events can be delivered more than once,
/// so every step checks whether it already happened.
/// </summary>
public class TenantCreatedConsumer : IConsumer<TenantCreatedIntegrationEvent>
{
    private const string TenantAdminRole = "TenantAdmin";

    private readonly IdentityDbContext _db;

    public TenantCreatedConsumer(IdentityDbContext db)
    {
        _db = db;
    }

    public async Task Consume(ConsumeContext<TenantCreatedIntegrationEvent> context)
    {
        var message = context.Message;
        var cancellationToken = context.CancellationToken;

        var adminRole = await _db.Roles
            .FirstOrDefaultAsync(r => r.Name == TenantAdminRole && r.TenantId == message.TenantId, cancellationToken);

        if (adminRole == null)
        {
            adminRole = new Role(System.Guid.NewGuid(), TenantAdminRole, message.TenantId);
            _db.Roles.Add(adminRole);

            var permissionCodes = await _db.Permissions.Select(p => p.Code).ToListAsync(cancellationToken);
            _db.RolePermissions.AddRange(permissionCodes.Select(code => new RolePermission(adminRole.Id, code)));
        }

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
