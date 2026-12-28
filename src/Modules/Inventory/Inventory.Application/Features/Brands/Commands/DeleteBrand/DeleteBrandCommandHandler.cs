using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Brands.Commands.DeleteBrand;

public sealed class DeleteBrandCommandHandler(IInventoryDbContext db)
    : ICommandHandler<DeleteBrandCommand, bool>
{
    public async Task<bool> Handle(DeleteBrandCommand request, CancellationToken cancellationToken)
    {
        var brand = await db.Brands.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Brand), request.Id);

        var products = await db.Products
            .Where(p => p.BrandId == brand.Id)
            .ToListAsync(cancellationToken);

        foreach (var product in products)
        {
            product.ClearBrandId();
        }

        db.Brands.Remove(brand);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
