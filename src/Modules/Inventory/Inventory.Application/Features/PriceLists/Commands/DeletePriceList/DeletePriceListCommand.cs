using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;

namespace Inventory.Application.Features.PriceLists.Commands.DeletePriceList;

public sealed record DeletePriceListCommand(Guid Id) : ICommand<bool>, IInventoryRequest;
