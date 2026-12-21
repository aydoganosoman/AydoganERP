using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Companies.Dtos;

namespace TenantManagement.Application.Features.Companies.Queries.ListCompanies;

public record ListCompaniesQuery : IQuery<IReadOnlyList<CompanyDto>>;
