using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Customers.Common;
using Customers.Application.Features.Customers.Dtos;
using Customers.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Customers.Application.Features.Customers.Queries.GetCustomerById;

public class GetCustomerByIdQueryHandler : IQueryHandler<GetCustomerByIdQuery, CustomerDto>
{
    private readonly ICustomerDbContext _db;

    public GetCustomerByIdQueryHandler(ICustomerDbContext db)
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
