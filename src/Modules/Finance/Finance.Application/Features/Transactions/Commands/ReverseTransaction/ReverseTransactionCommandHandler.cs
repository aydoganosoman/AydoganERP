using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transactions.Common;
using Finance.Application.Features.Transactions.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Transactions.Commands.ReverseTransaction;

public sealed class ReverseTransactionCommandHandler : ICommandHandler<ReverseTransactionCommand, FinancialTransactionDto>
{
    private readonly IFinanceDbContext _db;

    public ReverseTransactionCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<FinancialTransactionDto> Handle(ReverseTransactionCommand request, CancellationToken cancellationToken)
    {
        var original = await _db.FinancialTransactions
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialTransaction), request.Id);

        var isCrossBranch = original.TargetBranchId.HasValue && original.TargetBranchId != original.BranchId;
        FinancialTransaction reversal;
        if (isCrossBranch)
        {
            reversal = await _db.ExecuteWithCompanyBranchScopeAsync(async () =>
            {
                var r = await TransactionPostingService.PostReversalAsync(
                    _db,
                    original,
                    request.ReversalDate ?? DateTime.UtcNow,
                    request.Reason,
                    cancellationToken);
                await _db.SaveChangesAsync(cancellationToken);
                return r;
            }, cancellationToken);
        }
        else
        {
            reversal = await TransactionPostingService.PostReversalAsync(
                _db,
                original,
                request.ReversalDate ?? DateTime.UtcNow,
                request.Reason,
                cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return FinancialTransactionDto.From(reversal);
    }
}
