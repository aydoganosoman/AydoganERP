using Approvals.Contracts;
using Approvals.Contracts.Enums;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Application.Features.Quotes.Dtos;
using Orders.Contracts.Enums;
using Orders.Domain.Entities;
using Orders.Domain.Enums;

namespace Orders.Application.Features.Quotes.Commands.SubmitQuoteForApproval;

public sealed class SubmitQuoteForApprovalCommandHandler(
    IOrdersDbContext db,
    IApprovalSubmissionService approvals,
    ICurrentUserService currentUser) : ICommandHandler<SubmitQuoteForApprovalCommand, QuoteDetailDto>
{
    public async Task<QuoteDetailDto> Handle(SubmitQuoteForApprovalCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenAccessException();

        var quote = await db.Quotes
            .Include(q => q.Lines)
            .FirstOrDefaultAsync(q => q.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Quote), request.Id);

        Guard.Against(
            quote.Status is not (QuoteStatus.Draft or QuoteStatus.Rejected),
            "Yalnızca taslak veya reddedilmiş teklifler onaya gönderilebilir.");
        Guard.Against(quote.Lines.Count == 0, "Onaya göndermek için en az bir teklif satırı bulunmalıdır.");

        var approvalDocType = quote.Direction == OrderDirection.Sales
            ? ApprovalDocumentType.SalesQuote
            : ApprovalDocumentType.PurchaseQuote;

        var summary = string.IsNullOrWhiteSpace(request.Summary)
            ? $"{quote.DocumentNumber} - {quote.ProspectName ?? "Cari Teklifi"}"
            : request.Summary.Trim();

        var submission = await approvals.SubmitAsync(
            new SubmitApprovalInput(
                approvalDocType,
                quote.Id,
                quote.DocumentNumber,
                summary,
                quote.GrandTotal,
                quote.Currency,
                userId,
                quote.BranchId),
            cancellationToken);

        quote.SubmitForApproval(submission.RequestId, DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);

        return QuoteMapping.ToDetailDto(quote);
    }
}
