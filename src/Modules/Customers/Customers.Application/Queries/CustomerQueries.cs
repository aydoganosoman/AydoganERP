using System.Text.RegularExpressions;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Models;
using Customers.Domain.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;

namespace Customers.Application.Queries;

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

    /// <summary>Case-insensitive match on title, code or tax number.</summary>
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
            || EF.Functions.Like((c.TaxInfo.TaxNumber ?? "").ToLower(), pattern, "\\")
        );
    }

    /// <summary>"Customer" and "Supplier" also match customers that are both.</summary>
    public static IQueryable<Customer> OfType(this IQueryable<Customer> customers, CustomerType? type) =>
        type switch
        {
            null => customers,
            CustomerType.Both => customers.Where(c => c.Type == CustomerType.Both),
            _ => customers.Where(c => c.Type == type || c.Type == CustomerType.Both),
        };
}

public record GetCustomerByIdQuery(Guid Id) : IRequest<CustomerDto>, ICustomerRequest;

public class GetCustomerByIdHandler : IRequestHandler<GetCustomerByIdQuery, CustomerDto>
{
    private readonly ICustomerDbContext _db;

    public GetCustomerByIdHandler(ICustomerDbContext db)
    {
        _db = db;
    }

    public async Task<CustomerDto> Handle(GetCustomerByIdQuery request, CancellationToken cancellationToken)
    {
        var customer =
            await _db.Customers.AsNoTracking().WithDetails().FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Customer), request.Id);

        return CustomerDto.From(customer);
    }
}

/// <summary>A page of customers. <paramref name="Status"/> null lists every status.</summary>
public record ListCustomersQuery(
    int Page = 1,
    int PageSize = 20,
    string? Q = null,
    CustomerType? Type = null,
    CustomerStatus? Status = null
) : IRequest<PagedResult<CustomerSummaryDto>>, ICustomerRequest;

public class ListCustomersValidator : AbstractValidator<ListCustomersQuery>
{
    public ListCustomersValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q.Q).MaximumLength(100);
        RuleFor(q => q.Type).IsInEnum();
        RuleFor(q => q.Status).IsInEnum();
    }
}

public class ListCustomersHandler : IRequestHandler<ListCustomersQuery, PagedResult<CustomerSummaryDto>>
{
    private readonly ICustomerDbContext _db;
    private readonly IPlaceDirectory _places;

    public ListCustomersHandler(ICustomerDbContext db, IPlaceDirectory places)
    {
        _db = db;
        _places = places;
    }

