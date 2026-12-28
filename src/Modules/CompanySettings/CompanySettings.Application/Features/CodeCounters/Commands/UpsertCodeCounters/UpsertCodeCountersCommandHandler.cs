using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.CodeCounters.Dtos;
using CompanySettings.Contracts.Enums;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.CodeCounters.Commands.UpsertCodeCounters;

public sealed class UpsertCodeCountersCommandHandler(ICompanySettingsDbContext db)
    : ICommandHandler<UpsertCodeCountersCommand, IReadOnlyList<CodeCounterDto>>
{
    public async Task<IReadOnlyList<CodeCounterDto>> Handle(
        UpsertCodeCountersCommand request,
        CancellationToken cancellationToken)
    {
        var existing = await db.CodeCounters.ToDictionaryAsync(c => c.CounterType, cancellationToken);

        foreach (var item in request.Counters)
        {
            if (existing.TryGetValue(item.CounterType, out var counter))
            {
                counter.Update(item.Prefix, item.DigitLength, item.LastNumber, item.AutoGenerate);
            }
            else
            {
                var created = new CodeCounter(
                    Guid.NewGuid(),
                    item.CounterType,
                    item.Prefix,
                    item.DigitLength,
                    item.LastNumber,
                    item.AutoGenerate);
                db.CodeCounters.Add(created);
                existing[item.CounterType] = created;
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        return Enum.GetValues<CodeCounterType>()
            .OrderBy(t => (int)t)
            .Select(t => existing.TryGetValue(t, out var counter)
                ? CodeCounterDto.From(counter)
                : CodeCounterDto.DefaultFor(t))
            .ToList();
    }
}
