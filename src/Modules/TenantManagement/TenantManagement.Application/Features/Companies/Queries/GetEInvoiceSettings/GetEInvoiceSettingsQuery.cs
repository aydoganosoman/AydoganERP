using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Companies.Dtos;

namespace TenantManagement.Application.Features.Companies.Queries.GetEInvoiceSettings;

/// <summary>The active company's integrator account, or null while none is set up.</summary>
public record GetEInvoiceSettingsQuery : IQuery<EInvoiceSettingsDto?>;
