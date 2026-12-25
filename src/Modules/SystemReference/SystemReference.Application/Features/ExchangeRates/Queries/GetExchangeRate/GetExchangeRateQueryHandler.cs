using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Application.Features.ExchangeRates.Dtos;
using SystemReference.Domain.Entities;

namespace SystemReference.Application.Features.ExchangeRates.Queries.GetExchangeRate;

public sealed class GetExchangeRateQueryHandler : IQueryHandler<GetExchangeRateQuery, ExchangeRateDto?>
{
    private readonly ISystemReferenceDbContext _db;

    public GetExchangeRateQueryHandler(ISystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<ExchangeRateDto?> Handle(GetExchangeRateQuery request, CancellationToken cancellationToken)
    {
        var code = CurrencyCodes.Normalize(request.CurrencyCode);
        var asOf = request.AsOf ?? DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));

        if (CurrencyCodes.IsLocal(code))
        {
            return new ExchangeRateDto(
                asOf,
                code,
                1,
                1m,
                1m,
                1m,
                1m,
                1m,
                1m,
                1m,
                1m,
                ExchangeRate.DefaultSource,
                DateTime.UtcNow);
        }

        var rate = await _db.ExchangeRates
            .AsNoTracking()
            .Where(r => r.CurrencyCode == code && r.RateDate <= asOf)
            .OrderByDescending(r => r.RateDate)
            .ThenByDescending(r => r.FetchedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        return rate is null ? null : ExchangeRateDto.From(rate);
    }
}
