using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Common;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.DeleteReportTemplate;

public sealed class DeleteReportTemplateCommandHandler(ICompanySettingsDbContext db)
    : ICommandHandler<DeleteReportTemplateCommand, bool>
{
    public async Task<bool> Handle(DeleteReportTemplateCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.ReportTemplates
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(ReportTemplate), request.Id);

        Guard.Against(entity.IsSystem, ReportTemplate.SystemDeleteError);

        var wasActiveDefault = entity.IsDefault && entity.IsActive;
        var documentType = entity.DocumentType;
        var branchId = entity.BranchId;
        var deletedId = entity.Id;

        db.ReportTemplates.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);

        if (wasActiveDefault)
        {
            var promoted = await ReportTemplateDefaultHelper.PromoteFallbackDefaultAsync(
                db,
                documentType,
                branchId,
                excludeId: deletedId,
                DateTime.UtcNow,
                cancellationToken);

            if (promoted)
            {
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        return true;
    }
}
