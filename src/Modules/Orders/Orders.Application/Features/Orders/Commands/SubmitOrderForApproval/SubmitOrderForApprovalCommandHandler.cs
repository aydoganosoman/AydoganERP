using Approvals.Contracts;
using Approvals.Contracts.Enums;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;
using Orders.Contracts.Enums;
using Orders.Domain.Entities;
using Orders.Domain.Enums;

namespace Orders.Application.Features.Orders.Commands.SubmitOrderForApproval;

public sealed class SubmitOrderForApprovalCommandHandler(
    IOrdersDbContext db,
    IApprovalSubmissionService approvals,
    ICurrentUserService currentUser) : ICommandHandler<SubmitOrderForApprovalCommand, OrderDetailDto>
{
    public async Task<OrderDetailDto> Handle(SubmitOrderForApprovalCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenAccessException();

        var order = await db.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.Id);

        Guard.Against(
            order.Status is not (OrderStatus.Draft or OrderStatus.Rejected),
            "Yalnızca taslak veya reddedilmiş siparişler onaya gönderilebilir.");
        Guard.Against(order.Lines.Count == 0, "Onaya göndermek için en az bir sipariş satırı bulunmalıdır.");

        var approvalDocType = order.Direction == OrderDirection.Sales
            ? ApprovalDocumentType.SalesOrder
            : ApprovalDocumentType.PurchaseOrder;

        var summary = string.IsNullOrWhiteSpace(request.Summary)
            ? $"{order.DocumentNumber} - {order.ProspectName ?? "Cari Siparişi"}"
            : request.Summary.Trim();

        var submission = await approvals.SubmitAsync(
            new SubmitApprovalInput(
                approvalDocType,
                order.Id,
                order.DocumentNumber,
                summary,
                order.GrandTotal,
                order.Currency,
                userId,
                order.BranchId),
            cancellationToken);

        order.SubmitForApproval(submission.RequestId, DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);

        return OrderMapping.ToDetailDto(order, []);
    }
}
