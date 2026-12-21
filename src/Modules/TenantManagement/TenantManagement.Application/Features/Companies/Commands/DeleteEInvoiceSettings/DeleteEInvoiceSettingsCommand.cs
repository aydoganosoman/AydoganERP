using BuildingBlocks.Application.Messaging;

namespace TenantManagement.Application.Features.Companies.Commands.DeleteEInvoiceSettings;

public record DeleteEInvoiceSettingsCommand : ICommand<bool>;