    public async Task<PagedResult<CustomerSummaryDto>> Handle(ListCustomersQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Customers.AsNoTracking().Matching(request.Q).OfType(request.Type);
        if (request.Status.HasValue)
        {
            query = query.Where(c => c.Status == request.Status.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(c => c.Code)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(c => new CustomerSummaryDto(
                c.Id,
                c.Code,
                c.CustomerName,
                c.Type,
                c.PartyType,
                c.Status,
                c.TaxInfo,
                c.Contact,
                c.Address.CityId,
                null
            ))
            .ToListAsync(cancellationToken);

        var names = await _places.GetPlaceNamesAsync(
            items.Where(i => i.CityId.HasValue).Select(i => i.CityId!.Value),
            cancellationToken
        );
        items = items.Select(i => i with { CityName = i.CityId is { } id ? names.GetValueOrDefault(id) : null }).ToList();

        return new PagedResult<CustomerSummaryDto>(items, request.Page, request.PageSize, total);
    }
}

/// <summary>
/// Active customers for invoice and despatch forms, searched by title, code or tax number (at most
/// <see cref="MaxResults"/>). With <paramref name="Id"/> it returns that customer whatever its status, to show a saved choice.
/// </summary>
public record LookupCustomersQuery(string? Q = null, Guid? Id = null, CustomerType? Type = null)
    : IRequest<IReadOnlyList<CustomerLookupDto>>,
        ICustomerRequest
{
    public const int MaxResults = 20;
}

public class LookupCustomersValidator : AbstractValidator<LookupCustomersQuery>
{
    public LookupCustomersValidator()
    {
        RuleFor(q => q.Q).MaximumLength(100);
        RuleFor(q => q.Type).IsInEnum();
    }
}

public class LookupCustomersHandler : IRequestHandler<LookupCustomersQuery, IReadOnlyList<CustomerLookupDto>>
{
    /// <summary>City and district ids come from the Turkish place list, so every address is in Türkiye.</summary>
    public const string Country = "Türkiye";

    private readonly ICustomerDbContext _db;
    private readonly IPlaceDirectory _places;

    public LookupCustomersHandler(ICustomerDbContext db, IPlaceDirectory places)
    {
        _db = db;
        _places = places;
    }

    public async Task<IReadOnlyList<CustomerLookupDto>> Handle(LookupCustomersQuery request, CancellationToken cancellationToken)
    {
        IQueryable<Customer> query = _db.Customers.AsNoTracking().Include(c => c.Branches).Include(c => c.EInvoiceAliases);
        query = request.Id.HasValue
            ? query.Where(c => c.Id == request.Id.Value)
            : query.Where(c => c.Status == CustomerStatus.Active).Matching(request.Q).OfType(request.Type);

        var customers = await query
            .OrderBy(c => c.CustomerName)
            .ThenBy(c => c.Code)
            .Take(LookupCustomersQuery.MaxResults)
            .ToListAsync(cancellationToken);

        var placeIds = customers
            .SelectMany(c => c.Branches.Select(b => b.Address).Prepend(c.Address))
            .SelectMany(a => new[] { a.CityId, a.DistrictId })
            .Where(id => id.HasValue)
            .Select(id => id!.Value);
        var names = await _places.GetPlaceNamesAsync(placeIds, cancellationToken);
        string? Name(Guid? id) => id is { } value ? names.GetValueOrDefault(value) : null;

        return customers
            .Select(c => new CustomerLookupDto(
                c.Id,
                c.Code,
                c.CustomerName,
                c.Name,
                c.SurName,
                c.Type,
                c.PartyType,
                c.Status,
                c.TaxInfo.TaxNumber,
                c.TaxInfo.TaxOffice,
                c.TaxInfo.TaxOfficeCode,
                c.Address.Line,
                c.Address.Neighborhood,
                c.Address.Street,
                c.Address.BuildingNumber,
                c.Address.DoorNumber,
                c.Address.PostalCode,
                c.Address.CityId,
                Name(c.Address.CityId),
                c.Address.DistrictId,
                Name(c.Address.DistrictId),
                Country,
                c.Contact.Email,
                c.Contact.Phone,
                c.SalesDueDays,
                c.PurchaseDueDays,
                c.EInvoiceAliases.OrderBy(a => a.DocumentKind)
                    .ThenByDescending(a => a.IsDefault)
                    .ThenBy(a => a.Alias)
                    .Select(a => new CustomerLookupAliasDto(a.Alias, a.DocumentKind, a.IsDefault))
                    .ToList(),
                c.Branches.OrderBy(b => b.Name)
                    .Select(b => new CustomerLookupBranchDto(
                        b.Id,
                        b.Name,
                        b.Address.Line,
                        b.Address.Neighborhood,
                        b.Address.Street,
                        b.Address.BuildingNumber,
                        b.Address.DoorNumber,
                        b.Address.PostalCode,
                        b.Address.CityId,
                        Name(b.Address.CityId),
                        b.Address.DistrictId,
                        Name(b.Address.DistrictId),
                        b.Contact.Email,
                        b.Contact.Phone
                    ))
                    .ToList()
            ))
            .ToList();
    }
}

public record CheckCustomerCodeResult(bool Exists, string? ExistingCustomerName);

public record CheckCustomerCodeQuery(string Code, Guid? ExcludeCustomerId = null)
    : IRequest<CheckCustomerCodeResult>,
        ICustomerRequest;

public class CheckCustomerCodeValidator : AbstractValidator<CheckCustomerCodeQuery>
{
    public CheckCustomerCodeValidator()
    {
        RuleFor(q => q.Code).NotEmpty().MaximumLength(50);
    }
}

public class CheckCustomerCodeHandler : IRequestHandler<CheckCustomerCodeQuery, CheckCustomerCodeResult>
{
    private readonly ICustomerDbContext _db;

    public CheckCustomerCodeHandler(ICustomerDbContext db)
    {
        _db = db;
    }

    public async Task<CheckCustomerCodeResult> Handle(CheckCustomerCodeQuery request, CancellationToken cancellationToken)
    {
        var code = Customer.NormalizeCode(request.Code);
        var existingName = await _db
            .Customers.Where(c => c.Code == code && c.Id != request.ExcludeCustomerId)
            .Select(c => c.CustomerName)
            .FirstOrDefaultAsync(cancellationToken);

        return new CheckCustomerCodeResult(existingName != null, existingName);
    }
}

/// <summary>
/// Suggests the next free code. It reserves nothing: two users can get the same suggestion,
/// and the unique index rejects the second save with a conflict.
/// </summary>
public record GetNextCustomerCodeQuery(string Prefix = "CRI") : IRequest<string>, ICustomerRequest;

public class GetNextCustomerCodeValidator : AbstractValidator<GetNextCustomerCodeQuery>
{
    public GetNextCustomerCodeValidator()
    {
        RuleFor(q => q.Prefix).Matches("^[A-Za-z0-9]{1,10}$");
    }
}

public class GetNextCustomerCodeHandler : IRequestHandler<GetNextCustomerCodeQuery, string>
{
    private readonly ICustomerDbContext _db;

    public GetNextCustomerCodeHandler(ICustomerDbContext db)
    {
        _db = db;
    }

    public async Task<string> Handle(GetNextCustomerCodeQuery request, CancellationToken cancellationToken)
    {
        var prefix = request.Prefix.ToUpperInvariant();
        var pattern = $"^{prefix}-[0-9]+$";

        // Longer numbers sort first, so CRI-100000 comes before CRI-99999.
        var lastCode = await _db
            .Customers.Where(c => Regex.IsMatch(c.Code, pattern))
            .OrderByDescending(c => c.Code.Length)
            .ThenByDescending(c => c.Code)
            .Select(c => c.Code)
            .FirstOrDefaultAsync(cancellationToken);

        var last = lastCode == null ? 0 : long.Parse(lastCode[(prefix.Length + 1)..]);
        return $"{prefix}-{last + 1:D5}";
    }
}
