using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.BankAccounts.Dtos;

namespace CompanySettings.Application.Features.BankAccounts.Queries.ListBankAccounts;

public record ListBankAccountsQuery : IQuery<IReadOnlyList<BankAccountDto>>, ICompanySettingsRequest;
