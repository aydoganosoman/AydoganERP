using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Infrastructure.Inbox;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TenantManagement.Contracts.Events;
using TenantManagement.Infrastructure.Data;

namespace TenantManagement.Infrastructure.Consumers;

/// <summary>
/// Materializes the MinIO folder hierarchy for a newly created tenant and its default company.
/// Guarded by the inbox and idempotent on MinIO.
/// </summary>
public sealed class TenantStorageProvisioningConsumer : IConsumer<TenantCreatedIntegrationEvent>
{
    private readonly MasterDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<TenantStorageProvisioningConsumer> _logger;

    public TenantStorageProvisioningConsumer(
        MasterDbContext db,
        IFileStorageService storage,
        ILogger<TenantStorageProvisioningConsumer> logger)
    {
        _db = db;
        _storage = storage;
        _logger = logger;
    }

    public Task Consume(ConsumeContext<TenantCreatedIntegrationEvent> context)
    {
        var message = context.Message;

        return _db.TryExecuteInboxAsync(
            context.MessageId,
            nameof(TenantStorageProvisioningConsumer),
            async ct =>
            {
                var companyId = message.DefaultCompanyId;
                if (companyId is null || companyId == Guid.Empty)
                {
                    companyId = await _db.Companies.AsNoTracking()
                        .Where(c => c.TenantId == message.TenantId)
                        .OrderByDescending(c => c.IsDefault)
                        .Select(c => (Guid?)c.Id)
                        .FirstOrDefaultAsync(ct);
                }

                if (companyId is null || companyId == Guid.Empty)
                {
                    _logger.LogWarning(
                        "Skipped MinIO folder provisioning for tenant '{TenantId}': no company found.",
                        message.TenantId);
                    return;
                }

                await _storage.EnsureCompanyFoldersAsync(message.TenantId, companyId.Value, ct);
            },
            context.CancellationToken);
    }
}
