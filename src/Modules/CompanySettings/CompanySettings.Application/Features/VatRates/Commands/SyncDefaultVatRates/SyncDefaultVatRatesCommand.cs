using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Features.VatRates.Dtos;

namespace CompanySettings.Application.Features.VatRates.Commands.SyncDefaultVatRates;

public sealed record SyncDefaultVatRatesCommand(Guid? TenantId = null) : ICommand<VatRateBroadcastResultDto>, IPlatformRequest;
