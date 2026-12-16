using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Models;
using Finance.Domain.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Invoices;

public record UpdateInvoiceCommand(
    Guid Id,
    DateTime InvoiceDate,
    Guid? CustomerId = null,
    string? CustomerName = null,
    DateTime? DueDate = null,
    string? Notes = null,
    IReadOnlyList<InvoiceLineItem>? Lines = null)
    : IRequest<InvoiceDto>, IFinanceRequest;

public class UpdateInvoiceValidator : AbstractValidator<UpdateInvoiceCommand>
{
    public UpdateInvoiceValidator()
    {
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

public class UpdateInvoiceHandler : IRequestHandler<UpdateInvoiceCommand, InvoiceDto>
{
    private readonly IFinanceDbContext _db;

    public UpdateInvoiceHandler(IFinanceDbContext db) => _db = db;

    public async Task<InvoiceDto> Handle(UpdateInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await _db.Invoices
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);

        invoice.UpdateDetails(request.InvoiceDate, request.CustomerId,
            request.CustomerName, request.DueDate, request.Notes);

        foreach (var existingLine in invoice.Lines.ToList())
            invoice.RemoveLine(existingLine.Id);

        foreach (var line in request.Lines ?? [])
            invoice.AddLine(Guid.NewGuid(), line.ProductId, line.Description, line.Quantity, line.UnitPrice, line.VatRate);

        await _db.SaveChangesAsync(cancellationToken);
        return InvoiceDto.From(invoice);
    }
}
