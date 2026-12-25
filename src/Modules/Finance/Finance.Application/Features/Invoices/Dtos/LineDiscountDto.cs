using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Invoices.Dtos;

public record LineDiscountDto(DiscountType Type, decimal Value);
