using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.BankAccounts.Common;
using CompanySettings.Application.Features.BankAccounts.Dtos;
using CompanySettings.Domain.Entities;

namespace CompanySettings.Application.Features.BankAccounts.Commands.CreateBankAccount;

public class CreateBankAccountCommandHandler : ICommandHandler<CreateBankAccountCommand, BankAccountDto>
{
    private readonly ICompanySettingsDbContext _db;

    public CreateBankAccountCommandHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<BankAccountDto> Handle(CreateBankAccountCommand request, CancellationToken cancellationToken)
    {
        var account = new CompanyBankAccount(Guid.NewGuid());
        account.Apply(request);

        _db.BankAccounts.Add(account);
        await _db.SaveChangesAsync(cancellationToken);
        return BankAccountDto.From(account);
    }
}
