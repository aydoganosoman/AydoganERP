using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.Defaults.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.Defaults.Queries.GetCompanyDefaults;

public class GetCompanyDefaultsQueryHandler : IQueryHandler<GetCompanyDefaultsQuery, CompanyDefaultsDto>
{
    private readonly ICompanySettingsDbContext _db;

    public GetCompanyDefaultsQueryHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<CompanyDefaultsDto> Handle(GetCompanyDefaultsQuery request, CancellationToken cancellationToken) =>
        CompanyDefaultsDto.From(
            await _db.CompanyDefaults.AsNoTracking().FirstOrDefaultAsync(cancellationToken) ?? CompanyDefaults.Standard()
        );
}
