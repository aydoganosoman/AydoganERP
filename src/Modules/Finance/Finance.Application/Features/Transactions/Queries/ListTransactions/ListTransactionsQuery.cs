using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transactions.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Transactions.Queries.ListTransactions;

public sealed record ListTransactionsQuery(
    FinancialTransactionType? TransactionType = null,
    Guid? AccountId = null,
    Guid? CustomerId = null,
    string? Currency = null,
    DateOnly? From = null,
    DateOnly? To = null,
    bool IncludeReversed = false,
    string? Q = null,
    int Page = 1,
    int PageSize = 20,
    Guid? BranchId = null
) : IQuery<PagedResult<FinancialTransactionDto>>, IFinanceRequest;
