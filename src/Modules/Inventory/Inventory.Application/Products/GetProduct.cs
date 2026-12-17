using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Products;

public record GetProductByIdQuery(Guid Id) : IRequest<ProductDto>, IInventoryRequest;

public class GetProductByIdHandler(IInventoryDbContext db) : IRequestHandler<GetProductByIdQuery, ProductDto>
{
    public async Task<ProductDto> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı ürün bulunamadı.");

        return ProductDto.From(product);
    }
}
