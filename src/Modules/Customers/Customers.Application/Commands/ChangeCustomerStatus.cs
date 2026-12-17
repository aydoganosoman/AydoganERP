using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Domain.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Customers.Application.Commands;

public record ChangeCustomerStatusCommand(Guid Id, CustomerStatus Status) : IRequest<bool>, ICustomerRequest;

public class ChangeCustomerStatusValidator : AbstractValidator<ChangeCustomerStatusCommand>
{
    public ChangeCustomerStatusValidator()
    {
        RuleFor(c => c.Status).IsInEnum();
    }
}

public class ChangeCustomerStatusHandler : IRequestHandler<ChangeCustomerStatusCommand, bool>
{
    private readonly ICustomerDbContext _db;

    public ChangeCustomerStatusHandler(ICustomerDbContext db)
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
