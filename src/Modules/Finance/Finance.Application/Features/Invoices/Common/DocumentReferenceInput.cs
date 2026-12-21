using Finance.Domain.Entities;

namespace Finance.Application.Features.Invoices.Common;

public record DocumentReferenceInput(string Number, DateTime Date)
{
    public DocumentReference ToDomain() => new(Number, Date);
}
