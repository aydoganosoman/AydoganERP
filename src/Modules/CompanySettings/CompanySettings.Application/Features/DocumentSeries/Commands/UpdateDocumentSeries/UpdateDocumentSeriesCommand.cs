using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.DocumentSeries.Dtos;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.UpdateDocumentSeries;

public record UpdateDocumentSeriesCommand(Guid Id, string Prefix, bool IsDefault, bool IsActive)
    : ICommand<DocumentSeriesDto>, ICompanySettingsRequest;
