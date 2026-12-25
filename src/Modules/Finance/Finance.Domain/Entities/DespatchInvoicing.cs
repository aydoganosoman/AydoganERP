using BuildingBlocks.Domain.Common;
using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

/// <summary>A product card's sales terms, used for a despatch line that carries no price.</summary>
public sealed record ProductSalesTerms(
    decimal UnitPrice,
    decimal VatRate,
    string? VatExemptionCode,
    IReadOnlyDictionary<string, decimal>? UnitPrices = null
)
{
    /// <summary>The price for a line in the given unit: the unit's own price when the card has one, else the base price.</summary>
    public decimal PriceFor(string? unitCode) =>
        unitCode is not null && UnitPrices is not null && UnitPrices.TryGetValue(unitCode.Trim().ToUpperInvariant(), out var price)
            ? price
            : UnitPrice;
}

/// <summary>Bills issued despatches of one receiver on a single sales invoice draft.</summary>
public static class DespatchInvoicing
{
    /// <summary>The VAT rate of a line whose product is unknown; the draft is edited before it is issued.</summary>
    public const decimal DefaultVatRate = 20;

    /// <summary>As many as an invoice may refer to.</summary>
    public const int MaxDespatches = 50;

    /// <summary>
    /// Writes the draft and marks each despatch as billed on it. Every despatch must be issued, not yet billed, and
    /// for the same receiver (tax number). A line keeps its own price; one without takes its product's sales price
    /// and VAT, and is priced 0 when the product is unknown.
    /// </summary>
    public static Invoice CreateInvoice(
        IReadOnlyList<Despatch> despatches,
        IReadOnlyDictionary<Guid, ProductSalesTerms> products,
        DateTime invoiceDate
    )
    {
        Guard.Against(despatches.Count == 0, "Faturalandırılacak irsaliye seçin.");
        Guard.Against(despatches.Count > MaxDespatches, $"Bir faturaya en fazla {MaxDespatches} irsaliye bağlanabilir.");
        Guard.Against(despatches.Select(d => d.Id).Distinct().Count() != despatches.Count, "Aynı irsaliye iki kez seçilmiş.");
        foreach (var despatch in despatches)
        {
            Guard.Against(
                despatch.Status != DespatchStatus.Issued,
                "Yalnızca kesilmiş irsaliyeler faturalandırılabilir; taslakları önce kesin."
            );
            Guard.Against(despatch.InvoiceId.HasValue, $"{despatch.DocumentNumber} numaralı irsaliye zaten faturalandırılmış.");
        }

        Guard.Against(
            despatches.Select(d => d.Party.TaxNumber).Distinct().Count() > 1,
            "Seçili irsaliyeler aynı alıcıya (VKN/TCKN) ait olmalı."
        );

        var ordered = despatches.OrderBy(d => d.DespatchDate).ThenBy(d => d.DocumentNumber).ToList();
        var first = ordered[0];
        var customerId = ordered.Select(d => d.CustomerId).FirstOrDefault(id => id.HasValue);

        // The despatch was addressed to the receiver's e-despatch mailbox; the invoice's mailbox is chosen on it.
        var party = first.Party with
        {
            PkAlias = null
        };
        var distinctWarehouses = ordered.Select(d => d.WarehouseId).Distinct().ToList();
        var headerWarehouseId = distinctWarehouses.Count == 1 ? distinctWarehouses[0] : null;
        var invoice = Invoice.Create(
            InvoiceType.Outgoing,
            new InvoiceHeader(
                invoiceDate,
                customerId,
                party,
                DocumentType: EDocumentType.EInvoice,
                Scenario: InvoiceScenario.Basic,
                DespatchReferences: ordered
                    .Select(d => new DocumentReference(d.DocumentNumber!, TurkeyTime.FromUtc(d.DespatchDate).Date))
                    .ToList(),
                WarehouseId: headerWarehouseId
            )
        );

        invoice.ReplaceLines(
            ordered.SelectMany(d => d.Lines.OrderBy(l => l.LineNumber).Select(line => ToInvoiceLine(line, d.WarehouseId, products)))
        );

        foreach (var despatch in ordered)
        {
            despatch.MarkInvoiced(invoice.Id);
        }

        return invoice;
    }

    private static InvoiceLineData ToInvoiceLine(
        DespatchLine line,
        Guid? despatchWarehouseId,
        IReadOnlyDictionary<Guid, ProductSalesTerms> products)
    {
        var terms = line.ProductId is { } id ? products.GetValueOrDefault(id) : null;
        var vatRate = terms?.VatRate ?? DefaultVatRate;
        return new InvoiceLineData(
            line.ProductId,
            line.Description,
            line.Quantity,
            line.UnitPrice ?? terms?.PriceFor(line.UnitCode) ?? 0,
            vatRate,
            line.ProductCode,
            line.UnitCode,
            VatExemptionCode: vatRate == 0 ? terms?.VatExemptionCode : null,
            Barcode: line.Barcode,
            WarehouseId: line.WarehouseId ?? despatchWarehouseId
        );
    }
}
