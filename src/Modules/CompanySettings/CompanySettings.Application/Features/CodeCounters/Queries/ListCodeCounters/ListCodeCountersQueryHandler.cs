using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.CodeCounters.Dtos;
using CompanySettings.Contracts.Enums;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.CodeCounters.Queries.ListCodeCounters;

public sealed class ListCodeCountersQueryHandler(ICompanySettingsDbContext db)
    : IQueryHandler<ListCodeCountersQuery, IReadOnlyList<CodeCounterDto>>
{
    public async Task<IReadOnlyList<CodeCounterDto>> Handle(
        ListCodeCountersQuery request,
        CancellationToken cancellationToken)
    {
        var existing = await db.CodeCounters
            .AsNoTracking()
            .ToDictionaryAsync(c => c.CounterType, cancellationToken);

        return Enum.GetValues<CodeCounterType>()
            .OrderBy(t => (int)t)
            .Select(t => existing.TryGetValue(t, out var counter)
                ? CodeCounterDto.From(counter)
                : CodeCounterDto.DefaultFor(t))
            .ToList();
    }
}
