namespace Finance.Application.Features.Transport.Common;

public interface IDriverInput
{
    string FirstName { get; }
    string LastName { get; }
    string IdNumber { get; }
    string? Phone { get; }
}
