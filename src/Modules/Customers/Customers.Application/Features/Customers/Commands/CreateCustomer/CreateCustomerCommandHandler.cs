using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Customers.Common;
using Customers.Application.Features.Customers.Dtos;
using Customers.Domain.Entities;

namespace Customers.Application.Features.Customers.Commands.CreateCustomer;

public class CreateCustomerCommandHandler : ICommandHandler<CreateCustomerCommand, CustomerDto>
{
    private readonly ICustomerDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateCustomerCommandHandler(ICustomerDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<CustomerDto> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = new Customer(
            Guid.NewGuid(),
            request.Code,
            request.CustomerName,
            request.Name,
            request.SurName,
            request.Type,
            request.PartyType,
            request.ToTaxInfo(),
            request.ToContact(),
            request.ToAddress());
        customer.ApplyTerms(request);
        customer.SyncChildren(request, new NoteAuthor(_currentUser.UserEmail, DateTime.UtcNow));

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(cancellationToken);

        return CustomerDto.From(customer);
    }
}
