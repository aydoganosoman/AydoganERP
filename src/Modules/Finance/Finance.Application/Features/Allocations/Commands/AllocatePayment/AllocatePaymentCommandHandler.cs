using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Allocations.Common;
using Finance.Application.Features.Allocations.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Allocations.Commands.AllocatePayment;

public sealed class AllocatePaymentCommandHandler : ICommandHandler<AllocatePaymentCommand, IReadOnlyList<PaymentAllocationDto>>
{
    private readonly IFinanceDbContext _db;

    public AllocatePaymentCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PaymentAllocationDto>> Handle(
        AllocatePaymentCommand request,
        CancellationToken cancellationToken)
    {
        var tx = await _db.FinancialTransactions
            .FirstOrDefaultAsync(t => t.Id == request.TransactionId, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialTransaction), request.TransactionId);

        var allocations = await PaymentAllocationService.AllocateAsync(_db, tx, request.Items, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return allocations.Select(PaymentAllocationDto.From).ToList();
    }
}
