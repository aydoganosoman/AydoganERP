using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;

namespace CompanySettings.Application.Features.VatRates.Commands.DeleteVatRate;

public sealed record DeleteVatRateCommand(Guid Id) : ICommand<bool>, ICompanySettingsRequest;
