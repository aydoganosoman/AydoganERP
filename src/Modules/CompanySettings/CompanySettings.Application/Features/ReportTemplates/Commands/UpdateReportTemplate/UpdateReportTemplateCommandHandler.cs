using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Common;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.UpdateReportTemplate;

public sealed class UpdateReportTemplateCommandHandler(
    ICompanySettingsDbContext db,
    ICurrentUserService currentUser)
    : ICommandHandler<UpdateReportTemplateCommand, ReportTemplateDto>
{
    public async Task<ReportTemplateDto> Handle(
        UpdateReportTemplateCommand request,
        CancellationToken cancellationToken)
    {
        var entity = await db.ReportTemplates
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(ReportTemplate), request.Id);

        var nowUtc = DateTime.UtcNow;
        var previousBranchId = entity.BranchId;

        if (entity.IsDefault && entity.IsActive && previousBranchId != request.BranchId)
        {
            await ReportTemplateDefaultHelper.ClearScopeDefaultsAsync(
                db,
                entity.DocumentType,
                request.BranchId,
                excludeId: entity.Id,
                nowUtc,
                cancellationToken);
        }

        entity.UpdateCustom(
            request.Name,
            request.Description,
            request.Code,
            request.BranchId,
            request.TemplateJson,
            request.SchemaVersion,
            request.SortOrder,
            currentUser.UserId,
            nowUtc);

        await db.SaveChangesAsync(cancellationToken);

        return ReportTemplateDto.From(entity, includeJson: true);
    }
}
