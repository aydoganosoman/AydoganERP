using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Common.Helpers;
using CompanySettings.Application.Features.BankAccounts.Common;
using CompanySettings.Application.Features.BankAccounts.Dtos;
using CompanySettings.Domain.Entities;
using TenantManagement.Contracts;

namespace CompanySettings.Application.Features.BankAccounts.Commands.CreateBankAccount;

public class CreateBankAccountCommandHandler(
    ICompanySettingsDbContext db,
    ICurrentUserService user,
    ITenantContext context,
    IBranchDirectory branches) : ICommandHandler<CreateBankAccountCommand, BankAccountDto>
{
    public async Task<BankAccountDto> Handle(CreateBankAccountCommand request, CancellationToken cancellationToken)
    {
        var branchId = await OptionalBranchGuard.ResolveForCreateAsync(user, context, branches, request.BranchId, cancellationToken);
        var account = new CompanyBankAccount(Guid.NewGuid())
        {
            BranchId = branchId
        };
        account.Apply(request);

        db.BankAccounts.Add(account);
        await db.SaveChangesAsync(cancellationToken);
        return BankAccountDto.From(account);
    }
}
