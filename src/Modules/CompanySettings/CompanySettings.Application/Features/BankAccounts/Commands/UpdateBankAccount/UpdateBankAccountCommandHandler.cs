using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Common.Helpers;
using CompanySettings.Application.Features.BankAccounts.Common;
using CompanySettings.Application.Features.BankAccounts.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.BankAccounts.Commands.UpdateBankAccount;

public class UpdateBankAccountCommandHandler(
    ICompanySettingsDbContext db,
    ICurrentUserService user,
    ITenantContext context) : ICommandHandler<UpdateBankAccountCommand, BankAccountDto>
{
    public async Task<BankAccountDto> Handle(UpdateBankAccountCommand request, CancellationToken cancellationToken)
    {
        var account = await db.BankAccounts.FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CompanyBankAccount), request.Id);
        OptionalBranchGuard.EnsureCanMutate(user, context, account.BranchId);

        account.Apply(request);
        await db.SaveChangesAsync(cancellationToken);
        return BankAccountDto.From(account);
    }
}
