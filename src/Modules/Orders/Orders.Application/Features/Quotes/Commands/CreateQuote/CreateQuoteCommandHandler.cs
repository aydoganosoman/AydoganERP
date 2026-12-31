using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Orders.Application.Abstractions;
using Orders.Application.Features.Quotes.Dtos;
using Orders.Domain.Entities;

namespace Orders.Application.Features.Quotes.Commands.CreateQuote;

public sealed class CreateQuoteCommandHandler(
    IOrdersDbContext db,
    ITenantContext tenantContext) : ICommandHandler<CreateQuoteCommand, QuoteDetailDto>
{
    public async Task<QuoteDetailDto> Handle(CreateQuoteCommand request, CancellationToken cancellationToken)
    {
        var tenantId = tenantContext.TenantId ?? throw new ForbiddenAccessException();
        var companyId = tenantContext.CompanyId ?? throw new ForbiddenAccessException();
        var branchId = tenantContext.BranchId;
        Guard.Against(!branchId.HasValue || branchId.Value == Guid.Empty, "Teklif oluşturmak için aktif şube seçili olmalıdır.");

        var quote = Quote.Create(
            Guid.NewGuid(),
            tenantId,
            companyId,
            branchId!.Value,
            request.DocumentNumber,
            request.Direction,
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

        db.Quotes.Add(quote);
        await db.SaveChangesAsync(cancellationToken);

        return QuoteMapping.ToDetailDto(quote);
    }
}
