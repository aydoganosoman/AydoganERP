using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.PriceLists.Dtos;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.PriceLists.Commands.UpdatePriceList;

public sealed record UpdatePriceListCommand(
    Guid Id,
    string Code,
    string Name,
    PriceDirection Direction = PriceDirection.Sales,
    string Currency = CurrencyCodes.Default,
    bool PriceIncludesVat = false,
    bool IsDefault = false,
    bool IsActive = true,
    int SortOrder = 0) : ICommand<PriceListDto>, IInventoryRequest;
