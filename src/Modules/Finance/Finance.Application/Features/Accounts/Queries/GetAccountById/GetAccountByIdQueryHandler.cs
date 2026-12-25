using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Accounts.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Accounts.Queries.GetAccountById;

public sealed class GetAccountByIdQueryHandler : IQueryHandler<GetAccountByIdQuery, FinancialAccountDto>
{
    private readonly IFinanceDbContext _db;

    public GetAccountByIdQueryHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<FinancialAccountDto> Handle(GetAccountByIdQuery request, CancellationToken cancellationToken)
    {
        var account = await _db.FinancialAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialAccount), request.Id);

        return FinancialAccountDto.From(account);
    }
}
