using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.CodeCounters.Dtos;

namespace CompanySettings.Application.Features.CodeCounters.Commands.UpsertCodeCounters;

public sealed record UpsertCodeCountersCommand(IReadOnlyList<UpsertCodeCounterItem> Counters)
    : ICommand<IReadOnlyList<CodeCounterDto>>, ICompanySettingsRequest;
