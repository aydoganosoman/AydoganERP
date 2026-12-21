using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.BankAccounts.Commands.DeleteBankAccount;

public class DeleteBankAccountCommandHandler : ICommandHandler<DeleteBankAccountCommand, bool>
{
    private readonly ICompanySettingsDbContext _db;

    public DeleteBankAccountCommandHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(DeleteBankAccountCommand request, CancellationToken cancellationToken)
    {
        var account = await _db.BankAccounts.FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CompanyBankAccount), request.Id);

        _db.BankAccounts.Remove(account);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
