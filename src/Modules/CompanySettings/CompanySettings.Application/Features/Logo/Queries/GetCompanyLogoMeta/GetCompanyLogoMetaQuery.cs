using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.Logo.Dtos;

namespace CompanySettings.Application.Features.Logo.Queries.GetCompanyLogoMeta;

public sealed record GetCompanyLogoMetaQuery : IQuery<CompanyLogoDto>, ICompanySettingsRequest;
