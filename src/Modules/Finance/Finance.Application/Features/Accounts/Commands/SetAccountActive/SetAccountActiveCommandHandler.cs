using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Accounts.Commands.SetAccountActive;

public sealed class SetAccountActiveCommandHandler : ICommandHandler<SetAccountActiveCommand, bool>
{
    private readonly IFinanceDbContext _db;

    public SetAccountActiveCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(SetAccountActiveCommand request, CancellationToken cancellationToken)
    {
        var account = await _db.FinancialAccounts
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialAccount), request.Id);

        account.SetActive(request.IsActive);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
