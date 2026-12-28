using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.PriceLists.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.PriceLists.Commands.CreatePriceList;

public sealed class CreatePriceListCommandHandler(IInventoryDbContext db)
    : ICommandHandler<CreatePriceListCommand, PriceListDto>
{
    public async Task<PriceListDto> Handle(CreatePriceListCommand request, CancellationToken cancellationToken)
    {
        var code = PriceList.NormalizeCode(request.Code);
        var exists = await db.PriceLists.AsNoTracking().AnyAsync(p => p.Code == code, cancellationToken);
        Guard.Against(exists, $"'{code}' kodlu fiyat listesi zaten mevcut.");

        var currency = CurrencyCodes.Normalize(request.Currency);
        if (request.IsDefault)
        {
            var currentDefaults = await db.PriceLists
                .Where(p => p.IsDefault && p.Direction == request.Direction && p.Currency == currency)
                .ToListAsync(cancellationToken);
            foreach (var current in currentDefaults)
            {
                current.SetDefault(false);
            }

            if (currentDefaults.Count > 0)
            {
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        var list = PriceList.Create(
            code,
            request.Name,
            request.Direction,
            currency,
            request.PriceIncludesVat,
            request.IsDefault,
            request.IsActive,
            request.SortOrder);

        db.PriceLists.Add(list);
        await db.SaveChangesAsync(cancellationToken);
        return PriceListDto.From(list);
    }
}
