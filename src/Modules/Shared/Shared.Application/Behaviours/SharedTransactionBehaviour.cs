using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Domain.Interfaces;
using Shared.Application.Abstractions;

namespace Shared.Application.Behaviours;

public class SharedTransactionBehaviour<TRequest, TResponse>(
    ISharedDbContext db,
    ITenantContext tenantContext)
    : TenantTransactionBehaviour<TRequest, TResponse>(db.Database, tenantContext)
    where TRequest : ISharedRequest;
