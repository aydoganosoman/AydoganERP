using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace BuildingBlocks.Application.Common.Behaviours;

/// <summary>
/// Runs a module's company-scoped requests in one transaction. RLS reads the tenant from transaction-local
/// state, so handlers must not touch the database outside of this scope. Each module derives
/// from this class and constrains TRequest to its own marker interface.
/// </summary>
public abstract class TenantTransactionBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly DatabaseFacade _database;
    private readonly ITenantContext _tenantContext;

    protected TenantTransactionBehaviour(DatabaseFacade database, ITenantContext tenantContext)
    {
        _database = database;
        _tenantContext = tenantContext;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_tenantContext.TenantId.HasValue || !_tenantContext.CompanyId.HasValue)
        {
            throw new ForbiddenAccessException();
        }

        if (_database.CurrentTransaction != null)
        {
            return await next();
        }

        await using var transaction = await _database.BeginTransactionAsync(cancellationToken);
        var response = await next();
        await transaction.CommitAsync(cancellationToken);
        return response;
    }
}
