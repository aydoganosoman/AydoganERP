using FluentValidation;

namespace Customers.Application.Features.Customers.Queries.ListCustomers;

public class ListCustomersQueryValidator : AbstractValidator<ListCustomersQuery>
{
    private static readonly HashSet<string> AllowedBalanceStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "debit",
        "credit",
        "zero"
    };

    private static readonly HashSet<string> AllowedSortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "code",
        "customerName",
        "cityName",
        "debitTotal",
        "creditTotal",
        "balance",
        "status"
    };

    public ListCustomersQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q.Q).MaximumLength(100);
        RuleFor(q => q.Type).IsInEnum();
        RuleFor(q => q.Status).IsInEnum();
        RuleFor(q => q.PartyType).IsInEnum().When(q => q.PartyType.HasValue);
        RuleFor(q => q.BalanceStatus)
            .Must(s => AllowedBalanceStatuses.Contains(s!.Trim()))
            .When(q => !string.IsNullOrWhiteSpace(q.BalanceStatus))
            .WithMessage("Bakiye durumu yalnızca 'debit', 'credit' veya 'zero' olabilir.");
        RuleFor(q => q.SortBy)
            .Must(s => AllowedSortFields.Contains(s!.Trim()))
            .When(q => !string.IsNullOrWhiteSpace(q.SortBy))
            .WithMessage("Geçersiz sıralama alanı.");
    }
}
