using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.Accounts.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Accounts.Commands.UpdateAccount;

public sealed class UpdateAccountCommandHandler : ICommandHandler<UpdateAccountCommand, FinancialAccountDto>
{
    private readonly IFinanceDbContext _db;

    public UpdateAccountCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<FinancialAccountDto> Handle(UpdateAccountCommand request, CancellationToken cancellationToken)
    {
        var account = await _db.FinancialAccounts
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialAccount), request.Id);

        var normalizedCode = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim().ToUpperInvariant();
        if (normalizedCode is not null)
        {
            var codeExists = await _db.FinancialAccounts
                .AsNoTracking()
                .AnyAsync(a => a.Id != account.Id && a.Code == normalizedCode, cancellationToken);
            Guard.Against(codeExists, $"'{normalizedCode}' hesap kodu zaten kullanılıyor.");
        }

        if (request.SettlementAccountId is { } settlementId)
        {
            Guard.Against(settlementId == account.Id, "POS takas hesabı kendisi olamaz.");
            var settlement = await _db.FinancialAccounts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == settlementId, cancellationToken);
            Guard.Against(settlement is null, "Seçilen takas (settlement) hesabı bulunamadı.");
            Guard.Against(settlement!.AccountType != FinancialAccountType.Bank, "Takas hesabı bir banka hesabı olmalıdır.");
        }

        account.Update(
            request.Name,
            normalizedCode,
            request.Description,
            request.CompanyBankAccountId,
            request.BankCode,
            request.AcquirerId,
            request.TerminalSlotIndex,
            request.SettlementAccountId,
            request.CommissionRate,
            request.SettlementDays);

        await _db.SaveChangesAsync(cancellationToken);

        return FinancialAccountDto.From(account);
    }
}
