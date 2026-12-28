using FluentValidation;

namespace Finance.Application.Features.Reports.Queries.GetCustomerProductReport;

public sealed class GetCustomerProductReportQueryValidator : AbstractValidator<GetCustomerProductReportQuery>
{
    private static readonly HashSet<string> AllowedSortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "totalQuantity",
        "grandTotal",
        "productName"
    };

    public GetCustomerProductReportQueryValidator()
    {
        RuleFor(q => q.CustomerId).NotEmpty();
        RuleFor(q => q.ReportType).IsInEnum();
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 200);
        RuleFor(q => q.SortBy)
            .Must(s => AllowedSortFields.Contains(s!.Trim()))
            .When(q => !string.IsNullOrWhiteSpace(q.SortBy))
            .WithMessage("Geçersiz sıralama alanı.");
    }
}
