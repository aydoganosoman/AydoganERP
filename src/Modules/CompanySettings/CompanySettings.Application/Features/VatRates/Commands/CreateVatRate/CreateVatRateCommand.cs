using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.VatRates.Dtos;

namespace CompanySettings.Application.Features.VatRates.Commands.CreateVatRate;

public sealed record CreateVatRateCommand(
    string Code,
    string Name,
    decimal Rate,
    int? OkcDepartmentNo = null,
    bool IsDefault = false,
    bool IsActive = true,
    int SortOrder = 0) : ICommand<CompanyVatRateDto>, ICompanySettingsRequest;
