using FluentValidation;

namespace EInvoice.Application.Features.Submissions.Queries.FindTaxpayer;

public class FindTaxpayerQueryValidator : AbstractValidator<FindTaxpayerQuery>
{
    public FindTaxpayerQueryValidator()
    {
        RuleFor(q => q.TaxNumber).NotEmpty().Matches("^([0-9]{10}|[0-9]{11})$")
            .WithMessage("Vergi numarası 10 haneli (VKN) ya da 11 haneli (TCKN) olmalı.");
    }
}
