using BuildingBlocks.Application.OpenApi;
using Finance.Domain.Entities;

namespace Finance.Application.Features.Banks.Dtos;

public sealed record CompanyBankDto(
    Guid Id,
    [property: ApiField(Sortable = true, Filterable = true)] string BankCode,
    [property: ApiField(Sortable = true, Filterable = true)] string BankName,
    string? BranchName,
    string? BranchCode,
    string? OfficerName,
    string? Phone,
    string? Email,
    decimal CreditLimit,
    decimal PosLimit,
    string? Notes,
    [property: ApiField(Filterable = true)] bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    int BankAccountCount = 0,
    int PosCount = 0,
    int CreditCardCount = 0,
    int CheckAccountCount = 0,
    int TotalSubAccountCount = 0)
{
    public static CompanyBankDto From(
        CompanyBank b,
        int bankAccountCount = 0,
        int posCount = 0,
        int creditCardCount = 0,
        int checkAccountCount = 0) =>
        new(
            b.Id,
            b.BankCode,
            b.BankName,
            b.BranchName,
            b.BranchCode,
            b.OfficerName,
            b.Phone,
            b.Email,
            b.CreditLimit,
            b.PosLimit,
            b.Notes,
            b.IsActive,
            b.CreatedAtUtc,
            b.UpdatedAtUtc,
            bankAccountCount,
            posCount,
            creditCardCount,
            checkAccountCount,
            bankAccountCount + posCount + creditCardCount + checkAccountCount);
}
