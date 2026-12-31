using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Orders.Contracts.Enums;
using Orders.Domain.Enums;

namespace Orders.Domain.Entities;

public class Quote : IBranchEntity
{
    public const int DocumentNumberMaxLength = 64;
    public const int ProspectNameMaxLength = 200;
    public const int ProspectTaxNumberMaxLength = 20;
    public const int ProspectPhoneMaxLength = 30;
    public const int ProspectEmailMaxLength = 150;
    public const int ProspectAddressMaxLength = 500;
    public const int NotesMaxLength = 1000;
    public const int RejectionReasonMaxLength = 500;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public string DocumentNumber { get; private set; } = string.Empty;
    public OrderDirection Direction { get; private set; }
    public QuoteStatus Status { get; private set; }
    public int RevisionNo { get; private set; } = 1;
    public DateTime QuoteDate { get; private set; }
    public DateTime? ValidUntil { get; private set; }
    public Guid? CustomerId { get; private set; }
    public string? ProspectName { get; private set; }
    public string? ProspectTaxNumber { get; private set; }
    public string? ProspectPhone { get; private set; }
    public string? ProspectEmail { get; private set; }
    public string? ProspectAddress { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public decimal ExchangeRate { get; private set; } = 1m;
    public string? Notes { get; private set; }
    public decimal SubTotal { get; private set; }
    public decimal DiscountTotal { get; private set; }
    public decimal VatTotal { get; private set; }
    public decimal GrandTotal { get; private set; }
    public Guid? ApprovalRequestId { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public string? RejectionReason { get; private set; }
    public Guid? ConvertedOrderId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public List<QuoteLine> Lines { get; private set; } = [];

    private Quote() { }

    public static Quote Create(
        Guid id,
        Guid tenantId,
        Guid companyId,
        Guid branchId,
        string documentNumber,
        OrderDirection direction,
        DateTime quoteDate,
        DateTime? validUntil,
        Guid? customerId,
        string? prospectName,
        string? prospectTaxNumber,
        string? prospectPhone,
        string? prospectEmail,
        string? prospectAddress,
        string currency,
        decimal exchangeRate,
        string? notes,
        IEnumerable<OrderLineSpec> lines,
        DateTime nowUtc)
    {
        Guard.Against(!Enum.IsDefined(direction), "Geçersiz teklif yönü.");

        var number = documentNumber?.Trim() ?? string.Empty;
        Guard.Against(string.IsNullOrWhiteSpace(number), "Teklif numarası zorunludur.");
        Guard.Against(number.Length > DocumentNumberMaxLength, $"Teklif numarası en fazla {DocumentNumberMaxLength} karakter olabilir.");

        var quote = new Quote
        {
            Id = id == Guid.Empty ? Guid.NewGuid() : id,
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = branchId,
            DocumentNumber = number,
            Direction = direction,
            Status = QuoteStatus.Draft,
            RevisionNo = 1,
            CreatedAtUtc = nowUtc
        };

        quote.ApplyDetails(
            quoteDate,
            validUntil,
            customerId,
            prospectName,
            prospectTaxNumber,
            prospectPhone,
            prospectEmail,
            prospectAddress,
            currency,
            exchangeRate,
            notes);
        quote.ReplaceLines(lines, nowUtc);
        quote.UpdatedAtUtc = null;

        return quote;
    }

    public void Update(
        DateTime quoteDate,
        DateTime? validUntil,
        Guid? customerId,
        string? prospectName,
        string? prospectTaxNumber,
        string? prospectPhone,
        string? prospectEmail,
        string? prospectAddress,
        string currency,
        decimal exchangeRate,
        string? notes,
        IEnumerable<OrderLineSpec> lines,
        DateTime nowUtc)
    {
        Guard.Against(
            Status is not (QuoteStatus.Draft or QuoteStatus.Rejected),
            "Yalnızca taslak veya reddedilmiş teklifler güncellenebilir.");

        ApplyDetails(
            quoteDate,
            validUntil,
            customerId,
            prospectName,
            prospectTaxNumber,
            prospectPhone,
            prospectEmail,
            prospectAddress,
            currency,
            exchangeRate,
            notes);
        ReplaceLines(lines, nowUtc);
        UpdatedAtUtc = nowUtc;
    }

    public void ReplaceLines(IEnumerable<OrderLineSpec> specs, DateTime nowUtc)
    {
        var list = specs?.ToList() ?? [];
        Lines.Clear();

        for (var i = 0; i < list.Count; i++)
        {
            Lines.Add(QuoteLine.Create(Guid.NewGuid(), TenantId, CompanyId, BranchId, Id, i + 1, list[i]));
        }

        RecalculateTotals();
        UpdatedAtUtc = nowUtc;
    }

    public void SubmitForApproval(Guid approvalRequestId, DateTime nowUtc)
    {
        Guard.Against(
            Status is not (QuoteStatus.Draft or QuoteStatus.Rejected),
            "Yalnızca taslak veya reddedilmiş teklifler onaya gönderilebilir.");
        Guard.Against(Lines.Count == 0, "Onaya göndermek için en az bir teklif satırı bulunmalıdır.");
        Guard.Against(approvalRequestId == Guid.Empty, "Onay talebi kimliği zorunludur.");

        Status = QuoteStatus.PendingApproval;
        ApprovalRequestId = approvalRequestId;
        RejectionReason = null;
        UpdatedAtUtc = nowUtc;
    }

    public void MarkApproved(Guid byUserId, DateTime nowUtc)
    {
        Guard.Against(Status != QuoteStatus.PendingApproval, "Yalnızca onay bekleyen teklifler onaylanabilir.");
        Guard.Against(byUserId == Guid.Empty, "Onaylayan kullanıcı kimliği zorunludur.");

        Status = QuoteStatus.Approved;
        ApprovedAtUtc = nowUtc;
        ApprovedByUserId = byUserId;
        RejectionReason = null;
        UpdatedAtUtc = nowUtc;
    }

    public void MarkRejected(string? reason, DateTime nowUtc)
    {
        Guard.Against(Status != QuoteStatus.PendingApproval, "Yalnızca onay bekleyen teklifler reddedilebilir.");
        var trimmed = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        Guard.Against(
            trimmed is not null && trimmed.Length > RejectionReasonMaxLength,
            $"Red gerekçesi en fazla {RejectionReasonMaxLength} karakter olabilir.");

        Status = QuoteStatus.Rejected;
        RejectionReason = trimmed;
        UpdatedAtUtc = nowUtc;
    }

    public void MarkCustomerAccepted(DateTime nowUtc)
    {
        Guard.Against(
            Status is not (QuoteStatus.Approved or QuoteStatus.Sent),
            "Yalnızca onaylanmış veya gönderilmiş teklifler müşteri tarafından kabul edildi olarak işaretlenebilir.");

        Status = QuoteStatus.CustomerAccepted;
        UpdatedAtUtc = nowUtc;
    }

    public void MarkConverted(Guid orderId, DateTime nowUtc)
    {
        Guard.Against(
            Status is not (QuoteStatus.Approved or QuoteStatus.CustomerAccepted),
            "Yalnızca onaylanmış teklifler siparişe dönüştürülebilir.");
        Guard.Against(orderId == Guid.Empty, "Dönüştürülen sipariş kimliği zorunludur.");

        Status = QuoteStatus.Converted;
        ConvertedOrderId = orderId;
        UpdatedAtUtc = nowUtc;
    }

    public void Cancel(DateTime nowUtc)
    {
        Guard.Against(
            Status is QuoteStatus.Converted or QuoteStatus.Cancelled,
            "Dönüştürülmüş veya zaten iptal edilmiş teklifler iptal edilemez.");

        Status = QuoteStatus.Cancelled;
        UpdatedAtUtc = nowUtc;
    }

    private void ApplyDetails(
        DateTime quoteDate,
        DateTime? validUntil,
        Guid? customerId,
        string? prospectName,
        string? prospectTaxNumber,
        string? prospectPhone,
        string? prospectEmail,
        string? prospectAddress,
        string currency,
        decimal exchangeRate,
        string? notes)
    {
        var normalizedCustomerId = customerId is { } cid && cid != Guid.Empty ? cid : (Guid?)null;
        var trimmedProspectName = string.IsNullOrWhiteSpace(prospectName) ? null : prospectName.Trim();

        Guard.Against(
            !normalizedCustomerId.HasValue && string.IsNullOrWhiteSpace(trimmedProspectName),
            "Cari veya serbest müşteri adı belirtilmelidir.");
        Guard.Against(
            trimmedProspectName is not null && trimmedProspectName.Length > ProspectNameMaxLength,
            $"Serbest müşteri adı en fazla {ProspectNameMaxLength} karakter olabilir.");

        var trimmedTax = TrimOptional(prospectTaxNumber, ProspectTaxNumberMaxLength, "Vergi numarası");
        var trimmedPhone = TrimOptional(prospectPhone, ProspectPhoneMaxLength, "Telefon");
        var trimmedEmail = TrimOptional(prospectEmail, ProspectEmailMaxLength, "E-posta");
        var trimmedAddress = TrimOptional(prospectAddress, ProspectAddressMaxLength, "Adres");
        var trimmedNotes = TrimOptional(notes, NotesMaxLength, "Notlar");

        var normalizedCurrency = CurrencyCodes.Normalize(currency);
        Guard.Against(exchangeRate <= 0, "Döviz kuru sıfırdan büyük olmalıdır.");
        Guard.Against(validUntil.HasValue && validUntil.Value.Date < quoteDate.Date, "Geçerlilik tarihi teklif tarihinden önce olamaz.");

        QuoteDate = quoteDate;
        ValidUntil = validUntil;
        CustomerId = normalizedCustomerId;
        ProspectName = trimmedProspectName;
        ProspectTaxNumber = trimmedTax;
        ProspectPhone = trimmedPhone;
        ProspectEmail = trimmedEmail;
        ProspectAddress = trimmedAddress;
        Currency = normalizedCurrency;
        ExchangeRate = decimal.Round(exchangeRate, 6, MidpointRounding.AwayFromZero);
        Notes = trimmedNotes;
    }

    private void RecalculateTotals()
    {
        SubTotal = Lines.Sum(l => l.LineSubTotal);
        DiscountTotal = Lines.Sum(l => l.LineDiscountAmount);
        VatTotal = Lines.Sum(l => l.LineVatAmount);
        GrandTotal = SubTotal - DiscountTotal + VatTotal;
    }

    private static string? TrimOptional(string? value, int maxLength, string fieldLabel)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        Guard.Against(trimmed.Length > maxLength, $"{fieldLabel} en fazla {maxLength} karakter olabilir.");
        return trimmed;
    }
}
