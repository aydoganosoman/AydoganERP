using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CommercialReceipts.Common;
using Finance.Application.Features.CommercialReceipts.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.CommercialReceipts.Commands.PostCommercialReceipt;

public sealed class PostCommercialReceiptCommandHandler
    : ICommandHandler<PostCommercialReceiptCommand, CommercialReceiptDto>
{
    private readonly IFinanceDbContext _db;
    private readonly TimeProvider _time;

    public PostCommercialReceiptCommandHandler(IFinanceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<CommercialReceiptDto> Handle(PostCommercialReceiptCommand request, CancellationToken cancellationToken)
    {
        var receipt = await _db.CommercialReceipts
            .Include(r => r.Lines)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CommercialReceipt), request.Id);

        await CommercialReceiptPoster.PostAsync(
            _db, receipt, request.Payments, _time.GetUtcNow().UtcDateTime, cancellationToken, request.ReceiptNumber);

        await _db.SaveChangesAsync(cancellationToken);
        return CommercialReceiptDto.From(receipt);
    }
}
