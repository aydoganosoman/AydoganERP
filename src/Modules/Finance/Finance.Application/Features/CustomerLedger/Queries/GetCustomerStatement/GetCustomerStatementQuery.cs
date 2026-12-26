using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Application.Features.CustomerLedger.Dtos;

namespace Finance.Application.Features.CustomerLedger.Queries.GetCustomerStatement;

public sealed record GetCustomerStatementQuery(
    Guid CustomerId,
    string Currency = CurrencyCodes.Default,
    DateOnly? From = null,
    DateOnly? To = null,
    LedgerDocumentScope Scope = LedgerDocumentScope.All
) : IQuery<CustomerStatementDto>, IFinanceRequest;
