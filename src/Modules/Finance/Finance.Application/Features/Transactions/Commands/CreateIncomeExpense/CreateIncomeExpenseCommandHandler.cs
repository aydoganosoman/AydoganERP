using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transactions.Common;
using Finance.Application.Features.Transactions.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;

namespace Finance.Application.Features.Transactions.Commands.CreateIncomeExpense;

public sealed class CreateIncomeExpenseCommandHandler : ICommandHandler<CreateIncomeExpenseCommand, FinancialTransactionDto>
{
    private readonly IFinanceDbContext _db;

    public CreateIncomeExpenseCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<FinancialTransactionDto> Handle(CreateIncomeExpenseCommand request, CancellationToken cancellationToken)
    {
        var money = MoneyAmount.Create(request.Amount, request.Currency, request.ExchangeRate);
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds);
        var tx = FinancialTransaction.CreateIncomeExpense(
            request.IsIncome,
            request.AccountId,
            request.TransactionDate,
            request.PaymentChannel,
            money,
            request.DocumentNumber,
            request.Description,
            request.Pos,
            classification);

        await TransactionPostingService.PostIncomeExpenseAsync(_db, tx, request.IsIncome, money, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return FinancialTransactionDto.From(tx);
    }
}
