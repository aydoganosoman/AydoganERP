using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations.Schema;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Domain.Enums;
using Finance.Domain.Events;

namespace Finance.Domain.Entities;

public static class CommercialReceiptPrefixes
{
    public static string For(CommercialReceiptType type, CommercialReceiptChannel channel) => (type, channel) switch
    {
        (CommercialReceiptType.Sales, CommercialReceiptChannel.RetailPos) => "PSF",
        (CommercialReceiptType.SalesReturn, CommercialReceiptChannel.RetailPos) => "PIF",
        (CommercialReceiptType.Sales, _) => "SF",
        (CommercialReceiptType.Purchase, _) => "AF",
        (CommercialReceiptType.SalesReturn, _) => "SIF",
        (CommercialReceiptType.PurchaseReturn, _) => "AIF",
        _ => "FIS"
    };
}

/// <summary>Editable header for a commercial or retail receipt. Type (sales/purchase/return) is fixed at creation.</summary>
public sealed record CommercialReceiptHeader(
    DateTime ReceiptDate,
    CommercialReceiptChannel Channel = CommercialReceiptChannel.Trade,
    PriceMode? PriceMode = null,
    Guid? CustomerId = null,
    string? CustomerName = null,
    string Currency = CurrencyCodes.Default,
    decimal ExchangeRate = 1,
    DateTime? DueDate = null,
    string? ExternalDocumentNumber = null,
    string? Notes = null,
    decimal? ReceiptDiscountRate = null,
    decimal? ReceiptDiscountAmount = null,
    decimal RoundingAmount = 0,
    TimeOnly? IssueTime = null,
    Guid? WarehouseId = null,
    Guid? ReferenceReceiptId = null,
    string? ReceiptNumber = null);

/// <summary>
/// Aggregate root for non-official commercial receipts (Alış/Satış Fişi) and retail POS receipts (Perakende Satış Fişi).
/// Kept separate from <see cref="Invoice"/> so official GİB documents and reports stay clean.
/// </summary>
public class CommercialReceipt : IBranchEntity, IClassifiedDocument, IEntity
{
    private readonly ConcurrentQueue<IDomainEvent> _domainEvents = new();

    [NotMapped]
    public IProducerConsumerCollection<IDomainEvent> DomainEvents => _domainEvents;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public string? ReceiptNumber { get; private set; }
    public string? ExternalDocumentNumber { get; private set; }
    public CommercialReceiptType ReceiptType { get; private set; }
    public CommercialReceiptChannel Channel { get; private set; }
    public CommercialReceiptStatus Status { get; private set; }
    public PriceMode PriceMode { get; private set; }

    public DateTime ReceiptDate { get; private set; }
    public TimeOnly? IssueTime { get; private set; }
    public DateTime? DueDate { get; private set; }

    public Guid? CustomerId { get; private set; }
    public string? CustomerName { get; private set; }
    public Guid? WarehouseId { get; private set; }

    public string Currency { get; private set; } = CurrencyCodes.Default;
    public decimal ExchangeRate { get; private set; }

    public decimal? ReceiptDiscountRate { get; private set; }
    public decimal ReceiptDiscountAmount { get; private set; }
    public decimal RoundingAmount { get; private set; }

    public decimal SubTotal { get; private set; }
    public decimal DiscountTotal { get; private set; }
    public decimal VatTotal { get; private set; }
    public decimal Total { get; private set; }
    public decimal PayableTotal { get; private set; }

    public decimal PaidAmount { get; private set; }
    public InvoicePaymentStatus PaymentStatus { get; private set; } = InvoicePaymentStatus.Unpaid;

    [NotMapped]
    public decimal RemainingAmount => Math.Max(0m, Round(PayableTotal - PaidAmount));

    public Guid? ConvertedInvoiceId { get; private set; }
    public DateTime? ConvertedAtUtc { get; private set; }
    public Guid? ReferenceReceiptId { get; private set; }
    public string? Notes { get; private set; }

    public Guid? CategoryId { get; private set; }
    public Guid? FolderId { get; private set; }
    public List<Guid> TagIds { get; private set; } = new();

