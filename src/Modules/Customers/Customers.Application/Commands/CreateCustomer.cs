using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Models;
using Customers.Domain.Entities;
using FluentValidation;

namespace Customers.Application.Commands;

public record CreateCustomerCommand(
    string Code, string CustomerName, string? Name, string? SurName, CustomerType Type, PartyType PartyType,
    string? TaxNumber, string? TaxOffice, string? Email, string? Phone, string? Fax, string? Website,
    Guid? CityId, Guid? DistrictId, string? AddressLine,
    IReadOnlyList<BankAccountItem>? BankAccounts = null, IReadOnlyList<BranchItem>? Branches = null,
    IReadOnlyList<ContactItem>? Contacts = null, IReadOnlyList<NumberItem>? Numbers = null,
    IReadOnlyList<NoteItem>? Notes = null)
    : IRequest<CustomerDto>, ICustomerRequest, ICustomerDetails;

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

    public CreateCustomerHandler(ICustomerDbContext db)
    {
        _db = db;
    }

    public async Task<CustomerDto> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = new Customer(Guid.NewGuid(), request.Code, request.CustomerName, request.Name, request.SurName,
            request.Type, request.PartyType, request.ToTaxInfo(), request.ToContact(), request.ToAddress());
        customer.SyncChildren(request);

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(cancellationToken);

        return CustomerDto.From(customer);
    }
}
