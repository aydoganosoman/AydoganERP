using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transactions.Common;
using Finance.Application.Features.Transactions.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;

namespace Finance.Application.Features.Transactions.Commands.CreateTransfer;

public sealed class CreateTransferCommandHandler : ICommandHandler<CreateTransferCommand, FinancialTransactionDto>
{
    private readonly IFinanceDbContext _db;

    public CreateTransferCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<FinancialTransactionDto> Handle(CreateTransferCommand request, CancellationToken cancellationToken)
    {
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

        await TransactionPostingService.PostTransferAsync(_db, tx, sourceMoney, targetMoney, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return FinancialTransactionDto.From(tx);
    }
}
