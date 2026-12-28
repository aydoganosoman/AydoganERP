namespace Finance.Application.Features.CheckNotes.Commands.CreateCheckNotesBatch;

public sealed record CreateCheckNotesBatchItem(
    string DocumentNumber,
    DateTime DueDate,
    decimal Amount,
    string? PortfolioNumber = null,
    string? Notes = null);
