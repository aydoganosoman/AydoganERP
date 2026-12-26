using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CommercialReceipts.Common;
using Finance.Application.Features.CommercialReceipts.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.CommercialReceipts.Commands.AddReceiptPayment;

public sealed class AddReceiptPaymentCommandHandler
    : ICommandHandler<AddReceiptPaymentCommand, CommercialReceiptDto>
{
    private readonly IFinanceDbContext _db;
    private readonly TimeProvider _time;

    public AddReceiptPaymentCommandHandler(IFinanceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<CommercialReceiptDto> Handle(AddReceiptPaymentCommand request, CancellationToken cancellationToken)
    {
        var receipt = await _db.CommercialReceipts
            .Include(r => r.Lines)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CommercialReceipt), request.Id);

        await CommercialReceiptPoster.ApplyPaymentsAsync(
            _db, receipt, request.Payments, _time.GetUtcNow().UtcDateTime, cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return CommercialReceiptDto.From(receipt);
    }
}
