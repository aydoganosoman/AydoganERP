using CompanySettings.Application.Features.VatRates.Dtos;

namespace CompanySettings.Application.Abstractions;

public interface ICompanyVatRateBroadcaster
{
    Task<VatRateBroadcastResultDto> SyncDefaultsToAllCompaniesAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default);

    Task<VatRateBroadcastResultDto> BroadcastVatRateAsync(
        BroadcastVatRateRequest request,
        CancellationToken cancellationToken = default);
}
