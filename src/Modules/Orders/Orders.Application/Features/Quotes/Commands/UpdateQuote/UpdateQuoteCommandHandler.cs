using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Application.Features.Quotes.Dtos;
using Orders.Domain.Entities;

namespace Orders.Application.Features.Quotes.Commands.UpdateQuote;

public sealed class UpdateQuoteCommandHandler(IOrdersDbContext db)
    : ICommandHandler<UpdateQuoteCommand, QuoteDetailDto>
{
    public async Task<QuoteDetailDto> Handle(UpdateQuoteCommand request, CancellationToken cancellationToken)
    {
        var quote = await db.Quotes
            .Include(q => q.Lines)
            .FirstOrDefaultAsync(q => q.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Quote), request.Id);

        quote.Update(
            request.QuoteDate,
            request.ValidUntil,
            request.CustomerId,
            request.ProspectName,
            request.ProspectTaxNumber,
            request.ProspectPhone,
            request.ProspectEmail,
            request.ProspectAddress,
            request.Currency,
            request.ExchangeRate,
            request.Notes,
            QuoteMapping.ToSpecs(request.Lines),
            DateTime.UtcNow);

        await db.SaveChangesAsync(cancellationToken);

        return QuoteMapping.ToDetailDto(quote);
    }
}
