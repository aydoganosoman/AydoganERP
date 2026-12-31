using Microsoft.EntityFrameworkCore;
using SystemReference.Domain.Entities;

namespace SystemReference.Application.Abstractions;

public interface ISystemReferenceDbContext
{
    DbSet<City> Cities { get; }
    DbSet<District> Districts { get; }
    DbSet<UnitCode> UnitCodes { get; }
    DbSet<Currency> Currencies { get; }
    DbSet<Country> Countries { get; }
    DbSet<Gs1CountryPrefix> Gs1CountryPrefixes { get; }
    DbSet<ExchangeRate> ExchangeRates { get; }
    DbSet<Bank> Banks { get; }
    DbSet<TaxOffice> TaxOffices { get; }
    DbSet<VatExemptionCode> VatExemptionCodes { get; }
    DbSet<WithholdingCode> WithholdingCodes { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
