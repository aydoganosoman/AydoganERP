namespace Orders.Application.Features.Orders.Commands.ConvertOrdersToDespatch;

public sealed record ConvertOrdersToDespatchResult(Guid DespatchId, string? DocumentNumber, int LinkedOrderCount);
