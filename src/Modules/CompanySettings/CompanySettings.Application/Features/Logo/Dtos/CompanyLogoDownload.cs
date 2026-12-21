using BuildingBlocks.Application.Common.Storage;

namespace CompanySettings.Application.Features.Logo.Dtos;

public sealed record CompanyLogoDownload(string FileName, FileDownloadResult? File);
