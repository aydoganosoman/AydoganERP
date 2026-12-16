using Finance.Domain.Entities;

namespace Finance.Application.Models;

public record InvoiceLineDto(
    Guid Id,
    Guid? ProductId,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal VatRate,
    decimal LineTotal)
{
    public static InvoiceLineDto From(InvoiceLine line) =>
        new(line.Id, line.ProductId, line.Description, line.Quantity, line.UnitPrice, line.VatRate, line.LineTotal);
}

public record InvoiceDto(
    Guid Id,
    string? DocumentNumber,
    InvoiceType InvoiceType,
    InvoiceStatus Status,
    Guid? CustomerId,
    string? CustomerName,
    DateTime InvoiceDate,
    DateTime? DueDate,
    decimal SubTotal,
    decimal VatTotal,
    decimal Total,
    string? Notes,
    IReadOnlyList<InvoiceLineDto> Lines)
{
    public static InvoiceDto From(Invoice invoice) =>
        new(invoice.Id, invoice.DocumentNumber, invoice.InvoiceType, invoice.Status,
            invoice.CustomerId, invoice.CustomerName, invoice.InvoiceDate, invoice.DueDate,
            invoice.SubTotal, invoice.VatTotal, invoice.Total, invoice.Notes,
            invoice.Lines.Select(InvoiceLineDto.From).ToList());
}

public record InvoiceSummaryDto(
    Guid Id,
    string? DocumentNumber,
    InvoiceType InvoiceType,
    InvoiceStatus Status,
    Guid? CustomerId,
    string? CustomerName,
    DateTime InvoiceDate,
    DateTime? DueDate,
    decimal Total)
{
    public static InvoiceSummaryDto From(Invoice invoice) =>
        new(invoice.Id, invoice.DocumentNumber, invoice.InvoiceType, invoice.Status,
            invoice.CustomerId, invoice.CustomerName, invoice.InvoiceDate, invoice.DueDate,
            invoice.Total);
}
