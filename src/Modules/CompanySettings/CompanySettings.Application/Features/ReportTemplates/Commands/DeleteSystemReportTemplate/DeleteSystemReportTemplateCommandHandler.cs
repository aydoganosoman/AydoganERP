using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.DeleteSystemReportTemplate;

public sealed class DeleteSystemReportTemplateCommandHandler(ICompanySettingsDbContext db)
    : ICommandHandler<DeleteSystemReportTemplateCommand, bool>
{
    public async Task<bool> Handle(DeleteSystemReportTemplateCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.SystemReportTemplates
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(SystemReportTemplate), request.Id);

        // Soft-deactivate so existing tenant copies preserve SourceSystemTemplateId lineage.
        entity.Deactivate(DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
