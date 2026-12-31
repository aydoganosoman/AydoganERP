using BuildingBlocks.Domain.Common;
using Finance.Contracts;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Finance.Infrastructure.Services;

/// <summary>Converts order payloads into draft Finance invoices and despatches.</summary>
public sealed class OrderDocumentConverter(FinanceDbContext db) : IOrderDocumentConverter
{
    public async Task<CreatedDocumentResult> CreateDraftInvoiceFromOrdersAsync(
        CreateInvoiceFromOrdersInput input,
        CancellationToken ct = default)
    {
        Guard.Against(input.Lines.Count == 0, "Fatura oluşturmak için en az bir satır gereklidir.");

        var currency = CurrencyCodes.Normalize(input.Currency);
        var exchangeRate = CurrencyCodes.IsLocal(currency) ? 1m : input.ExchangeRate;
        var orderNumber = string.IsNullOrWhiteSpace(input.OrderNumber) ? null : input.OrderNumber.Trim();
        DateTime? orderDate = orderNumber is null ? null : input.OrderDate ?? input.InvoiceDate;

        var party = new InvoiceParty(
            input.Party.TaxNumber,
            input.Party.Name,
            input.Party.TaxOffice,
            Country: null,
            input.Party.City,
            input.Party.District,
            input.Party.Address,
            input.Party.Email,
            input.Party.Phone,
            PkAlias: null);

        var header = new InvoiceHeader(
            InvoiceDate: input.InvoiceDate,
            CustomerId: input.CustomerId,
            Party: party,
            DocumentType: EDocumentType.None,
            Scenario: null,
            Kind: InvoiceKind.Sale,
            Currency: currency,
            ExchangeRate: exchangeRate,
            DueDate: null,
            Notes: input.Notes,
            OrderNumber: orderNumber,
            OrderDate: orderDate,
            WarehouseId: input.WarehouseId);

        var invoiceType = input.IsPurchase ? InvoiceType.Incoming : InvoiceType.Outgoing;
        var invoice = Invoice.Create(invoiceType, header);
        invoice.ReplaceLines(input.Lines.Select(l => new InvoiceLineData(
            ProductId: l.ProductId,
            Description: l.Description,
            Quantity: l.Quantity,
            UnitPrice: l.UnitPrice,
            VatRate: l.VatRate,
            ProductCode: l.ProductCode,
            UnitCode: l.UnitCode,
            DiscountRate: l.DiscountRate,
            WarehouseId: l.WarehouseId ?? input.WarehouseId)));

        await InTransactionAsync(async () =>
        {
            db.Invoices.Add(invoice);
            await db.SaveChangesAsync(ct);
        }, ct);

        return new CreatedDocumentResult(invoice.Id, invoice.DocumentNumber);
    }

    public async Task<CreatedDocumentResult> CreateDraftDespatchFromOrdersAsync(
        CreateDespatchFromOrdersInput input,
        CancellationToken ct = default)
    {
        Guard.Against(input.Lines.Count == 0, "İrsaliye oluşturmak için en az bir satır gereklidir.");

        var party = new InvoiceParty(
            input.Party.TaxNumber,
            input.Party.Name,
            input.Party.TaxOffice,
            Country: null,
            input.Party.City,
            input.Party.District,
            input.Party.Address,
            input.Party.Email,
            input.Party.Phone,
            PkAlias: null);

        var header = new DespatchHeader(
            DespatchDate: input.DespatchDate,
            ShipmentDate: input.DespatchDate,
            CustomerId: input.CustomerId,
            Party: party,
            Transport: DespatchTransport.Empty,
            DeliveryAddress: null,
            Notes: input.Notes,
            DeliveryPostalCode: null,
            DeliveryBranchId: null,
            WarehouseId: input.WarehouseId);

        var despatch = Despatch.Create(header);
        despatch.ReplaceLines(input.Lines.Select(l => new DespatchLineData(
            ProductId: l.ProductId,
            Description: l.Description,
            Quantity: l.Quantity,
            UnitCode: l.UnitCode,
            ProductCode: l.ProductCode,
            UnitPrice: l.UnitPrice,
            Barcode: null,
            WarehouseId: l.WarehouseId ?? input.WarehouseId)));

        await InTransactionAsync(async () =>
        {
            db.Despatches.Add(despatch);
            await db.SaveChangesAsync(ct);
        }, ct);

        return new CreatedDocumentResult(despatch.Id, despatch.DocumentNumber);
    }

    private async Task InTransactionAsync(Func<Task> work, CancellationToken ct)
    {
        var ownTransaction = db.Database.IsRelational() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(ct)
            : null;
        try
        {
            await work();
            if (ownTransaction is not null)
            {
                await ownTransaction.CommitAsync(ct);
            }
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }
}
