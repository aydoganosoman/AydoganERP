using SystemReference.Domain.Entities;
using SystemReference.Domain.Enums;

namespace SystemReference.Application.Features.Banks.Dtos;

public record BankDto(string Code, string Name, string? AcquirerId, string? CardNetwork, BankKind Kind);
