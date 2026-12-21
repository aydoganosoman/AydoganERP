namespace Finance.Application.Features.Invoices.Dtos;

/// <summary>The number an outgoing invoice would take if issued now; null when it takes none or no series fits.</summary>
public record NextInvoiceNumberDto(string? DocumentNumber);
