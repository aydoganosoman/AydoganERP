using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Despatches.Dtos;

namespace Finance.Application.Features.Despatches.Queries.GetDespatchById;

public record GetDespatchByIdQuery(Guid Id) : IQuery<DespatchDto>, IFinanceRequest;
