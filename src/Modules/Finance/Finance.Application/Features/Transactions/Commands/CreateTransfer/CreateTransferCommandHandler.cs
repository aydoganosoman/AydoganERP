using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Application.Features.Transactions.Common;
using Finance.Application.Features.Transactions.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;

namespace Finance.Application.Features.Transactions.Commands.CreateTransfer;

public sealed class CreateTransferCommandHandler(
    IFinanceDbContext db,
    ITenantContext context,
    ICurrentUserService user,
    IBranchDirectory branches) : ICommandHandler<CreateTransferCommand, FinancialTransactionDto>
{
    public async Task<FinancialTransactionDto> Handle(CreateTransferCommand request, CancellationToken cancellationToken)
    {
        var sourceAccount = await db.FinancialAccounts.AsNoTracking()
            .Where(a => a.Id == request.SourceAccountId)
            .Select(a => new { a.Id, a.BranchId })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialAccount), request.SourceAccountId);

        var sourceMoney = MoneyAmount.Create(request.SourceAmount, request.SourceCurrency, request.SourceExchangeRate);
        var targetMoney = MoneyAmount.Create(
            request.TargetAmount ?? request.SourceAmount,
            request.TargetCurrency ?? request.SourceCurrency,
            request.TargetExchangeRate ?? request.SourceExchangeRate);

        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds);
        var tx = FinancialTransaction.CreateTransfer(
            request.SourceAccountId,
            request.TargetAccountId,
            request.TransactionDate,
            sourceMoney,
            targetMoney,
            request.DocumentNumber,
            request.Description,
            classification);

        tx.BranchId = sourceAccount.BranchId
            ?? await BranchScopeResolver.ResolveRequiredBranchAsync(context, user, branches, request.BranchId, cancellationToken);

        await db.ExecuteWithCompanyBranchScopeAsync(async () =>
        {
            await TransactionPostingService.PostTransferAsync(db, tx, sourceMoney, targetMoney, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return FinancialTransactionDto.From(tx);
    }
}
