namespace EInvoice.Application.Features.DespatchInbox.Dtos;

/// <summary>One line of a receipt advice; a despatch line not given was received in full.</summary>
public record ReceiptLineInput(
    string LineId,
    decimal ReceivedQuantity,
    decimal RejectedQuantity = 0,
    decimal ShortQuantity = 0,
    decimal OversupplyQuantity = 0,
    string? RejectReason = null);
