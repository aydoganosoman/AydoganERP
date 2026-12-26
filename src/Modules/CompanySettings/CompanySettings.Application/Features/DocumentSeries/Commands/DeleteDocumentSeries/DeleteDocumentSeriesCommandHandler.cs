using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Common.Helpers;
using CompanySettings.Application.Features.DocumentSeries.Common;
using Microsoft.EntityFrameworkCore;
using DocumentSeriesEntity = CompanySettings.Domain.Entities.DocumentSeries;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.DeleteDocumentSeries;

public class DeleteDocumentSeriesCommandHandler(
    ICompanySettingsDbContext db,
    ICurrentUserService user,
    ITenantContext context) : ICommandHandler<DeleteDocumentSeriesCommand, bool>
{
    public async Task<bool> Handle(DeleteDocumentSeriesCommand request, CancellationToken cancellationToken)
    {
        var series = await db.DocumentSeries.FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(DocumentSeriesEntity), request.Id);
        OptionalBranchGuard.EnsureCanMutate(user, context, series.BranchId);

        if (await db.IsUsedAsync(series.Id, cancellationToken))
        {
            throw Rejection.Of(nameof(request.Id), "Numara vermiş bir seri silinemez; bunun yerine pasif yapın.");
        }

        await db.DocumentSeriesCounters.Where(c => c.SeriesId == series.Id).ExecuteDeleteAsync(cancellationToken);
        db.DocumentSeries.Remove(series);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
