using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Common.Helpers;
using CompanySettings.Application.Features.DocumentSeries.Common;
using CompanySettings.Application.Features.DocumentSeries.Dtos;
using Microsoft.EntityFrameworkCore;
using DocumentSeriesEntity = CompanySettings.Domain.Entities.DocumentSeries;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.UpdateDocumentSeries;

public class UpdateDocumentSeriesCommandHandler : ICommandHandler<UpdateDocumentSeriesCommand, DocumentSeriesDto>
{
    private readonly ICompanySettingsDbContext _db;

    public UpdateDocumentSeriesCommandHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<DocumentSeriesDto> Handle(UpdateDocumentSeriesCommand request, CancellationToken cancellationToken)
    {
        var series = await _db.DocumentSeries.FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(DocumentSeriesEntity), request.Id);
        var isUsed = await _db.IsUsedAsync(series.Id, cancellationToken);

        if (isUsed && DocumentSeriesEntity.NormalizePrefix(request.Prefix) != series.Prefix)
        {
            throw Rejection.Of(nameof(request.Prefix), "Numara vermiş bir serinin öneki değiştirilemez.");
        }

        var reactivated = request.IsActive && !series.IsActive;
        series.ChangePrefix(request.Prefix);
        series.SetFlags(request.IsDefault || (reactivated && await _db.LacksDefaultAsync(series, cancellationToken)), request.IsActive);
        if (series.IsDefault)
        {
            await _db.ClearOthersAsync(series, cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new DocumentSeriesDto(series.Id, series.DocumentType, series.Prefix, series.IsDefault, series.IsActive, isUsed,
            await _db.YearsAsync(series.Id, cancellationToken));
    }
}
