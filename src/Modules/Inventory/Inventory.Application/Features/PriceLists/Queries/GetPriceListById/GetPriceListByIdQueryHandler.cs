using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.PriceLists.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.PriceLists.Queries.GetPriceListById;

public sealed class GetPriceListByIdQueryHandler(IInventoryDbContext db)
    : IQueryHandler<GetPriceListByIdQuery, PriceListDto>
{
    public async Task<PriceListDto> Handle(GetPriceListByIdQuery request, CancellationToken cancellationToken)
    {
        var list = await db.PriceLists.AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(PriceList), request.Id);
        return PriceListDto.From(list);
    }
}
