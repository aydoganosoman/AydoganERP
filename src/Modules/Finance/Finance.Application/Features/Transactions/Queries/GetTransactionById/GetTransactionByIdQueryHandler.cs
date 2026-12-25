using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transactions.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Transactions.Queries.GetTransactionById;

public sealed class GetTransactionByIdQueryHandler : IQueryHandler<GetTransactionByIdQuery, FinancialTransactionDto>
{
    private readonly IFinanceDbContext _db;

    public GetTransactionByIdQueryHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<FinancialTransactionDto> Handle(GetTransactionByIdQuery request, CancellationToken cancellationToken)
    {
        var tx = await _db.FinancialTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialTransaction), request.Id);

        return FinancialTransactionDto.From(tx);
    }
}
