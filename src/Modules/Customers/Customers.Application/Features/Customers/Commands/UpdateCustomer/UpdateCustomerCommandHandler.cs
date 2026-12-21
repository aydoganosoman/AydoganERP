using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Customers.Common;
using Customers.Application.Features.Customers.Dtos;
using Customers.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Customers.Application.Features.Customers.Commands.UpdateCustomer;

public class UpdateCustomerCommandHandler : ICommandHandler<UpdateCustomerCommand, CustomerDto>
{
    private readonly ICustomerDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public UpdateCustomerCommandHandler(ICustomerDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<CustomerDto> Handle(UpdateCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer =
            await _db.Customers.WithDetails().FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Customer), request.Id);

        customer.UpdateDetails(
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

        await _db.SaveChangesAsync(cancellationToken);

        return CustomerDto.From(customer);
    }
}
