using System.Globalization;
using System.Text.Json;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Customers.Common;
using Customers.Application.Features.Customers.Dtos;
using Customers.Domain.Enums;
using Customers.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;

namespace Customers.Application.Features.Customers.Queries.ListCustomers;

public class ListCustomersQueryHandler : IQueryHandler<ListCustomersQuery, PagedResult<CustomerSummaryDto>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly StringComparer TurkishComparer = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), true);

    private readonly ICustomerDbContext _db;
    private readonly IPlaceDirectory _places;

    public ListCustomersQueryHandler(ICustomerDbContext db, IPlaceDirectory places)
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

        if (request.PartyType.HasValue)
        {
            query = query.Where(c => c.PartyType == request.PartyType.Value);
        }

        if (request.CityId.HasValue)
        {
            query = query.Where(c => c.Address.CityId == request.CityId.Value);
        }

        var joined =
            from c in query
            join s in _db.BalanceSnapshots.AsNoTracking() on c.Id equals s.CustomerId into snapshots
            from snap in snapshots.DefaultIfEmpty()
            select new JoinedRow
            {
                Id = c.Id,
                Code = c.Code,
                CustomerName = c.CustomerName,
                Type = c.Type,
                PartyType = c.PartyType,
                Status = c.Status,
                DebitTotal = snap != null ? snap.DebitTotal : 0m,
                CreditTotal = snap != null ? snap.CreditTotal : 0m,
                Balance = snap != null ? snap.Balance : 0m,
                CurrencyBalancesJson = snap != null ? snap.CurrencyBalancesJson : null
            };

        if (!string.IsNullOrWhiteSpace(request.BalanceStatus))
        {
            var status = request.BalanceStatus.Trim().ToLowerInvariant();
            joined = status switch
            {
                "debit" => joined.Where(x => x.Balance > 0m),
                "credit" => joined.Where(x => x.Balance < 0m),
                "zero" => joined.Where(x => x.Balance == 0m),
                _ => joined
            };
        }

        var total = await joined.CountAsync(cancellationToken);
        if (total == 0)
        {
            return new PagedResult<CustomerSummaryDto>([], request.Page, request.PageSize, 0);
        }

        var sortBy = request.SortBy?.Trim().ToLowerInvariant();

        List<CustomerSummaryDto> items;
        if (sortBy == "cityname")
        {
            var allRows = await joined.ToListAsync(cancellationToken);
            var details = await LoadCustomerDetailsAsync(allRows.Select(r => r.Id).ToList(), cancellationToken);
            var allNames = await _places.GetPlaceNamesAsync(
                details.Values.Where(d => d.CityId.HasValue).Select(d => d.CityId!.Value),
                cancellationToken);

            var enriched = allRows.Select(r =>
            {
                var d = details[r.Id];
                return ToDto(r, d, d.CityId is { } id ? allNames.GetValueOrDefault(id) : null);
            });

            items = (request.SortDesc
                    ? enriched.OrderByDescending(i => i.CityName, TurkishComparer).ThenBy(i => i.Code)
                    : enriched.OrderBy(i => i.CityName, TurkishComparer).ThenBy(i => i.Code))
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToList();
        }
        else
        {
            var ordered = (sortBy, request.SortDesc) switch
            {
                ("customername", false) => joined.OrderBy(x => x.CustomerName).ThenBy(x => x.Code),
                ("customername", true) => joined.OrderByDescending(x => x.CustomerName).ThenBy(x => x.Code),
                ("debittotal", false) => joined.OrderBy(x => x.DebitTotal).ThenBy(x => x.Code),
                ("debittotal", true) => joined.OrderByDescending(x => x.DebitTotal).ThenBy(x => x.Code),
                ("credittotal", false) => joined.OrderBy(x => x.CreditTotal).ThenBy(x => x.Code),
                ("credittotal", true) => joined.OrderByDescending(x => x.CreditTotal).ThenBy(x => x.Code),
                ("balance", false) => joined.OrderBy(x => x.Balance).ThenBy(x => x.Code),
                ("balance", true) => joined.OrderByDescending(x => x.Balance).ThenBy(x => x.Code),
                ("status", false) => joined.OrderBy(x => x.Status).ThenBy(x => x.Code),
                ("status", true) => joined.OrderByDescending(x => x.Status).ThenBy(x => x.Code),
                ("code", true) => joined.OrderByDescending(x => x.Code),
                _ => joined.OrderBy(x => x.Code)
            };

            var pageRows = await ordered
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(cancellationToken);

            var details = await LoadCustomerDetailsAsync(pageRows.Select(r => r.Id).ToList(), cancellationToken);
            var names = await _places.GetPlaceNamesAsync(
                details.Values.Where(d => d.CityId.HasValue).Select(d => d.CityId!.Value),
                cancellationToken);

            items = pageRows.Select(r =>
            {
                var d = details[r.Id];
                return ToDto(r, d, d.CityId is { } id ? names.GetValueOrDefault(id) : null);
            }).ToList();
        }

        return new PagedResult<CustomerSummaryDto>(items, request.Page, request.PageSize, total);
    }

    private async Task<Dictionary<Guid, CustomerDetailRow>> LoadCustomerDetailsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        // Fetched in a separate non-joined query to keep ComplexProperty shaping clean on all EF Core providers.
        var rows = await _db.Customers
            .AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(
            c => c.Id,
            c => new CustomerDetailRow(c.Id, c.TaxInfo, c.Contact, c.Address.CityId, c.PriceListId));
    }

    private static CustomerSummaryDto ToDto(JoinedRow r, CustomerDetailRow detail, string? cityName)
    {
        var currencies = string.IsNullOrWhiteSpace(r.CurrencyBalancesJson)
            ? []
            : JsonSerializer.Deserialize<List<CustomerCurrencyBalanceDto>>(r.CurrencyBalancesJson, JsonOptions) ?? [];

        return new CustomerSummaryDto(
            r.Id,
            r.Code,
            r.CustomerName,
            r.Type,
            r.PartyType,
            r.Status,
            detail.TaxInfo,
            detail.Contact,
            detail.CityId,
            cityName,
            r.DebitTotal,
            r.CreditTotal,
            r.Balance,
            currencies,
            detail.PriceListId);
    }

    private sealed class JoinedRow
    {
        public Guid Id { get; init; }
        public string Code { get; init; } = null!;
        public string CustomerName { get; init; } = null!;
        public CustomerType Type { get; init; }
        public PartyType PartyType { get; init; }
        public CustomerStatus Status { get; init; }
        public decimal DebitTotal { get; init; }
        public decimal CreditTotal { get; init; }
        public decimal Balance { get; init; }
        public string? CurrencyBalancesJson { get; init; }
    }

    private sealed record CustomerDetailRow(Guid Id, TaxInfo TaxInfo, ContactInfo Contact, Guid? CityId, Guid? PriceListId);
}
