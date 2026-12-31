using Orders.Contracts.Enums;

namespace Orders.Application.Features.Orders.Dtos;

public sealed record OrderDocumentLinkDto(
    Guid Id,
    Guid OrderLineId,
    OrderTargetDocumentType TargetDocumentType,
    Guid TargetDocumentId,
    string? TargetDocumentNumber,
    decimal Quantity,
    DateTime CreatedAtUtc);
