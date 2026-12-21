using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Customers.Application.Features.Customers.Commands.ChangeCustomerStatus;

public class ChangeCustomerStatusCommandHandler : ICommandHandler<ChangeCustomerStatusCommand, bool>
{
    private readonly ICustomerDbContext _db;

    public ChangeCustomerStatusCommandHandler(ICustomerDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(ChangeCustomerStatusCommand request, CancellationToken cancellationToken)
    {
        var customer =
            await _db.Customers.FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Customer), request.Id);

        customer.ChangeStatus(request.Status);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
