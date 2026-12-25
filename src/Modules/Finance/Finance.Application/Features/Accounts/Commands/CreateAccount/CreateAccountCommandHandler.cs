using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.Accounts.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Accounts.Commands.CreateAccount;

public sealed class CreateAccountCommandHandler : ICommandHandler<CreateAccountCommand, FinancialAccountDto>
{
    private readonly IFinanceDbContext _db;

    public CreateAccountCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<FinancialAccountDto> Handle(CreateAccountCommand request, CancellationToken cancellationToken)
    {
        var normalizedCode = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim().ToUpperInvariant();
        if (normalizedCode is not null)
        {
            var codeExists = await _db.FinancialAccounts
                .AsNoTracking()
                .AnyAsync(a => a.Code == normalizedCode, cancellationToken);
            Guard.Against(codeExists, $"'{normalizedCode}' hesap kodu zaten kullanılıyor.");
        }

        if (request.SettlementAccountId is { } settlementId)
        {
            var settlement = await _db.FinancialAccounts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == settlementId, cancellationToken);
            Guard.Against(settlement is null, "Seçilen takas (settlement) hesabı bulunamadı.");
            Guard.Against(settlement!.AccountType != FinancialAccountType.Bank, "Takas hesabı bir banka hesabı olmalıdır.");
        }

        var account = FinancialAccount.Create(
            request.Name,
            request.AccountType,
            request.Currency,
            request.OpeningBalance,
            normalizedCode,
            request.Description,
            request.CompanyBankAccountId,
            request.BankCode,
            request.AcquirerId,
            request.TerminalSlotIndex,
            request.SettlementAccountId,
            request.CommissionRate,
            request.SettlementDays);

        _db.FinancialAccounts.Add(account);
        await _db.SaveChangesAsync(cancellationToken);

        return FinancialAccountDto.From(account);
    }
}
