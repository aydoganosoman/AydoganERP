using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Banks.Dtos;

namespace Finance.Application.Features.Banks.Commands.CreateCompanyBank;

public sealed record CreateCompanyBankCommand(
    string BankCode,
    string BankName,
    string? BranchName = null,
    string? BranchCode = null,
    string? OfficerName = null,
    string? Phone = null,
    string? Email = null,
    decimal CreditLimit = 0m,
    decimal PosLimit = 0m,
    string? Notes = null,
    bool IsActive = true) : ICommand<CompanyBankDto>, IFinanceRequest;
