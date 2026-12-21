using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Customers.Application.Features.Customers.Queries.CheckCustomerCode;

public class CheckCustomerCodeQueryHandler : IQueryHandler<CheckCustomerCodeQuery, CheckCustomerCodeResult>
{
    private readonly ICustomerDbContext _db;

    public CheckCustomerCodeQueryHandler(ICustomerDbContext db)
    {
        _db = db;
    }

    public async Task<CheckCustomerCodeResult> Handle(CheckCustomerCodeQuery request, CancellationToken cancellationToken)
    {
        var code = Customer.NormalizeCode(request.Code);
        var existingName = await _db.Customers
            .AsNoTracking()
            .Where(c => c.Code == code && c.Id != request.ExcludeCustomerId)
            .Select(c => c.CustomerName)
            .FirstOrDefaultAsync(cancellationToken);

        return new CheckCustomerCodeResult(existingName != null, existingName);
    }
}
