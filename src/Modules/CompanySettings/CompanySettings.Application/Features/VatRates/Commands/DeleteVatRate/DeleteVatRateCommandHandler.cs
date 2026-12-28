using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Application.Abstractions;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.VatRates.Commands.DeleteVatRate;

public sealed class DeleteVatRateCommandHandler(ICompanySettingsDbContext db)
    : ICommandHandler<DeleteVatRateCommand, bool>
{
    public async Task<bool> Handle(DeleteVatRateCommand request, CancellationToken cancellationToken)
    {
        var vatRate = await db.VatRates.FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CompanyVatRate), request.Id);

        if (vatRate.IsDefault)
        {
            var hasOtherActive = await db.VatRates.AsNoTracking()
                .AnyAsync(v => v.Id != vatRate.Id && v.IsActive, cancellationToken);
            Guard.Against(hasOtherActive, "Varsayılan KDV oranı silinemez; önce başka bir KDV oranını varsayılan yapın.");
        }

        db.VatRates.Remove(vatRate);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
