using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Models;
using Customers.Application.Queries;
using Customers.Domain.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Customers.Application.Commands;

public record UpdateCustomerCommand(
    Guid Id,
    string CustomerName,
    string? Name,
    string? SurName,
    CustomerType Type,
    PartyType PartyType,
    string? TaxNumber,
    string? TaxOffice,
    string? Email,
    string? Phone,
    string? Fax,
    string? Website,
    Guid? CityId,
    Guid? DistrictId,
    string? AddressLine,
    string? TaxOfficeCode = null,
    string? Neighborhood = null,
    string? Street = null,
    string? BuildingNumber = null,
    string? DoorNumber = null,
    string? PostalCode = null,
    int? SalesDueDays = null,
    int? PurchaseDueDays = null,
    Guid? CategoryId1 = null,
    Guid? CategoryId2 = null,
    Guid? CategoryId3 = null,
    IReadOnlyList<EInvoiceAliasItem>? EInvoiceAliases = null,
    IReadOnlyList<BankAccountItem>? BankAccounts = null,
    IReadOnlyList<BranchItem>? Branches = null,
    IReadOnlyList<ContactItem>? Contacts = null,
    IReadOnlyList<NumberItem>? Numbers = null,
    IReadOnlyList<NoteItem>? Notes = null
) : IRequest<CustomerDto>, ICustomerRequest, ICustomerDetails;

public class UpdateCustomerValidator : CustomerDetailsValidator<UpdateCustomerCommand>;

public class UpdateCustomerHandler : IRequestHandler<UpdateCustomerCommand, CustomerDto>
{
    private readonly ICustomerDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public UpdateCustomerHandler(ICustomerDbContext db, ICurrentUserService currentUser)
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
            request.ToAddress()
        );
        customer.ApplyTerms(request);
        customer.SyncChildren(request, new NoteAuthor(_currentUser.UserEmail, DateTime.UtcNow));

        await _db.SaveChangesAsync(cancellationToken);

        return CustomerDto.From(customer);
    }
}
