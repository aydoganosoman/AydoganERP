using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.Defaults.Dtos;

namespace CompanySettings.Application.Features.Defaults.Queries.GetCompanyDefaults;

/// <summary>The defaults of the company in the caller's token; the standard ones until the company saves its own.</summary>
public record GetCompanyDefaultsQuery : IQuery<CompanyDefaultsDto>, ICompanySettingsRequest;
