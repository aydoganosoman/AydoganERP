using BuildingBlocks.Application.OpenApi;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CheckNotes.Dtos;

public sealed record CheckNoteDto(
    Guid Id,
    CheckNoteKind Kind,
    CheckNoteDirection Direction,
    CheckNoteStatus Status,
    string DocumentNumber,
    string? PortfolioNumber,
    Guid CustomerId,
    DateTime IssueDate,
    DateTime DueDate,
    decimal Amount,
    string Currency,
    decimal ExchangeRate,
    decimal TryAmount,
    [property: ApiField(Filterable = true)] string? BankCode,
    string? BankName,
    string? BranchName,
    string? DrawerName,
    [property: ApiField(Filterable = true)] Guid? BankAccountId,
    Guid? EndorsedToCustomerId,
    Guid? SettlementTransactionId,
    string? Notes,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    Guid? BranchId = null)
{
    public static CheckNoteDto From(CheckNote note) =>
        new(
            note.Id,
            note.Kind,
            note.Direction,
            note.Status,
            note.DocumentNumber,
            note.PortfolioNumber,
            note.CustomerId,
            note.IssueDate,
            note.DueDate,
            note.Amount,
            note.Currency,
            note.ExchangeRate,
            note.TryAmount,
            note.BankCode,
            note.BankName,
            note.BranchName,
            note.DrawerName,
            note.BankAccountId,
            note.EndorsedToCustomerId,
            note.SettlementTransactionId,
            note.Notes,
            note.CreatedAtUtc,
            note.UpdatedAtUtc,
            note.BranchId);
}
