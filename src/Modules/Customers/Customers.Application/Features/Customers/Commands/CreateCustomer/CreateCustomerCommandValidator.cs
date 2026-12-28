using Customers.Application.Features.Customers.Common;
using FluentValidation;

namespace Customers.Application.Features.Customers.Commands.CreateCustomer;

public class CreateCustomerCommandValidator : CustomerDetailsValidator<CreateCustomerCommand>
{
    public CreateCustomerCommandValidator()
    {
        RuleFor(c => c.Code).MaximumLength(50).When(c => !string.IsNullOrWhiteSpace(c.Code));
        RuleForEach(c => c.BankAccounts).Must(i => i.Id == null).WithMessage("Yeni kayıtların Id değeri olamaz.");
        RuleForEach(c => c.Branches).Must(i => i.Id == null).WithMessage("Yeni kayıtların Id değeri olamaz.");
        RuleForEach(c => c.Contacts).Must(i => i.Id == null).WithMessage("Yeni kayıtların Id değeri olamaz.");
        RuleForEach(c => c.Numbers).Must(i => i.Id == null).WithMessage("Yeni kayıtların Id değeri olamaz.");
        RuleForEach(c => c.Notes).Must(i => i.Id == null).WithMessage("Yeni kayıtların Id değeri olamaz.");
    }
}
