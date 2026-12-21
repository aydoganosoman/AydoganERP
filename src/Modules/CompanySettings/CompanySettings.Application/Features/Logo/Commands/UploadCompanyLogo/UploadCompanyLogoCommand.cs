using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.Logo.Dtos;

namespace CompanySettings.Application.Features.Logo.Commands.UploadCompanyLogo;

public sealed record UploadCompanyLogoCommand(
    Stream Content,
    string FileName,
    string ContentType,
    long Length) : ICommand<CompanyLogoDto>, ICompanySettingsRequest;
