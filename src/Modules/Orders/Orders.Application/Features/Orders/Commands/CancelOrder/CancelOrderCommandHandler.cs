using Approvals.Contracts;
using Approvals.Contracts.Enums;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;
using Orders.Contracts.Enums;
using Orders.Domain.Entities;
using Orders.Domain.Enums;

namespace Orders.Application.Features.Orders.Commands.CancelOrder;

public sealed class CancelOrderCommandHandler(
    IOrdersDbContext db,
    IApprovalSubmissionService approvals,
    ICurrentUserService currentUser,
    IStockReservationService? stockReservations = null) : ICommandHandler<CancelOrderCommand, OrderDetailDto>
{
    public async Task<OrderDetailDto> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenAccessException();

        var order = await db.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.Id);

        var wasPending = order.Status == OrderStatus.PendingApproval;
        var nowUtc = DateTime.UtcNow;
        order.Cancel(nowUtc);

        if (wasPending)
        {
            var approvalDocType = order.Direction == OrderDirection.Sales
                ? ApprovalDocumentType.SalesOrder
                : ApprovalDocumentType.PurchaseOrder;
            await approvals.CancelPendingAsync(approvalDocType, order.Id, userId, request.Reason, cancellationToken);
        }

        if (order.IsStockReserved && stockReservations is not null)
        {
            await stockReservations.ReleaseForReferenceAsync("SalesOrder", order.Id, request.Reason, cancellationToken);
            order.MarkStockReservationReleased(nowUtc);
        }

        await db.SaveChangesAsync(cancellationToken);

        return OrderMapping.ToDetailDto(order, []);
    }
}
