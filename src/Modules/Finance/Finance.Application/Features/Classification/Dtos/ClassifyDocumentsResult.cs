namespace Finance.Application.Features.Classification.Dtos;

/// <param name="Updated">Documents classified.</param>
/// <param name="NotFound">Ids that matched no document of the company.</param>
public record ClassifyDocumentsResult(int Updated, int NotFound);
