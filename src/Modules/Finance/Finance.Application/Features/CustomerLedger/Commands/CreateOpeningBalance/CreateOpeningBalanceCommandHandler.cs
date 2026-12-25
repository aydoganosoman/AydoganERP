using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Application.Features.CustomerLedger.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CustomerLedger.Commands.CreateOpeningBalance;

public sealed class CreateOpeningBalanceCommandHandler : ICommandHandler<CreateOpeningBalanceCommand, CustomerBalanceDto>
{
    private readonly IFinanceDbContext _db;

    public CreateOpeningBalanceCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<CustomerBalanceDto> Handle(CreateOpeningBalanceCommand request, CancellationToken cancellationToken)
    {
        var money = MoneyAmount.Create(request.Amount, request.Currency, request.ExchangeRate);
        var entry = CustomerLedgerEntry.Create(
            request.CustomerId,
            request.EntryDate,
            request.Direction,
            money,
            LedgerSourceType.OpeningBalance,
            sourceId: null,
            request.DocumentNumber,
            string.IsNullOrWhiteSpace(request.Description) ? "Açılış / Devir Bakiyesi" : request.Description);

        await CustomerLedgerPoster.PostEntryAsync(_db, entry, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        var balance = await _db.CustomerBalances
            .AsNoTracking()
            .FirstAsync(b => b.CustomerId == request.CustomerId && b.Currency == money.Currency, cancellationToken);

        return CustomerBalanceDto.From(balance);
    }
}
