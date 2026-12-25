using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Tenants.Dtos;

public record TenantCompanyDto(Guid Id, string Name, bool IsDefault, CompanyStatus Status, string? TaxNumber);
