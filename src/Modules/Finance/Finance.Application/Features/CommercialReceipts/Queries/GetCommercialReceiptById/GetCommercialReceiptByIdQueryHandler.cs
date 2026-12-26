using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CommercialReceipts.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.CommercialReceipts.Queries.GetCommercialReceiptById;

public sealed class GetCommercialReceiptByIdQueryHandler
    : IQueryHandler<GetCommercialReceiptByIdQuery, CommercialReceiptDto>
{
    private readonly IFinanceDbContext _db;

    public GetCommercialReceiptByIdQueryHandler(IFinanceDbContext db) => _db = db;

    public async Task<CommercialReceiptDto> Handle(GetCommercialReceiptByIdQuery request, CancellationToken cancellationToken)
    {
        var receipt = await _db.CommercialReceipts
            .AsNoTracking()
            .Include(r => r.Lines)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CommercialReceipt), request.Id);

        return CommercialReceiptDto.From(receipt);
    }
}
