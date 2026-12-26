using BuildingBlocks.Application.Common.Export;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.CustomerLedger.Common;

namespace Finance.Application.Features.CustomerLedger.Queries.ExportCustomerStatement;

public sealed record ExportCustomerStatementQuery(
    Guid CustomerId,
    string Currency = CurrencyCodes.Default,
    DateOnly? From = null,
    DateOnly? To = null,
    LedgerDocumentScope Scope = LedgerDocumentScope.All
) : IQuery<ExportFile>, IFinanceRequest;
