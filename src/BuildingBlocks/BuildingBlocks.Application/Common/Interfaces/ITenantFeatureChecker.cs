namespace BuildingBlocks.Application.Common.Interfaces;

/// <summary>Checks whether a licensed feature/module is enabled for a tenant.</summary>
public interface ITenantFeatureChecker
{
    Task<bool> IsFeatureEnabledAsync(Guid tenantId, string featureKey, CancellationToken cancellationToken = default);
}
