using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Common.Helpers;
using CompanySettings.Application.Features.DocumentSeries.Common;
using Microsoft.EntityFrameworkCore;
using DocumentSeriesEntity = CompanySettings.Domain.Entities.DocumentSeries;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.DeleteDocumentSeries;

public class DeleteDocumentSeriesCommandHandler : ICommandHandler<DeleteDocumentSeriesCommand, bool>
{
    private readonly ICompanySettingsDbContext _db;

    public DeleteDocumentSeriesCommandHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(DeleteDocumentSeriesCommand request, CancellationToken cancellationToken)
    {
        var series = await _db.DocumentSeries.FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(DocumentSeriesEntity), request.Id);

        if (await _db.IsUsedAsync(series.Id, cancellationToken))
        {
            throw Rejection.Of(nameof(request.Id), "Numara vermiş bir seri silinemez; bunun yerine pasif yapın.");
        }

        await _db.DocumentSeriesCounters.Where(c => c.SeriesId == series.Id).ExecuteDeleteAsync(cancellationToken);
        _db.DocumentSeries.Remove(series);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
