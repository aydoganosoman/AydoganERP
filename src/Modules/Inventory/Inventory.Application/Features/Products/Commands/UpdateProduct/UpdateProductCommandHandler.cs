using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Products.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;

namespace Inventory.Application.Features.Products.Commands.UpdateProduct;

public class UpdateProductCommandHandler(IInventoryDbContext db, ITaxCodeDirectory taxCodes)
    : ICommandHandler<UpdateProductCommand, ProductDto>
{
    public async Task<ProductDto> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product =
            await db.Products.Include(p => p.Units).Include(p => p.Barcodes).FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.Id);

        var problem = await taxCodes.FindProblemAsync([request.VatExemptionCode], [request.WithholdingCode], cancellationToken);
        Guard.Against(problem is not null, problem!);

        product.Update(request.ToData());
        product.ApplyUnitsAndBarcodes(request.Units, request.Barcodes, request.Barcode);
        product.SetActive(request.IsActive);

        await db.SaveChangesAsync(cancellationToken);
        return ProductDto.From(product);
    }
}
