using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Allocations.Common;
using Finance.Application.Features.Transactions.Common;
using Finance.Application.Features.Transactions.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;

namespace Finance.Application.Features.Transactions.Commands.CreateCollection;

public sealed class CreateCollectionCommandHandler : ICommandHandler<CreateCollectionCommand, FinancialTransactionDto>
{
    private readonly IFinanceDbContext _db;

    public CreateCollectionCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<FinancialTransactionDto> Handle(CreateCollectionCommand request, CancellationToken cancellationToken)
    {
        var money = MoneyAmount.Create(request.Amount, request.Currency, request.ExchangeRate);
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds);
        var tx = FinancialTransaction.CreateCollection(
            request.AccountId,
            request.CustomerId,
            request.TransactionDate,
            request.PaymentChannel,
            money,
            request.DocumentNumber,
            request.Description,
            request.Pos,
            classification);

        await TransactionPostingService.PostCollectionAsync(_db, tx, money, cancellationToken);
        if (request.Allocations is { Count: > 0 })
        {
            await PaymentAllocationService.AllocateAsync(_db, tx, request.Allocations, cancellationToken);
        }
        await _db.SaveChangesAsync(cancellationToken);

        return FinancialTransactionDto.From(tx);
    }
}
