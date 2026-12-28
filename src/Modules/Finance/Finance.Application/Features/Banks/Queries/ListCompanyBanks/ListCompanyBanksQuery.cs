using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Banks.Dtos;

namespace Finance.Application.Features.Banks.Queries.ListCompanyBanks;

public sealed record ListCompanyBanksQuery(
    string? Q = null,
    bool? IsActive = null,
    string? SortBy = null,
    bool SortDesc = false) : IQuery<IReadOnlyList<CompanyBankDto>>, IFinanceRequest;
