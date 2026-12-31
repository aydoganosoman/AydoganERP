using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Orders.Contracts.Enums;
using Orders.Domain.Enums;

namespace Orders.Domain.Entities;

public class Order : IBranchEntity
{
    public const int DocumentNumberMaxLength = 64;
    public const int ProspectNameMaxLength = 200;
    public const int ProspectTaxNumberMaxLength = 20;
    public const int ProspectPhoneMaxLength = 30;
    public const int ProspectEmailMaxLength = 150;
    public const int ProspectAddressMaxLength = 500;
    public const int ExternalOrderIdMaxLength = 100;
    public const int ExternalOrderNumberMaxLength = 100;
    public const int CargoCompanyMaxLength = 100;
    public const int CargoTrackingNumberMaxLength = 100;
    public const int ShippingAddressMaxLength = 500;
    public const int NotesMaxLength = 1000;
    public const int RejectionReasonMaxLength = 500;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public string DocumentNumber { get; private set; } = string.Empty;
    public OrderDirection Direction { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTime OrderDate { get; private set; }
    public DateTime? ExpectedDeliveryDate { get; private set; }
    public Guid? SourceQuoteId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public string? ProspectName { get; private set; }
    public string? ProspectTaxNumber { get; private set; }
    public string? ProspectPhone { get; private set; }
    public string? ProspectEmail { get; private set; }
    public string? ProspectAddress { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public decimal ExchangeRate { get; private set; } = 1m;
    public Guid? WarehouseId { get; private set; }
    public bool ReserveStockOnApproval { get; private set; }
    public bool IsStockReserved { get; private set; }
    public OrderSourceChannel SourceChannel { get; private set; }
    public string? ExternalOrderId { get; private set; }
    public string? ExternalOrderNumber { get; private set; }
    public Guid? IntegrationConnectionId { get; private set; }
    public string? CargoCompany { get; private set; }
    public string? CargoTrackingNumber { get; private set; }
    public string? ShippingAddress { get; private set; }
    public string? Notes { get; private set; }
    public decimal SubTotal { get; private set; }
    public decimal DiscountTotal { get; private set; }
    public decimal VatTotal { get; private set; }
    public decimal GrandTotal { get; private set; }
    public Guid? ApprovalRequestId { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public List<OrderLine> Lines { get; private set; } = [];

    private Order() { }

    public static Order Create(
        Guid id,
        Guid tenantId,
        Guid companyId,
        Guid branchId,
        string documentNumber,
        OrderDirection direction,
        DateTime orderDate,
        DateTime? expectedDeliveryDate,
        Guid? sourceQuoteId,
        Guid? customerId,
        string? prospectName,
        string? prospectTaxNumber,
        string? prospectPhone,
        string? prospectEmail,
        string? prospectAddress,
        string currency,
        decimal exchangeRate,
        Guid? warehouseId,
        bool reserveStockOnApproval,
        OrderSourceChannel sourceChannel,
        string? externalOrderId,
        string? externalOrderNumber,
        Guid? integrationConnectionId,
        string? cargoCompany,
        string? cargoTrackingNumber,
        string? shippingAddress,
        string? notes,
        IEnumerable<OrderLineSpec> lines,
        DateTime nowUtc)
    {
        Guard.Against(!Enum.IsDefined(direction), "Geçersiz sipariş yönü.");
        Guard.Against(!Enum.IsDefined(sourceChannel), "Geçersiz sipariş kaynak kanalı.");

        var number = documentNumber?.Trim() ?? string.Empty;
        Guard.Against(string.IsNullOrWhiteSpace(number), "Sipariş numarası zorunludur.");
        Guard.Against(number.Length > DocumentNumberMaxLength, $"Sipariş numarası en fazla {DocumentNumberMaxLength} karakter olabilir.");

        var order = new Order
        {
            Id = id == Guid.Empty ? Guid.NewGuid() : id,
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = branchId,
            DocumentNumber = number,
            Direction = direction,
            Status = OrderStatus.Draft,
            SourceQuoteId = sourceQuoteId is { } qid && qid != Guid.Empty ? qid : null,
            SourceChannel = sourceChannel,
            CreatedAtUtc = nowUtc
        };

        order.ApplyDetails(
            orderDate,
            expectedDeliveryDate,
            customerId,
            prospectName,
            prospectTaxNumber,
            prospectPhone,
            prospectEmail,
            prospectAddress,
            currency,
            exchangeRate,
            warehouseId,
            reserveStockOnApproval,
            externalOrderId,
            externalOrderNumber,
            integrationConnectionId,
            cargoCompany,
            cargoTrackingNumber,
            shippingAddress,
            notes);
        order.ReplaceLines(lines, nowUtc);
        order.UpdatedAtUtc = null;

        return order;
    }

    public void Update(
        DateTime orderDate,
        DateTime? expectedDeliveryDate,
        Guid? customerId,
        string? prospectName,
        string? prospectTaxNumber,
        string? prospectPhone,
        string? prospectEmail,
        string? prospectAddress,
        string currency,
        decimal exchangeRate,
        Guid? warehouseId,
        bool reserveStockOnApproval,
        string? externalOrderId,
        string? externalOrderNumber,
        Guid? integrationConnectionId,
        string? cargoCompany,
        string? cargoTrackingNumber,
        string? shippingAddress,
        string? notes,
        IEnumerable<OrderLineSpec> lines,
        DateTime nowUtc)
    {
        Guard.Against(
            Status is not (OrderStatus.Draft or OrderStatus.Rejected),
            "Yalnızca taslak veya reddedilmiş siparişler güncellenebilir.");

        ApplyDetails(
            orderDate,
            expectedDeliveryDate,
            customerId,
            prospectName,
            prospectTaxNumber,
            prospectPhone,
            prospectEmail,
            prospectAddress,
            currency,
            exchangeRate,
            warehouseId,
            reserveStockOnApproval,
            externalOrderId,
            externalOrderNumber,
            integrationConnectionId,
            cargoCompany,
            cargoTrackingNumber,
            shippingAddress,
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
            Lines.Add(OrderLine.Create(Guid.NewGuid(), TenantId, CompanyId, BranchId, Id, i + 1, list[i]));
        }

        RecalculateTotals();
        UpdatedAtUtc = nowUtc;
    }

    public void SubmitForApproval(Guid approvalRequestId, DateTime nowUtc)
    {
        Guard.Against(
            Status is not (OrderStatus.Draft or OrderStatus.Rejected),
            "Yalnızca taslak veya reddedilmiş siparişler onaya gönderilebilir.");
        Guard.Against(Lines.Count == 0, "Onaya göndermek için en az bir sipariş satırı bulunmalıdır.");
        Guard.Against(approvalRequestId == Guid.Empty, "Onay talebi kimliği zorunludur.");

        Status = OrderStatus.PendingApproval;
        ApprovalRequestId = approvalRequestId;
        RejectionReason = null;
        UpdatedAtUtc = nowUtc;
    }

    public void MarkApproved(Guid byUserId, DateTime nowUtc)
    {
        Guard.Against(Status != OrderStatus.PendingApproval, "Yalnızca onay bekleyen siparişler onaylanabilir.");
        Guard.Against(byUserId == Guid.Empty, "Onaylayan kullanıcı kimliği zorunludur.");

        Status = OrderStatus.Approved;
        ApprovedAtUtc = nowUtc;
        ApprovedByUserId = byUserId;
        RejectionReason = null;
        UpdatedAtUtc = nowUtc;
    }

    public void MarkRejected(string? reason, DateTime nowUtc)
    {
        Guard.Against(Status != OrderStatus.PendingApproval, "Yalnızca onay bekleyen siparişler reddedilebilir.");
        var trimmed = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        Guard.Against(
            trimmed is not null && trimmed.Length > RejectionReasonMaxLength,
            $"Red gerekçesi en fazla {RejectionReasonMaxLength} karakter olabilir.");

        Status = OrderStatus.Rejected;
        RejectionReason = trimmed;
        UpdatedAtUtc = nowUtc;
    }

    public void MarkStockReserved(DateTime nowUtc)
    {
        IsStockReserved = true;
        UpdatedAtUtc = nowUtc;
    }

    public void MarkStockReservationReleased(DateTime nowUtc)
    {
        IsStockReserved = false;
        UpdatedAtUtc = nowUtc;
    }

    public void EnsureConvertible()
    {
        Guard.Against(
            Status is not (OrderStatus.Approved or OrderStatus.PartiallyFulfilled),
            "Onaylanmamış sipariş irsaliye veya faturaya dönüştürülemez.");
    }

    public void RecordDespatch(Guid lineId, decimal quantity, DateTime nowUtc)
    {
        EnsureConvertible();
        var line = Lines.FirstOrDefault(l => l.Id == lineId);
        Guard.Against(line is null, "Sipariş satırı bulunamadı.");
        line!.AddDespatchedQuantity(quantity);
        RecalculateFulfillmentStatus(nowUtc);
    }

    public void RecordInvoice(Guid lineId, decimal quantity, DateTime nowUtc)
    {
        EnsureConvertible();
        var line = Lines.FirstOrDefault(l => l.Id == lineId);
        Guard.Against(line is null, "Sipariş satırı bulunamadı.");
        line!.AddInvoicedQuantity(quantity);
        RecalculateFulfillmentStatus(nowUtc);
    }

    public void Cancel(DateTime nowUtc)
    {
        Guard.Against(
            Status is OrderStatus.Completed or OrderStatus.Cancelled or OrderStatus.Closed,
            "Tamamlanmış, kapatılmış veya zaten iptal edilmiş siparişler iptal edilemez.");
        Guard.Against(
            Lines.Any(l => l.DespatchedQuantity > 0 || l.InvoicedQuantity > 0),
            "Sevk veya faturalama yapılmış siparişler iptal edilemez.");

        Status = OrderStatus.Cancelled;
        UpdatedAtUtc = nowUtc;
    }

    public void Close(DateTime nowUtc)
    {
        Guard.Against(
            Status is not (OrderStatus.Approved or OrderStatus.PartiallyFulfilled),
            "Yalnızca onaylanmış veya kısmen karşılanmış siparişler kapatılabilir.");

        Status = OrderStatus.Closed;
        UpdatedAtUtc = nowUtc;
    }

    private void RecalculateFulfillmentStatus(DateTime nowUtc)
    {
        if (Lines.Count > 0 && (Lines.All(l => l.InvoicedQuantity >= l.Quantity) || Lines.All(l => l.DespatchedQuantity >= l.Quantity)))
        {
            Status = OrderStatus.Completed;
        }
        else if (Lines.Any(l => l.InvoicedQuantity > 0 || l.DespatchedQuantity > 0))
        {
            Status = OrderStatus.PartiallyFulfilled;
        }

        UpdatedAtUtc = nowUtc;
    }

    private void ApplyDetails(
        DateTime orderDate,
        DateTime? expectedDeliveryDate,
        Guid? customerId,
        string? prospectName,
        string? prospectTaxNumber,
        string? prospectPhone,
        string? prospectEmail,
        string? prospectAddress,
        string currency,
        decimal exchangeRate,
        Guid? warehouseId,
        bool reserveStockOnApproval,
        string? externalOrderId,
        string? externalOrderNumber,
        Guid? integrationConnectionId,
        string? cargoCompany,
        string? cargoTrackingNumber,
        string? shippingAddress,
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

        var normalizedCurrency = CurrencyCodes.Normalize(currency);
        Guard.Against(exchangeRate <= 0, "Döviz kuru sıfırdan büyük olmalıdır.");
        Guard.Against(
            expectedDeliveryDate.HasValue && expectedDeliveryDate.Value.Date < orderDate.Date,
            "Tahmini teslim tarihi sipariş tarihinden önce olamaz.");

        OrderDate = orderDate;
        ExpectedDeliveryDate = expectedDeliveryDate;
        CustomerId = normalizedCustomerId;
        ProspectName = trimmedProspectName;
        ProspectTaxNumber = TrimOptional(prospectTaxNumber, ProspectTaxNumberMaxLength, "Vergi numarası");
        ProspectPhone = TrimOptional(prospectPhone, ProspectPhoneMaxLength, "Telefon");
        ProspectEmail = TrimOptional(prospectEmail, ProspectEmailMaxLength, "E-posta");
        ProspectAddress = TrimOptional(prospectAddress, ProspectAddressMaxLength, "Adres");
        Currency = normalizedCurrency;
        ExchangeRate = decimal.Round(exchangeRate, 6, MidpointRounding.AwayFromZero);
        WarehouseId = warehouseId is { } wid && wid != Guid.Empty ? wid : null;
        ReserveStockOnApproval = reserveStockOnApproval;
        ExternalOrderId = TrimOptional(externalOrderId, ExternalOrderIdMaxLength, "Harici sipariş kimliği");
        ExternalOrderNumber = TrimOptional(externalOrderNumber, ExternalOrderNumberMaxLength, "Harici sipariş numarası");
        IntegrationConnectionId = integrationConnectionId is { } icid && icid != Guid.Empty ? icid : null;
        CargoCompany = TrimOptional(cargoCompany, CargoCompanyMaxLength, "Kargo firması");
        CargoTrackingNumber = TrimOptional(cargoTrackingNumber, CargoTrackingNumberMaxLength, "Kargo takip numarası");
        ShippingAddress = TrimOptional(shippingAddress, ShippingAddressMaxLength, "Teslimat adresi");
        Notes = TrimOptional(notes, NotesMaxLength, "Notlar");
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
