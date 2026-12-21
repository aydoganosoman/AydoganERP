using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.BankAccounts.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.BankAccounts.Queries.ListBankAccounts;

public class ListBankAccountsQueryHandler : IQueryHandler<ListBankAccountsQuery, IReadOnlyList<BankAccountDto>>
{
    private readonly ICompanySettingsDbContext _db;

    public ListBankAccountsQueryHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<BankAccountDto>> Handle(ListBankAccountsQuery request, CancellationToken cancellationToken) =>
        (await _db.BankAccounts.AsNoTracking().OrderBy(a => a.BankName).ThenBy(a => a.Iban).ToListAsync(cancellationToken))
        .Select(BankAccountDto.From).ToList();
}
