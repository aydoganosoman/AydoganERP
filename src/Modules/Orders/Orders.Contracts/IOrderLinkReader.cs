using Orders.Contracts.Enums;

namespace Orders.Contracts;

public interface IOrderLinkReader
{
    Task<IReadOnlyList<LinkedOrderSummary>> GetLinkedOrdersForDocumentAsync(
        OrderTargetDocumentType targetType,
        Guid targetDocumentId,
        CancellationToken ct = default);

    Task<IReadOnlyDictionary<Guid, IReadOnlyList<LinkedOrderSummary>>> GetLinkedOrdersForDocumentsAsync(
        OrderTargetDocumentType targetType,
        IEnumerable<Guid> targetDocumentIds,
        CancellationToken ct = default);
}
