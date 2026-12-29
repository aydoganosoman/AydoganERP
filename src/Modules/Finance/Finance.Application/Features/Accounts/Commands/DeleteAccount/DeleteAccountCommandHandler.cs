using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Application.Features.Accounts.Common;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;

namespace Finance.Application.Features.Accounts.Commands.DeleteAccount;

public sealed class DeleteAccountCommandHandler(
    IFinanceDbContext db,
    ICurrentUserService user,
    ITenantContext context,
    IBranchDirectory? branches = null) : ICommandHandler<DeleteAccountCommand, bool>
{
    public async Task<bool> Handle(DeleteAccountCommand request, CancellationToken cancellationToken)
    {
        var account = await db.FinancialAccounts
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialAccount), request.Id);
        BranchScopeResolver.EnsureCanMutateOptionalBranch(user, context, account.BranchId);

        var usage = await FinancialAccountUsageChecker.GetUsageAsync(db, branches, context, account, cancellationToken);

        Guard.Against(
            usage.HasMovements,
            "Bu hesapta kayıtlı hareket bulunduğu için silinemez. Hesabı pasife alabilirsiniz.");
        Guard.Against(
            usage.HasCheckNotes,
            "Bu hesaba bağlı çek veya senet kaydı bulunduğu için silinemez.");
        Guard.Against(
            usage.HasChildSettlementAccounts,
            "Bu hesaba bağlı POS veya takas hesabı bulunduğu için silinemez.");
        Guard.Against(
            usage.IsBranchDefault,
            "Bu hesap varsayılan şube hesabı olarak tanımlı olduğu için silinemez. Önce varsayılan bağlantıyı kaldırın.");

        db.FinancialAccounts.Remove(account);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
