using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Companies.Dtos;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Companies.Commands.SaveEInvoiceSettings;

/// <summary>Leave Password empty on an update to keep the stored one.</summary>
public record SaveEInvoiceSettingsCommand(
    EInvoiceProvider Provider,
    string? Username,
    string? Password,
    string? ConnectorGuid,
    bool IsTestMode,
    bool IsActive = true) : ICommand<EInvoiceSettingsDto>;
