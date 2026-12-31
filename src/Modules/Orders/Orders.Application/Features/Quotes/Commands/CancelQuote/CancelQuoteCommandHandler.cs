using Approvals.Contracts;
using Approvals.Contracts.Enums;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Application.Features.Quotes.Dtos;
using Orders.Contracts.Enums;
using Orders.Domain.Entities;
using Orders.Domain.Enums;

namespace Orders.Application.Features.Quotes.Commands.CancelQuote;

public sealed class CancelQuoteCommandHandler(
    IOrdersDbContext db,
    IApprovalSubmissionService approvals,
    ICurrentUserService currentUser) : ICommandHandler<CancelQuoteCommand, QuoteDetailDto>
{
    public async Task<QuoteDetailDto> Handle(CancelQuoteCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenAccessException();

        var quote = await db.Quotes
            .Include(q => q.Lines)
            .FirstOrDefaultAsync(q => q.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Quote), request.Id);

        var wasPending = quote.Status == QuoteStatus.PendingApproval;
        quote.Cancel(DateTime.UtcNow);

        if (wasPending)
        {
            var approvalDocType = quote.Direction == OrderDirection.Sales
                ? ApprovalDocumentType.SalesQuote
                : ApprovalDocumentType.PurchaseQuote;
            await approvals.CancelPendingAsync(approvalDocType, quote.Id, userId, request.Reason, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);

        return QuoteMapping.ToDetailDto(quote);
    }
}
