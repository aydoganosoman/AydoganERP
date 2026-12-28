using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Banks.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Banks.Commands.UpdateCompanyBank;

public sealed class UpdateCompanyBankCommandHandler(IFinanceDbContext db)
    : ICommandHandler<UpdateCompanyBankCommand, CompanyBankDto>
{
    public async Task<CompanyBankDto> Handle(UpdateCompanyBankCommand request, CancellationToken cancellationToken)
    {
        var bank = await db.CompanyBanks.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CompanyBank), request.Id);

        bank.Update(
            request.BankName,
            request.BranchName,
            request.BranchCode,
            request.OfficerName,
            request.Phone,
            request.Email,
            request.CreditLimit,
            request.PosLimit,
            request.Notes,
            request.IsActive);

        await db.SaveChangesAsync(cancellationToken);

        var accounts = await db.FinancialAccounts
            .AsNoTracking()
            .Where(a => a.BankProfileId == bank.Id || (!a.BankProfileId.HasValue && a.BankCode == bank.BankCode))
            .Select(a => a.AccountType)
            .ToListAsync(cancellationToken);

        return CompanyBankDto.From(
            bank,
            bankAccountCount: accounts.Count(t => t == FinancialAccountType.Bank),
            posCount: accounts.Count(t => t == FinancialAccountType.Pos),
            creditCardCount: accounts.Count(t => t == FinancialAccountType.CreditCard),
            checkAccountCount: accounts.Count(t => t is FinancialAccountType.CheckCollection or FinancialAccountType.CheckCollateral));
    }
}
