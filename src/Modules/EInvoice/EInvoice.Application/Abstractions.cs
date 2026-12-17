using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Domain.Interfaces;
using EInvoice.Abstractions;
using EInvoice.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace EInvoice.Application;

public interface IEInvoiceDbContext
{
    DbSet<EInvoiceSubmission> Submissions { get; }
    DbSet<IncomingInvoice> IncomingInvoices { get; }
    DbSet<InboxSync> InboxSyncs { get; }
    DbSet<IncomingDespatch> IncomingDespatches { get; }
    DbSet<DespatchAnswerRecord> DespatchAnswers { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Marks requests that run in one company-scoped transaction.</summary>
public interface IEInvoiceRequest;

public class EInvoiceTransactionBehaviour<TRequest, TResponse> : TenantTransactionBehaviour<TRequest, TResponse>
    where TRequest : notnull, IEInvoiceRequest
{
    public EInvoiceTransactionBehaviour(IEInvoiceDbContext db, ITenantContext tenantContext)
        : base(db.Database, tenantContext)
    {
    }
}

/// <summary>The integrators this installation can talk to, by provider key.</summary>
public class IntegratorRegistry
{
    private readonly Dictionary<string, IEInvoiceIntegrator> _integrators;

    public IntegratorRegistry(IEnumerable<IEInvoiceIntegrator> integrators) =>
        _integrators = integrators.ToDictionary(i => i.ProviderKey, StringComparer.OrdinalIgnoreCase);

    public IEInvoiceIntegrator? Find(string providerKey) => _integrators.GetValueOrDefault(providerKey);
}
