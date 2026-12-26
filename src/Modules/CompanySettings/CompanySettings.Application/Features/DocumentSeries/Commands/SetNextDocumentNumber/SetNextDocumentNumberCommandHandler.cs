using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Common.Helpers;
using CompanySettings.Application.Features.DocumentSeries.Common;
using CompanySettings.Application.Features.DocumentSeries.Dtos;
using CompanySettings.Contracts;
using Microsoft.EntityFrameworkCore;
using DocumentSeriesEntity = CompanySettings.Domain.Entities.DocumentSeries;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.SetNextDocumentNumber;

public class SetNextDocumentNumberCommandHandler(
    ICompanySettingsDbContext db,
    IDocumentNumberAllocator numbers,
    ICurrentUserService user,
    ITenantContext context)
    : ICommandHandler<SetNextDocumentNumberCommand, DocumentSeriesDto>
{
    public async Task<DocumentSeriesDto> Handle(SetNextDocumentNumberCommand request, CancellationToken cancellationToken)
    {
        var series = await db.DocumentSeries.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(DocumentSeriesEntity), request.Id);
        OptionalBranchGuard.EnsureCanMutate(user, context, series.BranchId);

        if (!await numbers.SetNextNumberAsync(series.Id, request.Year, request.NextNumber, db.CurrentDbTransaction!, cancellationToken))
        {
            var years = await db.YearsAsync(series.Id, cancellationToken);
            var last = years.First(y => y.Year == request.Year).NextNumber - 1;
            throw Rejection.Of(nameof(request.NextNumber),
                $"{request.Year} yılında son verilen numara {last}; sıradaki numara bundan büyük olmalı.");
        }

        return new DocumentSeriesDto(series.Id, series.DocumentType, series.Prefix, series.IsDefault, series.IsActive,
            await db.IsUsedAsync(series.Id, cancellationToken), await db.YearsAsync(series.Id, cancellationToken), series.BranchId);
    }
}
