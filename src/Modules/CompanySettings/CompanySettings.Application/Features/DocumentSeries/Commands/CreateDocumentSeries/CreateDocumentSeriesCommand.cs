using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.DocumentSeries.Dtos;
using CompanySettings.Contracts;
using CompanySettings.Contracts.Enums;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.CreateDocumentSeries;

public record CreateDocumentSeriesCommand(
    DocumentType DocumentType,
    string Prefix,
    bool IsDefault = false,
    Guid? BranchId = null)
    : ICommand<DocumentSeriesDto>, ICompanySettingsRequest;
