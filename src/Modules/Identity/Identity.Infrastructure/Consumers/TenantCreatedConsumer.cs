using System.Threading.Tasks;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts.Events;
using Identity.Domain.Entities;
using Identity.Infrastructure.Data;

namespace Identity.Infrastructure.Consumers;

public class TenantCreatedConsumer : IConsumer<TenantCreatedIntegrationEvent>
{
    private readonly IdentityDbContext _dbContext;

    public TenantCreatedConsumer(IdentityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task Consume(ConsumeContext<TenantCreatedIntegrationEvent> context)
    {
        var message = context.Message;

        // Check if tenant already exists locally in Identity context
        var exists = await _dbContext.Tenants.AnyAsync(t => t.Id == message.TenantId);
        if (!exists)
        {
            var tenant = new Tenant(
                message.TenantId,
                message.Name,
                message.Subdomain,
                message.CustomDomain,
                isActive: true
            );

            _dbContext.Tenants.Add(tenant);
            await _dbContext.SaveChangesAsync();
        }
    }
}
