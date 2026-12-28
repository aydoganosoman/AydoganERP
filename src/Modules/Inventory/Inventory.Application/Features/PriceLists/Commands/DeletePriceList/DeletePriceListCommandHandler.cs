using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.PriceLists.Commands.DeletePriceList;

public sealed class DeletePriceListCommandHandler(IInventoryDbContext db)
    : ICommandHandler<DeletePriceListCommand, bool>
{
    public async Task<bool> Handle(DeletePriceListCommand request, CancellationToken cancellationToken)
    {
        var list = await db.PriceLists.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(PriceList), request.Id);

        var prices = await db.ProductPrices
            .Where(p => p.PriceListId == list.Id)
            .ToListAsync(cancellationToken);

        foreach (var price in prices)
        {
            price.DetachPriceList();
        }

        db.PriceLists.Remove(list);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
