using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using BuildingBlocks.Application.Messaging;

namespace Inventory.Application.Products;

public record CreateProductCommand(
    string Name,
    string Sku,
    decimal Price,
    int StockQuantity,
    string? Description = null,
    string? Barcode = null,
    string? Unit = null,
    ProductType ProductType = ProductType.Goods,
    Guid? CategoryId = null)
    : IRequest<ProductDto>, IInventoryRequest;

public class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.Sku).NotEmpty().MaximumLength(50);
        RuleFor(c => c.Price).GreaterThanOrEqualTo(0);
        RuleFor(c => c.StockQuantity).GreaterThanOrEqualTo(0);
        RuleFor(c => c.Unit).MaximumLength(20).When(c => c.Unit != null);
        RuleFor(c => c.Barcode).MaximumLength(100).When(c => c.Barcode != null);
    }
}

public class CreateProductHandler : IRequestHandler<CreateProductCommand, ProductDto>
{
    private readonly IInventoryDbContext _db;

    public CreateProductHandler(IInventoryDbContext db)
    {
        _db = db;
    }

    public async Task<ProductDto> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var product = new Product(
            Guid.NewGuid(), request.Name, request.Sku, request.Price, request.StockQuantity,
            request.Description, request.Barcode, request.Unit, request.ProductType, request.CategoryId);

        _db.Products.Add(product);
        await _db.SaveChangesAsync(cancellationToken);

        return ProductDto.From(product);
    }
}
