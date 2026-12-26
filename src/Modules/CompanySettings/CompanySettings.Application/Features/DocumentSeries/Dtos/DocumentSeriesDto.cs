using CompanySettings.Contracts;
using CompanySettings.Contracts.Enums;

namespace CompanySettings.Application.Features.DocumentSeries.Dtos;

public record DocumentSeriesDto(
    Guid Id,
    DocumentType DocumentType,
    string Prefix,
    bool IsDefault,
    bool IsActive,
    bool IsUsed,
    IReadOnlyList<SeriesYearDto> Years,
    Guid? BranchId = null);
