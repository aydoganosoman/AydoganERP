using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.BankAccounts.Common;
using CompanySettings.Application.Features.BankAccounts.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.BankAccounts.Commands.UpdateBankAccount;

public class UpdateBankAccountCommandHandler : ICommandHandler<UpdateBankAccountCommand, BankAccountDto>
{
    private readonly ICompanySettingsDbContext _db;

    public UpdateBankAccountCommandHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<BankAccountDto> Handle(UpdateBankAccountCommand request, CancellationToken cancellationToken)
    {
        var account = await _db.BankAccounts.FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CompanyBankAccount), request.Id);

        account.Apply(request);
        await _db.SaveChangesAsync(cancellationToken);
        return BankAccountDto.From(account);
    }
}
