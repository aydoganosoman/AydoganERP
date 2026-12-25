using BuildingBlocks.Domain.Common;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace AydoganERP.Tests;

public class PaymentAllocationTests
{
    private static Invoice CreateIssuedIncomingInvoice(decimal total = 1000m)
    {
        var invoice = Invoice.Create(
            InvoiceType.Incoming,
            new InvoiceHeader(
                InvoiceDate: new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                CustomerId: Guid.NewGuid(),
                Party: new InvoiceParty("1234567890", "Test Tedarikçi", "Kadıköy", "Türkiye", "İstanbul", "Kadıköy", "Adres", null, null, null),
                DocumentType: EDocumentType.None,
                Currency: "TRY",
                ExchangeRate: 1m,
                DueDate: new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc)));

        invoice.AddLine(
            Guid.NewGuid(),
            new InvoiceLineData(null, "Hizmet", 1m, total, VatRate: 0m, UnitCode: "C62"));
        invoice.Issue("GIB2026000000001");
        return invoice;
    }

    [Fact]
    public void ApplyAndReleasePaymentAllocation_UpdatesPaidAmountAndStatus()
    {
        var invoice = CreateIssuedIncomingInvoice(1000m);
        Assert.Equal(InvoicePaymentStatus.Unpaid, invoice.PaymentStatus);
        Assert.Equal(0m, invoice.PaidAmount);
        Assert.Equal(1000m, invoice.RemainingAmount);

        invoice.ApplyPaymentAllocation(400m);
        Assert.Equal(InvoicePaymentStatus.PartiallyPaid, invoice.PaymentStatus);
        Assert.Equal(400m, invoice.PaidAmount);
        Assert.Equal(600m, invoice.RemainingAmount);

        invoice.ApplyPaymentAllocation(600m);
        Assert.Equal(InvoicePaymentStatus.Paid, invoice.PaymentStatus);
        Assert.Equal(1000m, invoice.PaidAmount);
        Assert.Equal(0m, invoice.RemainingAmount);

        invoice.ReleasePaymentAllocation(600m);
        Assert.Equal(InvoicePaymentStatus.PartiallyPaid, invoice.PaymentStatus);
        Assert.Equal(400m, invoice.PaidAmount);
        Assert.Equal(600m, invoice.RemainingAmount);

        invoice.ReleasePaymentAllocation(400m);
        Assert.Equal(InvoicePaymentStatus.Unpaid, invoice.PaymentStatus);
        Assert.Equal(0m, invoice.PaidAmount);
        Assert.Equal(1000m, invoice.RemainingAmount);
    }

    [Fact]
    public void ApplyPaymentAllocation_RejectsOverAllocationAndNonPositiveAmounts()
    {
        var invoice = CreateIssuedIncomingInvoice(500m);
        Assert.Throws<DomainException>(() => invoice.ApplyPaymentAllocation(0m));
        Assert.Throws<DomainException>(() => invoice.ApplyPaymentAllocation(-10m));
        Assert.Throws<DomainException>(() => invoice.ApplyPaymentAllocation(500.01m));

        invoice.ApplyPaymentAllocation(300m);
        Assert.Throws<DomainException>(() => invoice.ApplyPaymentAllocation(200.01m));
    }

    [Fact]
    public void ApplyPaymentAllocation_RejectsDraftAndCancelledInvoices()
    {
        var draft = Invoice.Create(
            InvoiceType.Incoming,
            new InvoiceHeader(
                InvoiceDate: new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                CustomerId: Guid.NewGuid(),
                Party: new InvoiceParty("1234567890", "Test", "VD", "Türkiye", "İstanbul", "Kadıköy", "Adres", null, null, null)));
        draft.AddLine(Guid.NewGuid(), new InvoiceLineData(null, "Kalem", 1m, 100m, VatRate: 0m, UnitCode: "C62"));

        Assert.Throws<DomainException>(() => draft.ApplyPaymentAllocation(50m));

        draft.Issue("GIB2026000000002");
        draft.Cancel();
        Assert.Throws<DomainException>(() => draft.ApplyPaymentAllocation(50m));
    }

    [Fact]
    public void ReleasePaymentAllocation_RejectsInvalidAmounts()
    {
        var invoice = CreateIssuedIncomingInvoice(500m);
        Assert.Throws<DomainException>(() => invoice.ReleasePaymentAllocation(0m));
        Assert.Throws<DomainException>(() => invoice.ReleasePaymentAllocation(-5m));
        Assert.Throws<DomainException>(() => invoice.ReleasePaymentAllocation(1m));

        invoice.ApplyPaymentAllocation(200m);
        Assert.Throws<DomainException>(() => invoice.ReleasePaymentAllocation(200.01m));
    }

    [Fact]
    public void PaymentAllocation_Create_ValidatesAndNormalizesCurrency()
    {
        var invoiceId = Guid.NewGuid();
        var txId = Guid.NewGuid();
        var allocation = PaymentAllocation.Create(invoiceId, txId, 125.456m, "try");

        Assert.Equal(invoiceId, allocation.InvoiceId);
        Assert.Equal(txId, allocation.TransactionId);
        Assert.Equal(125.46m, allocation.AllocatedAmount);
        Assert.Equal("TRY", allocation.Currency);

        Assert.Throws<DomainException>(() => PaymentAllocation.Create(Guid.Empty, txId, 10m, "TRY"));
        Assert.Throws<DomainException>(() => PaymentAllocation.Create(invoiceId, Guid.Empty, 10m, "TRY"));
        Assert.Throws<DomainException>(() => PaymentAllocation.Create(invoiceId, txId, 0m, "TRY"));
        Assert.Throws<DomainException>(() => PaymentAllocation.Create(invoiceId, txId, -10m, "TRY"));
    }
}
