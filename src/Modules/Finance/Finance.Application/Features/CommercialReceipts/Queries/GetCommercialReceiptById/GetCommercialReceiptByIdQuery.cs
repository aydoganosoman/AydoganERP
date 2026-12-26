using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CommercialReceipts.Dtos;

namespace Finance.Application.Features.CommercialReceipts.Queries.GetCommercialReceiptById;

public sealed record GetCommercialReceiptByIdQuery(Guid Id) : IQuery<CommercialReceiptDto>, IFinanceRequest;
