using FluentValidation;

namespace EInvoice.Application.Features.Submissions.Queries.BulkDocumentPdf;

public class BulkDocumentPdfQueryValidator : AbstractValidator<BulkDocumentPdfQuery>
{
    public const int MaxDocuments = 100;

    public BulkDocumentPdfQueryValidator()
    {
        RuleFor(c => c.DocumentIds).NotEmpty().WithMessage("İndirilecek belge seçilmedi.");
        RuleFor(c => c.DocumentIds.Count)
            .LessThanOrEqualTo(MaxDocuments)
            .WithMessage($"Tek seferde en fazla {MaxDocuments} belgenin PDF'i indirilebilir.");
    }
}
