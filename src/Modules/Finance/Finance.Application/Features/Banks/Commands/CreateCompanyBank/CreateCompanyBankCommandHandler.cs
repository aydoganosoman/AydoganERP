using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.Banks.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Banks.Commands.CreateCompanyBank;

public sealed class CreateCompanyBankCommandHandler(IFinanceDbContext db)
    : ICommandHandler<CreateCompanyBankCommand, CompanyBankDto>
{
    public async Task<CompanyBankDto> Handle(CreateCompanyBankCommand request, CancellationToken cancellationToken)
    {
        var code = CompanyBank.NormalizeCode(request.BankCode);
        var exists = await db.CompanyBanks.AsNoTracking().AnyAsync(b => b.BankCode == code, cancellationToken);
        Guard.Against(exists, $"'{code}' banka koduna sahip bir ana banka kartı zaten mevcut.");

        var bank = CompanyBank.Create(
            code,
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

        db.CompanyBanks.Add(bank);
        await db.SaveChangesAsync(cancellationToken);

        return CompanyBankDto.From(bank);
    }
}
