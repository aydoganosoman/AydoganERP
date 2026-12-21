using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.DocumentSeries.Dtos;

namespace CompanySettings.Application.Features.DocumentSeries.Queries.ListDocumentSeries;

public record ListDocumentSeriesQuery : IQuery<IReadOnlyList<DocumentSeriesDto>>, ICompanySettingsRequest;
