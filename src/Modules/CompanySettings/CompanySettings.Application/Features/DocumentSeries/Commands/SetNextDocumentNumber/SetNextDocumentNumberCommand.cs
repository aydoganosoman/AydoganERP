using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.DocumentSeries.Dtos;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.SetNextDocumentNumber;

public record SetNextDocumentNumberCommand(Guid Id, int Year, long NextNumber)
    : ICommand<DocumentSeriesDto>, ICompanySettingsRequest;
