using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Accounts.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Accounts.Queries.ListAccounts;

public sealed record ListAccountsQuery(
    FinancialAccountType? AccountType = null,
    string? Currency = null,
    bool? IsActive = null,
    string? Q = null,
    Guid? BranchId = null
) : IQuery<IReadOnlyList<FinancialAccountDto>>, IFinanceRequest;
