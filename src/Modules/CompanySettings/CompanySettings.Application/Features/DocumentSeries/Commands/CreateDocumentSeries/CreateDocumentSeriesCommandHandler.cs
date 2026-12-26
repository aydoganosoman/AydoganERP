using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Common.Helpers;
using CompanySettings.Application.Features.DocumentSeries.Common;
using CompanySettings.Application.Features.DocumentSeries.Dtos;
using TenantManagement.Contracts;
using DocumentSeriesEntity = CompanySettings.Domain.Entities.DocumentSeries;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.CreateDocumentSeries;

public class CreateDocumentSeriesCommandHandler(
    ICompanySettingsDbContext db,
    ICurrentUserService user,
    ITenantContext context,
    IBranchDirectory branches) : ICommandHandler<CreateDocumentSeriesCommand, DocumentSeriesDto>
{
    public async Task<DocumentSeriesDto> Handle(CreateDocumentSeriesCommand request, CancellationToken cancellationToken)
    {
        var branchId = await OptionalBranchGuard.ResolveForCreateAsync(user, context, branches, request.BranchId, cancellationToken);
        var series = new DocumentSeriesEntity(Guid.NewGuid(), request.DocumentType, request.Prefix)
        {
            BranchId = branchId
        };
        series.SetFlags(request.IsDefault || await db.LacksDefaultAsync(series, cancellationToken), isActive: true);

        if (series.IsDefault)
        {
            await db.ClearOthersAsync(series, cancellationToken);
        }

        db.DocumentSeries.Add(series);
        await db.SaveChangesAsync(cancellationToken);
        return new DocumentSeriesDto(series.Id, series.DocumentType, series.Prefix, series.IsDefault, series.IsActive, false, [], series.BranchId);
    }
}
