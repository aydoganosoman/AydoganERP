using BuildingBlocks.Application.Common.Export;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;

namespace Finance.Application.Features.Transactions.Queries.ExportAccountStatement;

public sealed record ExportAccountStatementQuery(Guid AccountId, DateOnly? From = null, DateOnly? To = null)
    : IQuery<ExportFile>,
        IFinanceRequest;
