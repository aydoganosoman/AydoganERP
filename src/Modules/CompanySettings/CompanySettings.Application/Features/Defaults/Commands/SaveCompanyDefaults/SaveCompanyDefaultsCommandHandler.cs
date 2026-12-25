using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.Defaults.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.Defaults.Commands.SaveCompanyDefaults;

public class SaveCompanyDefaultsCommandHandler : ICommandHandler<SaveCompanyDefaultsCommand, CompanyDefaultsDto>
{
    private readonly ICompanySettingsDbContext _db;

    public SaveCompanyDefaultsCommandHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<CompanyDefaultsDto> Handle(SaveCompanyDefaultsCommand request, CancellationToken cancellationToken)
    {
        var defaults = await _db.CompanyDefaults.FirstOrDefaultAsync(cancellationToken);
        if (defaults is null)
        {
            defaults = new CompanyDefaults(Guid.NewGuid());
            _db.CompanyDefaults.Add(defaults);
        }

        defaults.Update(
            request.DefaultVatRate,
            request.DefaultPriceIncludesVat,
            request.DefaultUnitCode,
            request.DefaultCurrency,
            request.DefaultInvoiceScenario,
            request.DefaultSalesDueDays,
            request.StockFollowsDocuments,
            request.Ean13Prefix,
            request.NegativeStockPolicy
        );
        await _db.SaveChangesAsync(cancellationToken);
        return CompanyDefaultsDto.From(defaults);
    }
}
