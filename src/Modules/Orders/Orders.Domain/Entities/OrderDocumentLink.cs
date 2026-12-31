using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Orders.Contracts.Enums;

namespace Orders.Domain.Entities;

public class OrderDocumentLink : IBranchEntity
{
    public const int OrderNumberMaxLength = 64;
    public const int TargetDocumentNumberMaxLength = 64;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid OrderId { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public DateTime OrderDate { get; private set; }
    public Guid OrderLineId { get; private set; }
    public OrderTargetDocumentType TargetDocumentType { get; private set; }
    public Guid TargetDocumentId { get; private set; }
    public string? TargetDocumentNumber { get; private set; }
    public decimal Quantity { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private OrderDocumentLink() { }

    public static OrderDocumentLink Create(
        Guid id,
        Guid tenantId,
        Guid companyId,
        Guid branchId,
        Guid orderId,
        string orderNumber,
        DateTime orderDate,
        Guid orderLineId,
        OrderTargetDocumentType targetDocumentType,
        Guid targetDocumentId,
        string? targetDocumentNumber,
        decimal quantity,
        DateTime createdAtUtc)
    {
        Guard.Against(orderId == Guid.Empty, "Sipariş kimliği zorunludur.");
        Guard.Against(orderLineId == Guid.Empty, "Sipariş satır kimliği zorunludur.");
        Guard.Against(targetDocumentId == Guid.Empty, "Hedef belge kimliği zorunludur.");
        Guard.Against(!Enum.IsDefined(targetDocumentType), "Geçersiz hedef belge türü.");
        Guard.Against(quantity <= 0, "Bağlantı miktarı sıfırdan büyük olmalıdır.");

        var number = orderNumber?.Trim() ?? string.Empty;
        Guard.Against(string.IsNullOrWhiteSpace(number), "Sipariş numarası zorunludur.");
        Guard.Against(number.Length > OrderNumberMaxLength, $"Sipariş numarası en fazla {OrderNumberMaxLength} karakter olabilir.");

        var targetNumber = string.IsNullOrWhiteSpace(targetDocumentNumber) ? null : targetDocumentNumber.Trim();
        Guard.Against(
            targetNumber is not null && targetNumber.Length > TargetDocumentNumberMaxLength,
            $"Hedef belge numarası en fazla {TargetDocumentNumberMaxLength} karakter olabilir.");

        return new OrderDocumentLink
        {
            Id = id == Guid.Empty ? Guid.NewGuid() : id,
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = branchId,
            OrderId = orderId,
            OrderNumber = number,
            OrderDate = orderDate,
            OrderLineId = orderLineId,
            TargetDocumentType = targetDocumentType,
            TargetDocumentId = targetDocumentId,
            TargetDocumentNumber = targetNumber,
            Quantity = decimal.Round(quantity, 4, MidpointRounding.AwayFromZero),
            CreatedAtUtc = createdAtUtc
        };
    }
}
