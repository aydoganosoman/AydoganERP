using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.ProductImages.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.ProductImages.Commands.SetPrimaryProductImage;

public sealed class SetPrimaryProductImageCommandHandler : ICommandHandler<SetPrimaryProductImageCommand, ProductImageDto>
{
    private readonly IInventoryDbContext _db;

    public SetPrimaryProductImageCommandHandler(IInventoryDbContext db) => _db = db;

    public async Task<ProductImageDto> Handle(SetPrimaryProductImageCommand request, CancellationToken cancellationToken)
    {
        var images = await _db.ProductImages
            .Where(i => i.ProductId == request.ProductId)
            .ToListAsync(cancellationToken);

        var target = images.FirstOrDefault(i => i.Id == request.ImageId)
            ?? throw new NotFoundException(nameof(ProductImage), request.ImageId);

        foreach (var img in images)
        {
            img.SetPrimary(img.Id == target.Id);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return ProductImageDto.From(target);
    }
}
