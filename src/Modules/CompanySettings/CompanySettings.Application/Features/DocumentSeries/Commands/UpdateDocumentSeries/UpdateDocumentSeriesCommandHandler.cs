using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Common.Helpers;
using CompanySettings.Application.Features.DocumentSeries.Common;
using CompanySettings.Application.Features.DocumentSeries.Dtos;
using Microsoft.EntityFrameworkCore;
using DocumentSeriesEntity = CompanySettings.Domain.Entities.DocumentSeries;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.UpdateDocumentSeries;

public class UpdateDocumentSeriesCommandHandler(
    ICompanySettingsDbContext db,
    ICurrentUserService user,
    ITenantContext context) : ICommandHandler<UpdateDocumentSeriesCommand, DocumentSeriesDto>
{
    public async Task<DocumentSeriesDto> Handle(UpdateDocumentSeriesCommand request, CancellationToken cancellationToken)
    {
        var series = await db.DocumentSeries.FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(DocumentSeriesEntity), request.Id);
        OptionalBranchGuard.EnsureCanMutate(user, context, series.BranchId);

        var isUsed = await db.IsUsedAsync(series.Id, cancellationToken);

        if (isUsed && DocumentSeriesEntity.NormalizePrefix(request.Prefix) != series.Prefix)
        {
            throw Rejection.Of(nameof(request.Prefix), "Numara vermiş bir serinin öneki değiştirilemez.");
        }

        var reactivated = request.IsActive && !series.IsActive;
        series.ChangePrefix(request.Prefix);
        series.SetFlags(request.IsDefault || (reactivated && await db.LacksDefaultAsync(series, cancellationToken)), request.IsActive);
        if (series.IsDefault)
        {
            await db.ClearOthersAsync(series, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        return new DocumentSeriesDto(series.Id, series.DocumentType, series.Prefix, series.IsDefault, series.IsActive, isUsed,
            await db.YearsAsync(series.Id, cancellationToken), series.BranchId);
    }
}
