using System.Text.RegularExpressions;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Customers.Application.Features.Customers.Queries.GetNextCustomerCode;

public class GetNextCustomerCodeQueryHandler : IQueryHandler<GetNextCustomerCodeQuery, string>
{
    private readonly ICustomerDbContext _db;

    public GetNextCustomerCodeQueryHandler(ICustomerDbContext db)
    {
        _db = db;
    }

    public async Task<string> Handle(GetNextCustomerCodeQuery request, CancellationToken cancellationToken)
    {
        var prefix = request.Prefix.ToUpperInvariant();
        var pattern = $"^{prefix}-[0-9]+$";

        var lastCode = await _db.Customers
            .AsNoTracking()
            .Where(c => Regex.IsMatch(c.Code, pattern))
            .OrderByDescending(c => c.Code.Length)
            .ThenByDescending(c => c.Code)
            .Select(c => c.Code)
            .FirstOrDefaultAsync(cancellationToken);

        var last = lastCode == null ? 0 : long.Parse(lastCode[(prefix.Length + 1)..]);
        return $"{prefix}-{last + 1:D5}";
    }
}
