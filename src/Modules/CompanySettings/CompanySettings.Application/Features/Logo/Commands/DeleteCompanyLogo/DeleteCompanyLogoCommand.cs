using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;

namespace CompanySettings.Application.Features.Logo.Commands.DeleteCompanyLogo;

public sealed record DeleteCompanyLogoCommand : ICommand<bool>, ICompanySettingsRequest;
