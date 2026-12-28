using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.CodeCounters.Dtos;

namespace CompanySettings.Application.Features.CodeCounters.Queries.ListCodeCounters;

public sealed record ListCodeCountersQuery()
    : IQuery<IReadOnlyList<CodeCounterDto>>, ICompanySettingsRequest;
