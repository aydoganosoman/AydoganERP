using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.Logo.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.Logo.Queries.GetCompanyLogoMeta;

public sealed class GetCompanyLogoMetaQueryHandler : IQueryHandler<GetCompanyLogoMetaQuery, CompanyLogoDto>
{
    private readonly ICompanySettingsDbContext _db;

    public GetCompanyLogoMetaQueryHandler(ICompanySettingsDbContext db) => _db = db;

    public async Task<CompanyLogoDto> Handle(GetCompanyLogoMetaQuery request, CancellationToken cancellationToken)
    {
        var defaults = await _db.CompanyDefaults.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        return defaults is not null && !string.IsNullOrWhiteSpace(defaults.LogoObjectKey)
            ? new CompanyLogoDto(true, defaults.LogoFileName, defaults.LogoContentType)
            : new CompanyLogoDto(false, null, null);
    }
}
