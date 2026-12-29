using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Features.VatRates.Dtos;

namespace CompanySettings.Application.Features.VatRates.Commands.BroadcastVatRate;

public sealed record BroadcastVatRateCommand(
    string Code,
    string Name,
    decimal Rate,
    int? OkcDepartmentNo = null,
    bool IsDefault = false,
    bool IsActive = true,
    int SortOrder = 0,
    bool OverwriteExisting = false,
    Guid? TenantId = null) : ICommand<VatRateBroadcastResultDto>, IPlatformRequest;
