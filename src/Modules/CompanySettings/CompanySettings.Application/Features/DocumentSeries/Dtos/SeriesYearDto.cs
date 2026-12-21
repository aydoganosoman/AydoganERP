namespace CompanySettings.Application.Features.DocumentSeries.Dtos;

/// <summary>The number a series gives next in a year it has a counter for; other years start at 1.</summary>
public record SeriesYearDto(int Year, long NextNumber);
