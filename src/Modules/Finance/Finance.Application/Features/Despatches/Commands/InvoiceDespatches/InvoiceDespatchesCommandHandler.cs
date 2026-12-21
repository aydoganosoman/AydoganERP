using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Despatches.Dtos;
using Finance.Domain.Entities;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Despatches.Commands.InvoiceDespatches;

public class InvoiceDespatchesCommandHandler : ICommandHandler<InvoiceDespatchesCommand, DespatchInvoiceResult>
{
    private readonly IFinanceDbContext _db;
    private readonly IProductSalesTerms? _products;
    private readonly TimeProvider _time;

    public InvoiceDespatchesCommandHandler(IFinanceDbContext db, IEnumerable<IProductSalesTerms> products, TimeProvider time)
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
