using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.VatRates.Dtos;

namespace CompanySettings.Application.Features.VatRates.Commands.SyncDefaultVatRates;

public sealed class SyncDefaultVatRatesCommandHandler(ICompanyVatRateBroadcaster broadcaster)
    : ICommandHandler<SyncDefaultVatRatesCommand, VatRateBroadcastResultDto>
{
    public Task<VatRateBroadcastResultDto> Handle(SyncDefaultVatRatesCommand request, CancellationToken cancellationToken) =>
        broadcaster.SyncDefaultsToAllCompaniesAsync(request.TenantId, cancellationToken);
}
