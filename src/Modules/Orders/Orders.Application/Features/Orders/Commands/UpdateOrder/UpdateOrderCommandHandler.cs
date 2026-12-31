using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;
using Orders.Domain.Entities;

namespace Orders.Application.Features.Orders.Commands.UpdateOrder;

public sealed class UpdateOrderCommandHandler(IOrdersDbContext db)
    : ICommandHandler<UpdateOrderCommand, OrderDetailDto>
{
    public async Task<OrderDetailDto> Handle(UpdateOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.Id);

        order.Update(
            request.OrderDate,
            request.ExpectedDeliveryDate,
            request.CustomerId,
            request.ProspectName,
            request.ProspectTaxNumber,
            request.ProspectPhone,
            request.ProspectEmail,
            request.ProspectAddress,
            request.Currency,
            request.ExchangeRate,
            request.WarehouseId,
            request.ReserveStockOnApproval,
            request.ExternalOrderId,
            request.ExternalOrderNumber,
            request.IntegrationConnectionId,
            request.CargoCompany,
            request.CargoTrackingNumber,
            request.ShippingAddress,
            request.Notes,
            OrderMapping.ToSpecs(request.Lines),
            DateTime.UtcNow);

        await db.SaveChangesAsync(cancellationToken);

        return OrderMapping.ToDetailDto(order, []);
    }
}
