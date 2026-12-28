using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Brands.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Brands.Commands.CreateBrand;

public sealed class CreateBrandCommandHandler(IInventoryDbContext db)
    : ICommandHandler<CreateBrandCommand, BrandDto>
{
    public async Task<BrandDto> Handle(CreateBrandCommand request, CancellationToken cancellationToken)
    {
        var nameLower = request.Name.Trim().ToLowerInvariant();
        var nameExists = await db.Brands.AsNoTracking()
            .AnyAsync(b => b.Name.ToLower() == nameLower, cancellationToken);
        Guard.Against(nameExists, $"'{request.Name.Trim()}' adlı marka zaten mevcut.");

        var normalizedCode = Brand.NormalizeCode(request.Code);
        if (normalizedCode is not null)
        {
            var codeExists = await db.Brands.AsNoTracking()
                .AnyAsync(b => b.Code == normalizedCode, cancellationToken);
            Guard.Against(codeExists, $"'{normalizedCode}' kodlu marka zaten mevcut.");
        }

        var brand = Brand.Create(request.Name, normalizedCode, request.IsActive);
        db.Brands.Add(brand);
        await db.SaveChangesAsync(cancellationToken);
        return BrandDto.From(brand);
    }
}
