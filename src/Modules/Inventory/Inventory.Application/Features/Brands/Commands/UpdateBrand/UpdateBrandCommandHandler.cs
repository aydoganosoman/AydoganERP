using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Brands.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Brands.Commands.UpdateBrand;

public sealed class UpdateBrandCommandHandler(IInventoryDbContext db)
    : ICommandHandler<UpdateBrandCommand, BrandDto>
{
    public async Task<BrandDto> Handle(UpdateBrandCommand request, CancellationToken cancellationToken)
    {
        var brand = await db.Brands.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Brand), request.Id);

        var nameLower = request.Name.Trim().ToLowerInvariant();
        var nameExists = await db.Brands.AsNoTracking()
            .AnyAsync(b => b.Id != brand.Id && b.Name.ToLower() == nameLower, cancellationToken);
        Guard.Against(nameExists, $"'{request.Name.Trim()}' adlı marka zaten mevcut.");

        var normalizedCode = Brand.NormalizeCode(request.Code);
        if (normalizedCode is not null)
        {
            var codeExists = await db.Brands.AsNoTracking()
                .AnyAsync(b => b.Id != brand.Id && b.Code == normalizedCode, cancellationToken);
            Guard.Against(codeExists, $"'{normalizedCode}' kodlu marka zaten mevcut.");
        }

        brand.Update(request.Name, normalizedCode, request.IsActive);
        await db.SaveChangesAsync(cancellationToken);
        return BrandDto.From(brand);
    }
}
