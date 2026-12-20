using BuildingBlocks.Application.Common.Storage;
using MassTransit;
using TenantManagement.Contracts.Events;

namespace TenantManagement.Infrastructure.Consumers;

/// <summary>
/// Materializes the MinIO folder hierarchy when an additional company is created under an existing tenant.
/// </summary>
public sealed class CompanyStorageProvisioningConsumer : IConsumer<CompanyCreatedIntegrationEvent>
{
    private readonly IFileStorageService _storage;

    public CompanyStorageProvisioningConsumer(IFileStorageService storage)
    {
        _storage = storage;
    }

    public Task Consume(ConsumeContext<CompanyCreatedIntegrationEvent> context) =>
        _storage.EnsureCompanyFoldersAsync(
            context.Message.TenantId,
            context.Message.CompanyId,
            context.CancellationToken);
}
