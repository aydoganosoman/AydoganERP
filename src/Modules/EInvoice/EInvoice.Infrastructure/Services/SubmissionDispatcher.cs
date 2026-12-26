using BuildingBlocks.Domain.Interfaces;
using EInvoice.Application.Features.Submissions.Services;
using EInvoice.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EInvoice.Infrastructure.Services;

public class SubmissionDispatcherOptions
{
    public bool Enabled { get; set; } = true;
    public TimeSpan IdleDelay { get; set; } = TimeSpan.FromSeconds(5);
    public int BatchSize { get; set; } = 20;

    /// <summary>How long a worker holds a submission; one that crashed is picked up again after it.</summary>
    public TimeSpan Lease { get; set; } = TimeSpan.FromMinutes(5);
}

/// <summary>
/// Sends queued e-documents and follows their status, for every company. Due submissions are claimed through
/// a database function that only returns their ids, so this worker never reads company data outside RLS:
/// each one is processed in its own scope under its own company. SKIP LOCKED and the lease let several
/// API instances share the work.
/// </summary>
public class SubmissionDispatcher : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SubmissionDispatcherOptions _options;
    private readonly ILogger<SubmissionDispatcher> _logger;

    public SubmissionDispatcher(IServiceScopeFactory scopeFactory, IOptions<SubmissionDispatcherOptions> options,
        ILogger<SubmissionDispatcher> logger)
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
            var claimed = 0;
            try
            {
                foreach (var item in await ClaimAsync(stoppingToken))
                {
                    claimed++;
                    await ProcessAsync(item, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "E-document dispatch batch failed");
            }

            if (claimed == 0)
            {
                await Task.Delay(_options.IdleDelay, stoppingToken).ContinueWith(_ => { }, CancellationToken.None);
            }
        }
    }

    private async Task<List<ClaimedSubmission>> ClaimAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EInvoiceDbContext>();
        return await db.Database
            .SqlQueryRaw<ClaimedSubmission>(
                $"SELECT \"Id\", \"TenantId\", \"CompanyId\" FROM {EInvoiceDbContext.Schema}.claim_due_submissions({{0}}, {{1}})",
                _options.BatchSize, (int)_options.Lease.TotalSeconds)
            .ToListAsync(cancellationToken);
    }

    private async Task ProcessAsync(ClaimedSubmission item, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            tenant.SetTenant(item.TenantId);
            tenant.SetCompany(item.CompanyId);
            tenant.SetAllBranchesScope();

            await scope.ServiceProvider.GetRequiredService<SubmissionProcessor>().ProcessAsync(item.Id, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // The lease runs out and the submission is tried again.
            _logger.LogError(exception, "Processing e-document submission {SubmissionId} failed", item.Id);
        }
    }

    private sealed class ClaimedSubmission
    {
        public Guid Id { get; set; }
        public Guid TenantId { get; set; }
        public Guid CompanyId { get; set; }
    }
}
