namespace CompanySettings.Contracts;

public interface IReportTemplateSeeder
{
    Task<int> SeedForCompanyAsync(Guid tenantId, Guid companyId, CancellationToken ct = default);
}
