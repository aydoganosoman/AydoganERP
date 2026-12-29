using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.VatRates.Dtos;

namespace CompanySettings.Application.Features.VatRates.Commands.BroadcastVatRate;

public sealed class BroadcastVatRateCommandHandler(ICompanyVatRateBroadcaster broadcaster)
    : ICommandHandler<BroadcastVatRateCommand, VatRateBroadcastResultDto>
{
    public Task<VatRateBroadcastResultDto> Handle(BroadcastVatRateCommand request, CancellationToken cancellationToken) =>
        broadcaster.BroadcastVatRateAsync(
            new BroadcastVatRateRequest(
                request.Code,
                request.Name,
                request.Rate,
                request.OkcDepartmentNo,
                request.IsDefault,
                request.IsActive,
                request.SortOrder,
                request.OverwriteExisting,
                request.TenantId),
            cancellationToken);
}
