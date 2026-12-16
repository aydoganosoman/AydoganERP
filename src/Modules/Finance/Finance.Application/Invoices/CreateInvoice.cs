using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Models;
using Finance.Domain.Entities;
using FluentValidation;

namespace Finance.Application.Invoices;

public record InvoiceLineItem(
    Guid? ProductId,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal VatRate);

public record CreateInvoiceCommand(
    InvoiceType InvoiceType,
    DateTime InvoiceDate,
    Guid? CustomerId = null,
    string? CustomerName = null,
    DateTime? DueDate = null,
    string? Notes = null,
    IReadOnlyList<InvoiceLineItem>? Lines = null)
    : IRequest<InvoiceDto>, IFinanceRequest;

public class CreateInvoiceValidator : AbstractValidator<CreateInvoiceCommand>
{
    public CreateInvoiceValidator()
    {
        RuleFor(c => c.InvoiceType).IsInEnum();
        RuleFor(c => c.InvoiceDate).NotEmpty();
        RuleFor(c => c.CustomerName).MaximumLength(250);
        RuleForEach(c => c.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty().MaximumLength(500);
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.VatRate).InclusiveBetween(0, 100);
        });
    }
}

public class CreateInvoiceHandler : IRequestHandler<CreateInvoiceCommand, InvoiceDto>
{
    private readonly IFinanceDbContext _db;

    public CreateInvoiceHandler(IFinanceDbContext db) => _db = db;

    public async Task<InvoiceDto> Handle(CreateInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = Invoice.Create(request.InvoiceType, request.InvoiceDate,
            request.CustomerId, request.CustomerName, request.DueDate, request.Notes);

        foreach (var line in request.Lines ?? [])
            invoice.AddLine(Guid.NewGuid(), line.ProductId, line.Description, line.Quantity, line.UnitPrice, line.VatRate);

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync(cancellationToken);

        return InvoiceDto.From(invoice);
    }
}
