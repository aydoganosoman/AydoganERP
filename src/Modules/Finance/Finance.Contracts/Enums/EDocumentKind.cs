namespace Finance.Contracts.Enums;

/// <summary>Values match Finance.Domain's enums so they can be cast across.</summary>
public enum EDocumentKind
{
    EInvoice = 1,
    EArchive = 2,
    /// <summary>An e-despatch advice (e-irsaliye); see <see cref="DespatchDocument"/>.</summary>
    EDespatch = 3
}