    public DateTime? PostedAtUtc { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public List<CommercialReceiptLine> Lines { get; private set; } = new();
    public List<CommercialReceiptPayment> Payments { get; private set; } = new();

    [NotMapped]
    public bool IsPurchase => ReceiptType is CommercialReceiptType.Purchase or CommercialReceiptType.PurchaseReturn;

    [NotMapped]
    public bool IsReturn => ReceiptType is CommercialReceiptType.SalesReturn or CommercialReceiptType.PurchaseReturn;

    /// <summary>True when settling this receipt brings money IN (Sales, PurchaseReturn); false when money goes OUT.</summary>
    [NotMapped]
    public bool IsMoneyIn => ReceiptType is CommercialReceiptType.Sales or CommercialReceiptType.PurchaseReturn;

    private CommercialReceipt() { }

    public static CommercialReceipt Create(CommercialReceiptType type, CommercialReceiptHeader header)
    {
        Guard.Against(!Enum.IsDefined(type), "Bilinmeyen fiş türü.");
        var now = DateTime.UtcNow;
        var receipt = new CommercialReceipt
        {
            Id = Guid.NewGuid(),
            ReceiptType = type,
            Status = CommercialReceiptStatus.Draft,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        receipt.ApplyHeader(header);
        return receipt;
    }

    public void UpdateHeader(CommercialReceiptHeader header)
    {
        EnsureDraft();
        ApplyHeader(header);
        RecalculateTotals();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Classify(DocumentClassification classification)
    {
        var normalized = classification.Normalized();
        CategoryId = normalized.CategoryId;
        FolderId = normalized.FolderId;
        TagIds = normalized.TagIds!.ToList();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ReplaceLines(IEnumerable<CommercialReceiptLineData> lines)
    {
        EnsureDraft();
        Lines.Clear();
        var lineNumber = 1;
        foreach (var data in lines)
        {
            Lines.Add(new CommercialReceiptLine(Guid.NewGuid(), Id, lineNumber++, PriceMode, data));
        }

        RecalculateTotals();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void RecalculateTotals()
    {
        ShareOutReceiptDiscount();
        SubTotal = Lines.Sum(l => l.GrossAmount);
        DiscountTotal = Lines.Sum(l => l.DiscountAmount + l.ReceiptDiscountShare);
        VatTotal = Lines.Sum(l => l.VatAmount);
        Total = Lines.Sum(l => l.LineTotal);
        PayableTotal = Total + RoundingAmount;
        Guard.Against(PayableTotal < 0m, "Ödenecek toplam tutar negatif olamaz.");
        RecalculatePaymentStatus();
    }

    public void Post(string receiptNumber, DateTime postedAtUtc)
    {
        EnsureDraft();
        Guard.Against(string.IsNullOrWhiteSpace(receiptNumber), "Fiş numarası gerekli.");
        Guard.Against(Lines.Count == 0, "Fişte en az bir kalem olmalıdır.");

        ReceiptNumber = receiptNumber.Trim().ToUpperInvariant();
        Status = CommercialReceiptStatus.Posted;
        PostedAtUtc = ToUtc(postedAtUtc);
        UpdatedAtUtc = DateTime.UtcNow;
        _domainEvents.Enqueue(new CommercialReceiptPosted(this));
    }

    public void RecordPayment(CommercialReceiptPayment payment)
    {
        Guard.Against(Status != CommercialReceiptStatus.Posted, "Yalnızca onaylanmış fişe ödeme eklenebilir.");
        Guard.Against(payment.ReceiptId != Id, "Ödeme kaydı bu fişe ait değil.");
        Guard.Against(!string.Equals(payment.Currency, Currency, StringComparison.OrdinalIgnoreCase),
            $"Ödeme para birimi ({payment.Currency}) fiş para birimi ({Currency}) ile eşleşmelidir.");
        Guard.Against(payment.Amount > RemainingAmount,
            $"Ödeme tutarı ({payment.Amount}) fişin kalan tutarını ({RemainingAmount}) aşamaz.");

        Payments.Add(payment);
        PaidAmount = Round(PaidAmount + payment.Amount);
        RecalculatePaymentStatus();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void MarkConverted(Guid invoiceId, DateTime convertedAtUtc)
    {
        Guard.Against(Status != CommercialReceiptStatus.Posted, "Yalnızca onaylanmış fişler faturalandırılabilir.");
        Guard.Against(ConvertedInvoiceId.HasValue, $"{ReceiptNumber ?? Id.ToString()} numaralı fiş zaten faturalandırılmış.");
        Guard.Against(invoiceId == Guid.Empty, "Fatura kimliği boş olamaz.");

        ConvertedInvoiceId = invoiceId;
        ConvertedAtUtc = ToUtc(convertedAtUtc);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ClearConvertedInvoice()
    {
        ConvertedInvoiceId = null;
        ConvertedAtUtc = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Cancel(DateTime cancelledAtUtc, string? reason = null)
    {
        Guard.Against(Status == CommercialReceiptStatus.Cancelled, "Fiş zaten iptal edilmiş.");
        Guard.Against(ConvertedInvoiceId.HasValue,
            "Faturalandırılmış bir fiş iptal edilemez; önce bağlı taslak faturayı iptal edin.");

        var wasPosted = Status == CommercialReceiptStatus.Posted;
        Status = CommercialReceiptStatus.Cancelled;
        CancelledAtUtc = ToUtc(cancelledAtUtc);
        CancellationReason = Clean(reason);
        UpdatedAtUtc = DateTime.UtcNow;

        if (wasPosted)
        {
            _domainEvents.Enqueue(new CommercialReceiptCancelled(this));
        }
    }

    private void ApplyHeader(CommercialReceiptHeader header)
    {
        Guard.Against(!Enum.IsDefined(header.Channel), "Bilinmeyen fiş kanalı.");
        var priceMode = header.PriceMode ?? (header.Channel == CommercialReceiptChannel.RetailPos
            ? PriceMode.VatIncluded
            : PriceMode.VatExcluded);
        Guard.Against(!Enum.IsDefined(priceMode), "Bilinmeyen fiyat modu.");

        var currency = CurrencyCodes.Normalize(header.Currency);
        Guard.Against(header.ExchangeRate <= 0, "Döviz kuru pozitif olmalı.");
        Guard.Against(CurrencyCodes.IsLocal(currency) && header.ExchangeRate != 1,
            "Türk lirası fişin kuru 1'dir.");

        Guard.Against(header.ReceiptDiscountRate is < 0 or > 100, "Fiş altı iskonto oranı 0 ile 100 arasında olmalı.");
        Guard.Against(header.ReceiptDiscountAmount < 0, "Fiş altı iskonto tutarı negatif olamaz.");
        Guard.Against(Math.Abs(header.RoundingAmount) > 1, "Yuvarlama tutarı en fazla 1 olabilir.");
        Guard.Against(Math.Round(header.RoundingAmount, 2) != header.RoundingAmount,
            "Yuvarlama tutarı en fazla iki ondalık olabilir.");

        Channel = header.Channel;
        PriceMode = priceMode;
        ReceiptDate = ToUtc(header.ReceiptDate);
        IssueTime = header.IssueTime is { } time ? new TimeOnly(time.Hour, time.Minute, time.Second) : null;
        DueDate = header.DueDate.HasValue ? ToUtc(header.DueDate.Value.Date) : null;
        CustomerId = header.CustomerId;
        CustomerName = Clean(header.CustomerName) ?? (header.CustomerId is null ? "Perakende Müşteri" : null);
        WarehouseId = header.WarehouseId;
        Currency = currency;
        ExchangeRate = header.ExchangeRate;
        ExternalDocumentNumber = Clean(header.ExternalDocumentNumber);
        ReceiptNumber = Clean(header.ReceiptNumber)?.ToUpperInvariant();
        Notes = Clean(header.Notes);
        ReferenceReceiptId = header.ReferenceReceiptId;

        ReceiptDiscountRate = header.ReceiptDiscountRate is > 0 ? header.ReceiptDiscountRate : null;
        ReceiptDiscountAmount = ReceiptDiscountRate is null ? Round(header.ReceiptDiscountAmount ?? 0) : ReceiptDiscountAmount;
        RoundingAmount = header.RoundingAmount;
    }

    private void ShareOutReceiptDiscount()
    {
        var lineBase = Lines.Sum(l => l.DiscountedAmount);
        if (ReceiptDiscountRate is { } rate)
        {
            ReceiptDiscountAmount = Round(lineBase * rate / 100m);
        }

        Guard.Against(Lines.Count > 0 && ReceiptDiscountAmount > lineBase,
            "Fiş altı iskonto, kalemlerin iskontolu toplamını aşamaz.");

        if (ReceiptDiscountAmount == 0 || lineBase == 0)
        {
            Lines.ForEach(l => l.ApplyReceiptDiscount(0, PriceMode));
            return;
        }

        var largest = Lines.MaxBy(l => l.DiscountedAmount)!;
        var shared = 0m;
        foreach (var line in Lines.Where(l => l != largest))
        {
            var share = Round(ReceiptDiscountAmount * line.DiscountedAmount / lineBase);
            line.ApplyReceiptDiscount(share, PriceMode);
            shared += share;
        }

        largest.ApplyReceiptDiscount(ReceiptDiscountAmount - shared, PriceMode);
    }

    private void RecalculatePaymentStatus() =>
        PaymentStatus = PaidAmount <= 0m
            ? InvoicePaymentStatus.Unpaid
            : PaidAmount >= PayableTotal
                ? InvoicePaymentStatus.Paid
                : InvoicePaymentStatus.PartiallyPaid;

    private void EnsureDraft() =>
        Guard.Against(Status != CommercialReceiptStatus.Draft, "Yalnızca taslak fiş değiştirilebilir.");

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
