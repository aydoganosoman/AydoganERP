using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Application.Features.ExchangeRates.Dtos;

namespace SystemReference.Application.Features.ExchangeRates.Queries.ListExchangeRates;

public sealed class ListExchangeRatesQueryHandler : IQueryHandler<ListExchangeRatesQuery, IReadOnlyList<ExchangeRateDto>>
{
    private readonly ISystemReferenceDbContext _db;

    public ListExchangeRatesQueryHandler(ISystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ExchangeRateDto>> Handle(
        ListExchangeRatesQuery request,
        CancellationToken cancellationToken)
    {
        var baseQuery = _db.ExchangeRates.AsNoTracking();

        DateOnly? targetDate;
        if (request.Date is { } requestedDate)
        {
            targetDate = await baseQuery
                .Where(r => r.RateDate <= requestedDate)
                .MaxAsync(r => (DateOnly?)r.RateDate, cancellationToken);
        }
        else
        {
            targetDate = await baseQuery
                .MaxAsync(r => (DateOnly?)r.RateDate, cancellationToken);
        }

        if (targetDate is null)
        {
            return [];
        }

        var query = baseQuery.Where(r => r.RateDate == targetDate.Value);
        if (!string.IsNullOrWhiteSpace(request.CurrencyCode))
        {
            var code = request.CurrencyCode.Trim().ToUpperInvariant();
            query = query.Where(r => r.CurrencyCode == code);
        }

        var rows = await query
            .OrderBy(r => r.CurrencyCode)
            .ToListAsync(cancellationToken);

        return rows.Select(ExchangeRateDto.From).ToList();
    }
}
