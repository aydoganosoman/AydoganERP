using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Accounts.Commands.SetAccountActive;

public sealed class SetAccountActiveCommandHandler(
    IFinanceDbContext db,
    ICurrentUserService user,
    ITenantContext context) : ICommandHandler<SetAccountActiveCommand, bool>
{
    public async Task<bool> Handle(SetAccountActiveCommand request, CancellationToken cancellationToken)
    {
        var account = await db.FinancialAccounts
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialAccount), request.Id);
        BranchScopeResolver.EnsureCanMutateOptionalBranch(user, context, account.BranchId);

        account.SetActive(request.IsActive);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
