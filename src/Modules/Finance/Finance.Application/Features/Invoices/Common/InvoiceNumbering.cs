using CompanySettings.Contracts;
using Finance.Domain.Entities;
using CompanySettings.Contracts.Enums;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Invoices.Common;

internal static class InvoiceNumbering
{
    /// <summary>The series type an outgoing invoice is numbered from; paper invoices take none.</summary>
    public static DocumentType? SeriesType(EDocumentType documentType) => documentType switch
    {
        EDocumentType.EInvoice => DocumentType.EInvoice,
        EDocumentType.EArchive => DocumentType.EArchive,
        _ => null
    };
}
