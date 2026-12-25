using BuildingBlocks.Application.Messaging;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Companies.Commands.ChangeCompanyStatus;

public record ChangeCompanyStatusCommand(Guid Id, CompanyStatus Status) : ICommand<bool>;
