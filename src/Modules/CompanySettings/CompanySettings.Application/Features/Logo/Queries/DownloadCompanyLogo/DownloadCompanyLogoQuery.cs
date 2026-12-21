using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.Logo.Dtos;

namespace CompanySettings.Application.Features.Logo.Queries.DownloadCompanyLogo;

public sealed record DownloadCompanyLogoQuery : IQuery<CompanyLogoDownload?>, ICompanySettingsRequest;
