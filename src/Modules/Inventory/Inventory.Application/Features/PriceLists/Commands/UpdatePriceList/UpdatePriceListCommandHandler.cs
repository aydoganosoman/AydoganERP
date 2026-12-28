using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.PriceLists.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.PriceLists.Commands.UpdatePriceList;

public sealed class UpdatePriceListCommandHandler(IInventoryDbContext db)
    : ICommandHandler<UpdatePriceListCommand, PriceListDto>
{
    public async Task<PriceListDto> Handle(UpdatePriceListCommand request, CancellationToken cancellationToken)
    {
        var list = await db.PriceLists.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(PriceList), request.Id);

        var code = PriceList.NormalizeCode(request.Code);
        var exists = await db.PriceLists.AsNoTracking()
            .AnyAsync(p => p.Id != list.Id && p.Code == code, cancellationToken);
        Guard.Against(exists, $"'{code}' kodlu fiyat listesi zaten mevcut.");

        var currency = CurrencyCodes.Normalize(request.Currency);
        if (request.IsDefault)
        {
            Guard.Against(!request.IsActive, "Pasif fiyat listesi varsayılan yapılamaz.");
            var currentDefaults = await db.PriceLists
                .Where(p => p.Id != list.Id && p.IsDefault && p.Direction == request.Direction && p.Currency == currency)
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

        list.Update(
            code,
            request.Name,
            request.Direction,
            currency,
            request.PriceIncludesVat,
            request.IsDefault,
            request.IsActive,
            request.SortOrder);

        await db.SaveChangesAsync(cancellationToken);
        return PriceListDto.From(list);
    }
}
