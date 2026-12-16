using System.Text.RegularExpressions;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Models;
using Customers.Domain.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Customers.Application.Queries;

public static class CustomerQueryExtensions
{
    public static IQueryable<Customer> WithDetails(this IQueryable<Customer> customers) => customers
        .Include(c => c.BankAccounts)
        .Include(c => c.Branches)
        .Include(c => c.Contacts)
        .Include(c => c.Numbers)
        .Include(c => c.Notes);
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
        var customer = await _db.Customers.AsNoTracking().WithDetails()
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Customer), request.Id);

        return CustomerDto.From(customer);
    }
}

public record ListCustomersQuery(int Page = 1, int PageSize = 20) : IRequest<PagedResult<CustomerSummaryDto>>, ICustomerRequest;

public class ListCustomersValidator : AbstractValidator<ListCustomersQuery>
{
    public ListCustomersValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
    }
}

public class ListCustomersHandler : IRequestHandler<ListCustomersQuery, PagedResult<CustomerSummaryDto>>
{
    private readonly ICustomerDbContext _db;

    public ListCustomersHandler(ICustomerDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<CustomerSummaryDto>> Handle(ListCustomersQuery request, CancellationToken cancellationToken)
    {
        var total = await _db.Customers.CountAsync(cancellationToken);
        var items = await _db.Customers.AsNoTracking()
            .OrderBy(c => c.Code)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(c => new CustomerSummaryDto(c.Id, c.Code, c.CustomerName, c.Type, c.PartyType, c.Status, c.TaxInfo, c.Contact))
            .ToListAsync(cancellationToken);

        return new PagedResult<CustomerSummaryDto>(items, request.Page, request.PageSize, total);
    }
}

public record CheckCustomerCodeResult(bool Exists, string? ExistingCustomerName);

public record CheckCustomerCodeQuery(string Code, Guid? ExcludeCustomerId = null)
    : IRequest<CheckCustomerCodeResult>, ICustomerRequest;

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
        var existingName = await _db.Customers
            .Where(c => c.Code == code && c.Id != request.ExcludeCustomerId)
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
        var lastCode = await _db.Customers
            .Where(c => Regex.IsMatch(c.Code, pattern))
            .OrderByDescending(c => c.Code.Length)
            .ThenByDescending(c => c.Code)
            .Select(c => c.Code)
            .FirstOrDefaultAsync(cancellationToken);

        var last = lastCode == null ? 0 : long.Parse(lastCode[(prefix.Length + 1)..]);
        return $"{prefix}-{last + 1:D5}";
    }
}
