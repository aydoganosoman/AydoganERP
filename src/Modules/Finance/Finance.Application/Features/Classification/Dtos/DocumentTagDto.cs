namespace Finance.Application.Features.Classification.Dtos;

/// <summary>A tag on a document as lists show it.</summary>
public record DocumentTagDto(Guid Id, string Name, string? Color, string GroupName);
