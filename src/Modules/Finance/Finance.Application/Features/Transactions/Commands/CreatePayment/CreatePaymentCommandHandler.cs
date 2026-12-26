using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Application.Features.Allocations.Common;
using Finance.Application.Features.Transactions.Common;
using Finance.Application.Features.Transactions.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using TenantManagement.Contracts;

namespace Finance.Application.Features.Transactions.Commands.CreatePayment;

public sealed class CreatePaymentCommandHandler(
    IFinanceDbContext db,
    ITenantContext context,
    ICurrentUserService user,
    IBranchDirectory branches) : ICommandHandler<CreatePaymentCommand, FinancialTransactionDto>
{
    public async Task<FinancialTransactionDto> Handle(CreatePaymentCommand request, CancellationToken cancellationToken)
    {
        var branchId = await BranchScopeResolver.ResolveRequiredBranchAsync(
            context, user, branches, request.BranchId, cancellationToken);
        var money = MoneyAmount.Create(request.Amount, request.Currency, request.ExchangeRate);
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds);
        var tx = FinancialTransaction.CreatePayment(
            request.AccountId,
            request.CustomerId,
            request.TransactionDate,
            request.PaymentChannel,
            money,
            request.DocumentNumber,
            request.Description,
            request.Pos,
            classification);
        tx.BranchId = branchId;

        await TransactionPostingService.PostPaymentAsync(db, tx, money, cancellationToken);
        if (request.Allocations is { Count: > 0 })
        {
            await PaymentAllocationService.AllocateAsync(db, tx, request.Allocations, cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);

        return FinancialTransactionDto.From(tx);
    }
}
