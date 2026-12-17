using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Products;

public record UpdateProductCommand(
    Guid Id,
    string Name,
    decimal Price,
    string? Description,
    string? Barcode,
    string? Unit,
    ProductType ProductType,
    Guid? CategoryId,
    bool IsActive)
    : IRequest<ProductDto>, IInventoryRequest;

public class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.Price).GreaterThanOrEqualTo(0);
        RuleFor(c => c.Unit).MaximumLength(20).When(c => c.Unit != null);
        RuleFor(c => c.Barcode).MaximumLength(100).When(c => c.Barcode != null);
    }
}

public class UpdateProductHandler(IInventoryDbContext db) : IRequestHandler<UpdateProductCommand, ProductDto>
{
    public async Task<ProductDto> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await db.Products.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı ürün bulunamadı.");

        product.Update(request.Name, request.Price, request.Description, request.Barcode,
            request.Unit, request.ProductType, request.CategoryId);
        product.SetActive(request.IsActive);

        await db.SaveChangesAsync(cancellationToken);
        return ProductDto.From(product);
    }
}
