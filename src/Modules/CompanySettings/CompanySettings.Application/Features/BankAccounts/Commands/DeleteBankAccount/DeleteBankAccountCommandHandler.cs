using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Common.Helpers;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.BankAccounts.Commands.DeleteBankAccount;

public class DeleteBankAccountCommandHandler(
    ICompanySettingsDbContext db,
    ICurrentUserService user,
    ITenantContext context) : ICommandHandler<DeleteBankAccountCommand, bool>
{
    public async Task<bool> Handle(DeleteBankAccountCommand request, CancellationToken cancellationToken)
    {
        var account = await db.BankAccounts.FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CompanyBankAccount), request.Id);
        OptionalBranchGuard.EnsureCanMutate(user, context, account.BranchId);

        db.BankAccounts.Remove(account);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
