using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.VatRates.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.VatRates.Queries.ListVatRates;

public sealed class ListVatRatesQueryHandler(ICompanySettingsDbContext db)
    : IQueryHandler<ListVatRatesQuery, IReadOnlyList<CompanyVatRateDto>>
{
    public async Task<IReadOnlyList<CompanyVatRateDto>> Handle(
        ListVatRatesQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.VatRates.AsNoTracking();
        if (request.IsActive.HasValue)
        {
            query = query.Where(v => v.IsActive == request.IsActive.Value);
        }

        var rows = await query
            .OrderBy(v => v.SortOrder)
            .ThenBy(v => v.Rate)
            .ThenBy(v => v.Code)
            .ToListAsync(cancellationToken);

        return rows.Select(CompanyVatRateDto.From).ToList();
    }
}
