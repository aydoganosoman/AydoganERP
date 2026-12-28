using FluentValidation;

namespace Finance.Application.Features.Reports.Queries.GetCustomerProfitabilityReport;

public sealed class GetCustomerProfitabilityReportQueryValidator : AbstractValidator<GetCustomerProfitabilityReportQuery>
{
    private static readonly HashSet<string> AllowedGroupBy = new(StringComparer.OrdinalIgnoreCase)
    {
        "currency",
        "product"
    };

    private static readonly HashSet<string> AllowedSortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "netSales",
        "grossProfit",
        "grossMarginPercent"
    };

    public GetCustomerProfitabilityReportQueryValidator()
    {
        RuleFor(q => q.CustomerId).NotEmpty();
        RuleFor(q => q.GroupBy)
            .Must(g => AllowedGroupBy.Contains(g!.Trim()))
            .When(q => !string.IsNullOrWhiteSpace(q.GroupBy))
            .WithMessage("groupBy yalnızca 'currency' veya 'product' olabilir.");
        RuleFor(q => q.SortBy)
            .Must(s => AllowedSortFields.Contains(s!.Trim()))
            .When(q => !string.IsNullOrWhiteSpace(q.SortBy))
            .WithMessage("Geçersiz sıralama alanı.");
    }
}
