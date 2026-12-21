namespace Finance.Application.Features.Classification.Dtos;

/// <summary>The names of a document's category, folder and tags; ids the shared module no longer has are left out.</summary>
/// <param name="Category">The category's path, e.g. "Satış / Yurt içi".</param>
public record ClassificationLabelsDto(string? Category, string? Folder, IReadOnlyList<DocumentTagDto> Tags);
