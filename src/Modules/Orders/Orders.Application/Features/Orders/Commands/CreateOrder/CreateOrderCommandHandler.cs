using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;
using Orders.Domain.Entities;

namespace Orders.Application.Features.Orders.Commands.CreateOrder;

public sealed class CreateOrderCommandHandler(
    IOrdersDbContext db,
    ITenantContext tenantContext) : ICommandHandler<CreateOrderCommand, OrderDetailDto>
{
    public async Task<OrderDetailDto> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var tenantId = tenantContext.TenantId ?? throw new ForbiddenAccessException();
        var companyId = tenantContext.CompanyId ?? throw new ForbiddenAccessException();
        var branchId = tenantContext.BranchId;
        Guard.Against(!branchId.HasValue || branchId.Value == Guid.Empty, "Sipariş oluşturmak için aktif şube seçili olmalıdır.");

        var order = Order.Create(
            Guid.NewGuid(),
            tenantId,
            companyId,
            branchId!.Value,
            request.DocumentNumber,
            request.Direction,
            request.OrderDate,
            request.ExpectedDeliveryDate,
            request.SourceQuoteId,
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
            request.SourceChannel,
            request.ExternalOrderId,
            request.ExternalOrderNumber,
            request.IntegrationConnectionId,
            request.CargoCompany,
            request.CargoTrackingNumber,
            request.ShippingAddress,
            request.Notes,
            OrderMapping.ToSpecs(request.Lines),
            DateTime.UtcNow);

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        return OrderMapping.ToDetailDto(order, []);
    }
}
