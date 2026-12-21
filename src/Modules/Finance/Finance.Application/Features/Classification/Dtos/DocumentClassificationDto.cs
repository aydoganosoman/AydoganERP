namespace Finance.Application.Features.Classification.Dtos;

/// <summary>A document's classification after a change.</summary>
public record DocumentClassificationDto(Guid Id, Guid? CategoryId, Guid? FolderId, IReadOnlyList<Guid> TagIds);
