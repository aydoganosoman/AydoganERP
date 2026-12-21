namespace CompanySettings.Application.Features.Logo.Dtos;

public sealed record CompanyLogoDto(bool HasLogo, string? FileName, string? ContentType);
