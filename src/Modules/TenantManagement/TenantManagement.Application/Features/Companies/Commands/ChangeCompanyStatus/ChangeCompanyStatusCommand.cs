using BuildingBlocks.Application.Messaging;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Companies.Commands.ChangeCompanyStatus;

public record ChangeCompanyStatusCommand(Guid Id, CompanyStatus Status) : ICommand<bool>;
