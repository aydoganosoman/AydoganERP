using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Shared.Application.Abstractions;

/// <summary>Marks a request that runs inside a tenant-scoped Shared transaction.</summary>
public interface ISharedRequest;

public class SharedTransactionBehaviour<TRequest, TResponse>(
    ISharedDbContext db,
    ITenantContext tenantContext)
    : TenantTransactionBehaviour<TRequest, TResponse>(db.Database, tenantContext)
    where TRequest : ISharedRequest;
