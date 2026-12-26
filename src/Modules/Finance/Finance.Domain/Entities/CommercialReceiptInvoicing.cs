using BuildingBlocks.Domain.Common;
using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

/// <summary>Converts one or more posted commercial/retail receipts into a single official invoice draft.</summary>
public static class CommercialReceiptInvoicing
{
    public const int MaxReceipts = 50;

    public static Invoice CreateInvoice(
        IReadOnlyList<CommercialReceipt> receipts,
        InvoiceParty party,
        Guid? customerId,
        EDocumentType documentType,
        InvoiceScenario? scenario,
        DateTime invoiceDate,
        string? returnInvoiceNumber = null,
        DateTime? returnInvoiceDate = null)
    {
        Guard.Against(receipts.Count == 0, "Faturalandırılacak fiş seçin.");
        Guard.Against(receipts.Count > MaxReceipts, $"Bir faturaya en fazla {MaxReceipts} fiş bağlanabilir.");
        Guard.Against(receipts.Select(r => r.Id).Distinct().Count() != receipts.Count, "Aynı fiş iki kez seçilmiş.");

        foreach (var receipt in receipts)
        {
            Guard.Against(
                receipt.Status != CommercialReceiptStatus.Posted,
                "Yalnızca onaylanmış fişler faturalandırılabilir; taslakları önce onaylayın.");
            Guard.Against(
                receipt.ConvertedInvoiceId.HasValue,
                $"{receipt.ReceiptNumber ?? receipt.Id.ToString()} numaralı fiş zaten faturalandırılmış.");
        }

        Guard.Against(
            receipts.Select(r => r.ReceiptType).Distinct().Count() > 1,
            "Seçili fişler aynı türde olmalıdır.");
        Guard.Against(
            receipts.Select(r => r.Currency).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1,
            "Seçili fişler aynı para biriminde olmalıdır.");

        var distinctCustomers = receipts.Select(r => r.CustomerId).Distinct().ToList();
        Guard.Against(distinctCustomers.Count > 1, "Seçili fişler aynı cariye ait olmalıdır.");

        var ordered = receipts.OrderBy(r => r.ReceiptDate).ThenBy(r => r.ReceiptNumber).ToList();
        var first = ordered[0];
        var (invoiceType, kind) = MapDocumentKind(first.ReceiptType);
        var resolvedCustomerId = distinctCustomers[0] ?? customerId;

        var distinctWarehouses = ordered.Select(r => r.WarehouseId).Distinct().ToList();
        var headerWarehouseId = distinctWarehouses.Count == 1 ? distinctWarehouses[0] : null;
        var roundingTotal = Math.Round(ordered.Sum(r => r.RoundingAmount), 2, MidpointRounding.AwayFromZero);

        var noteRefs = string.Join(", ", ordered.Select(r => r.ReceiptNumber ?? r.Id.ToString()));
        var invoice = Invoice.Create(
            invoiceType,
            new InvoiceHeader(
                InvoiceDate: invoiceDate,
                CustomerId: resolvedCustomerId,
                Party: party,
                DocumentType: documentType,
                Scenario: scenario,
                Kind: kind,
                Currency: first.Currency,
                ExchangeRate: first.ExchangeRate,
                Notes: $"Fişten faturalandırıldı: {noteRefs}",
                ReturnInvoiceNumber: returnInvoiceNumber,
                ReturnInvoiceDate: returnInvoiceDate,
                RoundingAmount: Math.Abs(roundingTotal) <= 1m ? roundingTotal : 0m,
                WarehouseId: headerWarehouseId));

        invoice.ReplaceLines(
            ordered.SelectMany(r => r.Lines.OrderBy(l => l.LineNumber).Select(line => ToInvoiceLine(r, line))));

        foreach (var receipt in ordered)
        {
            receipt.MarkConverted(invoice.Id, invoiceDate);
        }

        return invoice;
    }

    /// <summary>Matches StockDocumentConsumer's Turkish e-Fatura convention.</summary>
    public static (InvoiceType InvoiceType, InvoiceKind Kind) MapDocumentKind(CommercialReceiptType receiptType) => receiptType switch
    {
        CommercialReceiptType.Sales => (InvoiceType.Outgoing, InvoiceKind.Sale),
        CommercialReceiptType.Purchase => (InvoiceType.Incoming, InvoiceKind.Sale),
        CommercialReceiptType.SalesReturn => (InvoiceType.Incoming, InvoiceKind.Return),
        CommercialReceiptType.PurchaseReturn => (InvoiceType.Outgoing, InvoiceKind.Return),
        _ => throw new DomainException($"Desteklenmeyen fiş türü: {receiptType}.")
    };

    private static InvoiceLineData ToInvoiceLine(CommercialReceipt receipt, CommercialReceiptLine line)
    {
        // Use net unit price with no discounts so VAT-included prices and header discount shares translate cleanly
        // into the official VAT-excluded Invoice line without double-applying discounts.
        var useOriginalPricing = receipt.PriceMode == PriceMode.VatExcluded
            && line.ReceiptDiscountShare == 0m
            && line.Discounts.Count == 0;

        var unitPrice = useOriginalPricing ? line.UnitPrice : line.EffectiveNetUnitPrice(receipt.PriceMode);

        return new InvoiceLineData(
            ProductId: line.ProductId,
            Description: line.Description,
            Quantity: line.Quantity,
            UnitPrice: unitPrice,
            VatRate: line.VatRate,
            ProductCode: line.ProductCode,
            UnitCode: line.UnitCode,
            Note: line.Note,
            Barcode: line.Barcode,
            WarehouseId: line.WarehouseId ?? receipt.WarehouseId);
    }
}
