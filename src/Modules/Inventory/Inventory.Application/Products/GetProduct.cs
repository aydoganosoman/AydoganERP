using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Products;

public record GetProductByIdQuery(Guid Id) : IRequest<ProductDto>, IInventoryRequest;

public class GetProductByIdHandler(IInventoryDbContext db) : IRequestHandler<GetProductByIdQuery, ProductDto>
{
    public async Task<ProductDto> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        var product =
            await db.Products.AsNoTracking().Include(p => p.Units).Include(p => p.Barcodes).FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.Id);

        return ProductDto.From(product);
    }
}
