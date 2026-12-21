namespace Finance.Application.Features.Despatches.Dtos;

/// <param name="Warnings">What to check on the draft before issuing it, such as lines left without a price.</param>
public record DespatchInvoiceResult(Guid InvoiceId, IReadOnlyList<string> Warnings);
