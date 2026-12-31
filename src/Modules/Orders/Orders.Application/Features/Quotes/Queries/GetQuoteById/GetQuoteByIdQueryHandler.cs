using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Application.Features.Quotes.Dtos;
using Orders.Domain.Entities;

namespace Orders.Application.Features.Quotes.Queries.GetQuoteById;

public sealed class GetQuoteByIdQueryHandler(IOrdersDbContext db)
    : IQueryHandler<GetQuoteByIdQuery, QuoteDetailDto>
{
    public async Task<QuoteDetailDto> Handle(GetQuoteByIdQuery request, CancellationToken cancellationToken)
    {
        var quote = await db.Quotes
            .AsNoTracking()
            .Include(q => q.Lines)
            .FirstOrDefaultAsync(q => q.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Quote), request.Id);

        return QuoteMapping.ToDetailDto(quote);
    }
}
