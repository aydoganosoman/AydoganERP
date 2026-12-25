using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Application.Features.Currencies.Dtos;

namespace SystemReference.Application.Features.Currencies.Queries.ListCurrencies;

public class ListCurrenciesQueryHandler : IQueryHandler<ListCurrenciesQuery, IReadOnlyList<CurrencyDto>>
{
    private readonly ISystemReferenceDbContext _db;

    public ListCurrenciesQueryHandler(ISystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CurrencyDto>> Handle(ListCurrenciesQuery request, CancellationToken cancellationToken) =>
        await _db.Currencies
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .Select(c => new CurrencyDto(c.Code, c.Name, c.Symbol))
            .ToListAsync(cancellationToken);
}
