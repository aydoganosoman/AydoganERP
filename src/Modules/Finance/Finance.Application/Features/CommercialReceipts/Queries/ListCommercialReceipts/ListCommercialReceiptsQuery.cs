using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CommercialReceipts.Common;
using Finance.Application.Features.CommercialReceipts.Dtos;

namespace Finance.Application.Features.CommercialReceipts.Queries.ListCommercialReceipts;

public sealed record ListCommercialReceiptsQuery(CommercialReceiptListFilter Filter, int Page = 1, int PageSize = 20)
    : IQuery<PagedResult<CommercialReceiptSummaryDto>>, IFinanceRequest;
