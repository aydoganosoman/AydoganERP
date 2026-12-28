using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using BuildingBlocks.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TenantManagement.Contracts;
using TenantManagement.Contracts.Events;
using TenantManagement.Domain.Entities;
using TenantManagement.Infrastructure.Data;

namespace TenantManagement.Infrastructure.Services;

public class TenantProvisioningService : ITenantProvisioningService
{
    private readonly MasterDbContext _db;

    public TenantProvisioningService(MasterDbContext db)
    {
        _db = db;
    }

    public async Task<bool> IsSubdomainAvailableAsync(string subdomain, CancellationToken cancellationToken = default)
    {
        var normalized = subdomain.Trim().ToLowerInvariant();
        return !await _db.Tenants.AnyAsync(t => t.Subdomain == normalized, cancellationToken);
    }

    public async Task<Guid?> CreateTenantAsync(NewTenant request, DbTransaction? sharedTransaction = null,
        CancellationToken cancellationToken = default)
    {
        string? previousConnectionString = null;
        if (sharedTransaction != null)
        {
            previousConnectionString = _db.Database.GetConnectionString();
            _db.Database.SetDbConnection(sharedTransaction.Connection);
            await _db.Database.UseTransactionAsync(sharedTransaction, cancellationToken);
        }

        var tenant = new Tenant(Guid.NewGuid(), request.Name, request.Subdomain.Trim(), request.CustomDomain, request.Plan);
        var defaultCompany = new Company(Guid.NewGuid(), tenant.Id, tenant.Name, isDefault: true);
        var defaultBranch = Branch.CreateDefault(Guid.NewGuid(), tenant.Id, defaultCompany.Id);

        _db.Tenants.Add(tenant);
        _db.Companies.Add(defaultCompany);
        _db.Branches.Add(defaultBranch);
        _db.OutboxMessages.Add(OutboxMessage.Create(new TenantCreatedIntegrationEvent(
            tenant.Id, tenant.Name, tenant.Subdomain, tenant.CustomDomain, request.OwnerUserId, defaultCompany.Id)));
        _db.OutboxMessages.Add(OutboxMessage.Create(new BranchCreatedIntegrationEvent(
            defaultBranch.TenantId,
            defaultBranch.CompanyId,
            defaultBranch.Id,
            defaultBranch.Code,
            defaultBranch.Name,
            defaultBranch.IsDefault,
            defaultBranch.IsActive,
            defaultBranch.Version,
            defaultBranch.UpdatedAt)));

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return tenant.Id;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            _db.ChangeTracker.Clear();
            return null;
        }
        finally
        {
            if (sharedTransaction != null)
            {
                await _db.Database.UseTransactionAsync(null, CancellationToken.None);
                _db.Database.SetDbConnection(null);
                if (!string.IsNullOrWhiteSpace(previousConnectionString))
                {
                    _db.Database.SetConnectionString(previousConnectionString);
                }
            }
        }
    }
}
