using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Infrastructure.Inbox;
using MassTransit;
using TenantManagement.Contracts.Events;
using TenantManagement.Infrastructure.Data;

namespace TenantManagement.Infrastructure.Consumers;

/// <summary>
/// Materializes the MinIO folder hierarchy when an additional company is created under an existing tenant.
/// </summary>
public sealed class CompanyStorageProvisioningConsumer : IConsumer<CompanyCreatedIntegrationEvent>
{
    private readonly MasterDbContext _db;
    private readonly IFileStorageService _storage;

    public CompanyStorageProvisioningConsumer(MasterDbContext db, IFileStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    public Task Consume(ConsumeContext<CompanyCreatedIntegrationEvent> context) =>
        _db.TryExecuteInboxAsync(
            context.MessageId,
            nameof(CompanyStorageProvisioningConsumer),
            ct => _storage.EnsureCompanyFoldersAsync(
                context.Message.TenantId,
                context.Message.CompanyId,
                ct),
            context.CancellationToken);
}
