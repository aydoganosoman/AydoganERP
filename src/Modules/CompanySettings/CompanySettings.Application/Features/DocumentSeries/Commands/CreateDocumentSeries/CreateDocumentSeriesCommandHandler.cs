using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.DocumentSeries.Common;
using CompanySettings.Application.Features.DocumentSeries.Dtos;
using DocumentSeriesEntity = CompanySettings.Domain.Entities.DocumentSeries;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.CreateDocumentSeries;

public class CreateDocumentSeriesCommandHandler : ICommandHandler<CreateDocumentSeriesCommand, DocumentSeriesDto>
{
    private readonly ICompanySettingsDbContext _db;

    public CreateDocumentSeriesCommandHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<DocumentSeriesDto> Handle(CreateDocumentSeriesCommand request, CancellationToken cancellationToken)
    {
        var series = new DocumentSeriesEntity(Guid.NewGuid(), request.DocumentType, request.Prefix);
        series.SetFlags(request.IsDefault || await _db.LacksDefaultAsync(series, cancellationToken), isActive: true);

        if (series.IsDefault)
        {
            await _db.ClearOthersAsync(series, cancellationToken);
        }

        _db.DocumentSeries.Add(series);
        await _db.SaveChangesAsync(cancellationToken);
        return new DocumentSeriesDto(series.Id, series.DocumentType, series.Prefix, series.IsDefault, series.IsActive, false, []);
    }
}
