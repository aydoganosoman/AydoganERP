using System.Data.Common;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace CompanySettings.Application.Abstractions;

public interface ICompanySettingsDbContext
{
    DbSet<CompanyBankAccount> BankAccounts { get; }
    DbSet<DocumentSeries> DocumentSeries { get; }
    DbSet<DocumentSeriesCounter> DocumentSeriesCounters { get; }
    DbSet<CompanyDefaults> CompanyDefaults { get; }
    DbSet<CompanyVatRate> VatRates { get; }
    DbSet<CodeCounter> CodeCounters { get; }
    DbSet<SystemReportTemplate> SystemReportTemplates { get; }
    DbSet<ReportTemplate> ReportTemplates { get; }
    DatabaseFacade Database { get; }
    DbTransaction? CurrentDbTransaction { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
