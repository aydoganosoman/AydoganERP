using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Application.Features.CustomerLedger.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;
using TenantManagement.Contracts;

namespace Finance.Application.Features.CustomerLedger.Commands.CreateOpeningBalance;

public sealed class CreateOpeningBalanceCommandHandler(
    IFinanceDbContext db,
    ITenantContext context,
    ICurrentUserService user,
    IBranchDirectory branches) : ICommandHandler<CreateOpeningBalanceCommand, CustomerBalanceDto>
{
    public async Task<CustomerBalanceDto> Handle(CreateOpeningBalanceCommand request, CancellationToken cancellationToken)
    {
        var branchId = await BranchScopeResolver.ResolveRequiredOrDefaultBranchAsync(
            context, user, branches, request.BranchId, cancellationToken);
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
        entry.BranchId = branchId;

        await CustomerLedgerPoster.PostEntryAsync(db, entry, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var balance = await db.CustomerBalances
            .AsNoTracking()
            .FirstAsync(b => b.CustomerId == request.CustomerId && b.Currency == money.Currency, cancellationToken);

        return CustomerBalanceDto.From(balance);
    }
}
