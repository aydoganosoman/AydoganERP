using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Models;
using Customers.Domain.Entities;
using FluentValidation;

namespace Customers.Application.Commands;

public record CreateCustomerCommand(
    string Code,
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

public class CreateCustomerValidator : CustomerDetailsValidator<CreateCustomerCommand>
{
    public CreateCustomerValidator()
    {
        RuleFor(c => c.Code).NotEmpty().MaximumLength(50);
        RuleForEach(c => c.BankAccounts).Must(i => i.Id == null).WithMessage("Yeni kayıtların Id değeri olamaz.");
        RuleForEach(c => c.Branches).Must(i => i.Id == null).WithMessage("Yeni kayıtların Id değeri olamaz.");
        RuleForEach(c => c.Contacts).Must(i => i.Id == null).WithMessage("Yeni kayıtların Id değeri olamaz.");
        RuleForEach(c => c.Numbers).Must(i => i.Id == null).WithMessage("Yeni kayıtların Id değeri olamaz.");
        RuleForEach(c => c.Notes).Must(i => i.Id == null).WithMessage("Yeni kayıtların Id değeri olamaz.");
    }
}

public class CreateCustomerHandler : IRequestHandler<CreateCustomerCommand, CustomerDto>
{
    private readonly ICustomerDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateCustomerHandler(ICustomerDbContext db, ICurrentUserService currentUser)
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
            request.ToAddress()
        );
        customer.ApplyTerms(request);
        customer.SyncChildren(request, new NoteAuthor(_currentUser.UserEmail, DateTime.UtcNow));

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(cancellationToken);

        return CustomerDto.From(customer);
    }
}
