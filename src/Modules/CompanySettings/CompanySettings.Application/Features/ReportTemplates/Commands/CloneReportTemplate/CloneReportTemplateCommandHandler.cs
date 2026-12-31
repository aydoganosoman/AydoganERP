using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Common;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.CloneReportTemplate;

public sealed class CloneReportTemplateCommandHandler(
    ICompanySettingsDbContext db,
    ICurrentUserService currentUser)
    : ICommandHandler<CloneReportTemplateCommand, ReportTemplateDto>
{
    public async Task<ReportTemplateDto> Handle(
        CloneReportTemplateCommand request,
        CancellationToken cancellationToken)
    {
        var source = await db.ReportTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(ReportTemplate), request.Id);

        var nowUtc = DateTime.UtcNow;
        var cloneName = BuildCloneName(source.Name, request.Name);
        var newId = Guid.NewGuid();

        var clone = ReportTemplate.CloneFrom(
            source,
            newId,
            cloneName,
            request.Description,
            request.BranchId,
            request.SetAsDefault,
            currentUser.UserId,
            nowUtc);

        if (request.SetAsDefault)
        {
            await ReportTemplateDefaultHelper.ClearScopeDefaultsAsync(
                db,
                source.DocumentType,
                request.BranchId,
                excludeId: null,
                nowUtc,
                cancellationToken);
        }

        db.ReportTemplates.Add(clone);
        await db.SaveChangesAsync(cancellationToken);

        return ReportTemplateDto.From(clone, includeJson: true);
    }

    private static string BuildCloneName(string sourceName, string? requestedName)
    {
        if (!string.IsNullOrWhiteSpace(requestedName))
        {
            return requestedName.Trim();
        }

        const string suffix = " (Kopya)";
        var maxBaseLength = 150 - suffix.Length;
        var baseName = sourceName.Length > maxBaseLength ? sourceName[..maxBaseLength] : sourceName;
        return $"{baseName}{suffix}";
    }
}
