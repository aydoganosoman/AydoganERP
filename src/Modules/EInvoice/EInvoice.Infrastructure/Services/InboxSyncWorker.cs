using BuildingBlocks.Domain.Interfaces;
using EInvoice.Application.Features.InvoiceInbox.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TenantManagement.Contracts;

namespace EInvoice.Infrastructure.Services;

/// <summary>
/// Reads every company's e-invoice inbox in turn. The companies come from the master database, which holds the
/// integrator accounts and has no RLS; each company's inbox is then read in its own scope, under its own company,
/// and only when its sync is due. The sync's lease lets several API instances run this side by side.
/// </summary>
public class InboxSyncWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly InboxSyncOptions _options;
    private readonly ILogger<InboxSyncWorker> _logger;

    public InboxSyncWorker(IServiceScopeFactory scopeFactory, IOptions<InboxSyncOptions> options, ILogger<InboxSyncWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                foreach (var (tenantId, companyId) in await ListCompaniesAsync(stoppingToken))
                {
                    await SyncAsync(tenantId, companyId, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "E-invoice inbox sync round failed");
            }

            await Task.Delay(_options.IdleDelay, stoppingToken).ContinueWith(_ => { }, CancellationToken.None);
        }
    }

    private async Task<IReadOnlyList<(Guid TenantId, Guid CompanyId)>> ListCompaniesAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IEInvoiceCredentialStore>().ListActiveCompaniesAsync(cancellationToken);
    }

    private async Task SyncAsync(Guid tenantId, Guid companyId, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            tenant.SetTenant(tenantId);
            tenant.SetCompany(companyId);
            tenant.SetAllBranchesScope();

            await scope.ServiceProvider.GetRequiredService<InboxService>().SyncAsync(force: false, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // The sync records its own failures; this is for those it could not record.
            _logger.LogError(exception, "Reading the e-invoice inbox of company {CompanyId} failed", companyId);
        }
    }
}
