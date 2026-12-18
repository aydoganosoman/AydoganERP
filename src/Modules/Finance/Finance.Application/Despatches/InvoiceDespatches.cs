using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using FluentValidation;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Despatches;

/// <param name="Warnings">What to check on the draft before issuing it, such as lines left without a price.</param>
public record DespatchInvoiceResult(Guid InvoiceId, IReadOnlyList<string> Warnings);

/// <summary>Writes one sales invoice draft for the selected issued despatches of one receiver (faturalandır).</summary>
public record InvoiceDespatchesCommand(IReadOnlyList<Guid> Ids) : IRequest<DespatchInvoiceResult>, IFinanceRequest;

public class InvoiceDespatchesValidator : AbstractValidator<InvoiceDespatchesCommand>
{
    public InvoiceDespatchesValidator()
    {
        RuleFor(c => c.Ids).NotEmpty().WithMessage("Faturalandırılacak irsaliye seçin.");
        RuleFor(c => c.Ids)
            .Must(ids => ids is null || ids.Count <= DespatchInvoicing.MaxDespatches)
            .WithMessage($"Bir faturaya en fazla {DespatchInvoicing.MaxDespatches} irsaliye bağlanabilir.");
    }
}

public class InvoiceDespatchesHandler : IRequestHandler<InvoiceDespatchesCommand, DespatchInvoiceResult>
{
    private readonly IFinanceDbContext _db;
    private readonly IProductSalesTerms? _products;
    private readonly TimeProvider _time;

    public InvoiceDespatchesHandler(IFinanceDbContext db, IEnumerable<IProductSalesTerms> products, TimeProvider time)
    {
        _db = db;
        _products = products.FirstOrDefault();
        _time = time;
    }

    public async Task<DespatchInvoiceResult> Handle(InvoiceDespatchesCommand request, CancellationToken cancellationToken)
    {
        var ids = request.Ids.Distinct().ToList();
        var despatches = await _db.Despatches.Include(d => d.Lines).Where(d => ids.Contains(d.Id)).ToListAsync(cancellationToken);
        var missing = ids.FirstOrDefault(id => despatches.All(d => d.Id != id));
        if (missing != Guid.Empty)
        {
            throw new NotFoundException(nameof(Despatch), missing);
        }

        // Only lines without their own price are priced from the product card.
        var unpriced = despatches.SelectMany(d => d.Lines).Where(l => l.UnitPrice is null).ToList();
        var productIds = unpriced.Where(l => l.ProductId.HasValue).Select(l => l.ProductId!.Value).Distinct().ToList();
        var terms = await ReadTermsAsync(productIds, cancellationToken);

        var invoice = DespatchInvoicing.CreateInvoice(despatches, terms, _time.GetUtcNow().UtcDateTime);
        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync(cancellationToken);

        var warnings = new List<string>();
        var withoutPrice = unpriced
            .Where(l => l.ProductId is not { } id || !terms.ContainsKey(id))
            .Select(l => l.Description)
            .Distinct()
            .ToList();
        if (withoutPrice.Count > 0)
        {
            warnings.Add($"Fiyatı bulunamayan kalemler 0 fiyatla aktarıldı: {string.Join(", ", withoutPrice)}.");
        }

        return new DespatchInvoiceResult(invoice.Id, warnings);
    }

    /// <summary>
    /// Sales terms of the products, net of VAT. A price in another currency is not used: the draft is in lira.
    /// </summary>
    private async Task<Dictionary<Guid, ProductSalesTerms>> ReadTermsAsync(
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken
    )
    {
        if (_products is null || productIds.Count == 0)
        {
            return new Dictionary<Guid, ProductSalesTerms>();
        }

        var products = await _products.GetAsync(productIds, cancellationToken);
        return products
            .Where(p => p.Currency == "TRY")
            .ToDictionary(
                p => p.ProductId,
                p =>
                {
                    decimal WithoutVat(decimal price) =>
                        p.PriceIncludesVat
                            ? Math.Round(price * 100 / (100 + p.SalesVatRate), 4, MidpointRounding.AwayFromZero)
                            : price;

                    return new ProductSalesTerms(
                        WithoutVat(p.SalesPrice),
                        p.SalesVatRate,
                        p.VatExemptionCode,
                        p.UnitPrices?.ToDictionary(u => u.UnitCode, u => WithoutVat(u.SalesPrice))
                    );
                }
            );
    }
}

/// <summary>Frees the despatches billed on an invoice that is cancelled, so they can be billed again.</summary>
public static class DespatchInvoiceLinks
{
    public static async Task ReleaseAsync(IFinanceDbContext db, Guid invoiceId, CancellationToken cancellationToken)
    {
        var despatches = await db.Despatches.Where(d => d.InvoiceId == invoiceId).ToListAsync(cancellationToken);
        despatches.ForEach(d => d.ClearInvoice());
    }
}
