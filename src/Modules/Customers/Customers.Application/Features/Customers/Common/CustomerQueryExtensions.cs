using Customers.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Customers.Domain.Enums;

namespace Customers.Application.Features.Customers.Common;

public static class CustomerQueryExtensions
{
    public static IQueryable<Customer> WithDetails(this IQueryable<Customer> customers) =>
        customers
            .Include(c => c.BankAccounts)
            .Include(c => c.Branches)
            .Include(c => c.Contacts)
            .Include(c => c.Numbers)
            .Include(c => c.Notes)
            .Include(c => c.EInvoiceAliases);

    public static IQueryable<Customer> Matching(this IQueryable<Customer> customers, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return customers;
        }

        var pattern = "%" + search.Trim().ToLowerInvariant().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
        return customers.Where(c =>
            EF.Functions.Like(c.CustomerName.ToLower(), pattern, "\\")
            || EF.Functions.Like(c.Code.ToLower(), pattern, "\\")
            || EF.Functions.Like((c.TaxInfo.TaxNumber ?? "").ToLower(), pattern, "\\"));
    }

    public static IQueryable<Customer> OfType(this IQueryable<Customer> customers, CustomerType? type) =>
        type switch
        {
            null => customers,
            CustomerType.Both => customers.Where(c => c.Type == CustomerType.Both),
            _ => customers.Where(c => c.Type == type || c.Type == CustomerType.Both),
        };
}
