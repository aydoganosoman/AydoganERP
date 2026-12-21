using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.DeleteDocumentSeries;

public record DeleteDocumentSeriesCommand(Guid Id) : ICommand<bool>, ICompanySettingsRequest;
