using Finance.Domain.Entities;

namespace Finance.Application.Features.Invoices.Dtos;

public record LineDiscountDto(DiscountType Type, decimal Value);
